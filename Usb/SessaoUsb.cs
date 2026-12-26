using Avalonia.Threading;

namespace M999;
// A janela principal, a bandeja e o diagnóstico veem a mesma leitura.
// A simulação sozinha não inicia uma varredura USB em segundo plano.
public sealed class SessaoUsb
{
    private readonly DispatcherTimer timer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    private readonly Func<List<DispositivoUsb>> ler;
    private event Action? Mudou;
    private int ciclo;
    private bool lendo;
    private CancellationTokenSource? pedido;
    internal Func<DispositivoUsb, CancellationToken, CargaUsb?>? TransporteDeTeste { get; init; }
    internal Func<byte[], byte[]?>? TesteDePerfil { get; init; }
    internal Func<CanalHid, bool> PortaVinculada { get; init; } = HidLinux.PortaVinculada;
    public MonitorUsb Monitor { get; internal init; } = new();

    internal bool Reconhece(DispositivoUsb alvo) => Reconhece(alvo, Monitor.Visiveis);

    private bool Reconhece(DispositivoUsb alvo, IReadOnlyList<DispositivoUsb> encontrados)
    {
        if (encontrados is not [var atual] || !HidLinux.MesmoMouse(alvo, encontrados) ||
            HidLinux.Preparar(atual) is not { Interface: "01" } canal) return false;
        var acesso = atual.Interfaces.Single(i => i.Numero == "01").Acessos;
        return acesso?.Any(a => a.No == canal.No && a.Leitura == true && a.Escrita == true) == true &&
               PortaVinculada(canal);
    }

    public SessaoUsb(Func<List<DispositivoUsb>>? leitor = null)
    {
        ler = leitor ?? (() => LeitorUsb.Listar());
        timer.Tick += async (_, _) => await AtualizarAsync();
    }

    public void Acompanhar(Action notificar)
    {
        bool primeira = Mudou == null;
        Mudou += notificar;
        notificar();
        if (!primeira)
            return;
        timer.Start();
        _ = AtualizarAsync();
    }

    public void Sair(Action notificar)
    {
        Mudou -= notificar;
        if (Mudou != null)
            return;
        timer.Stop();
        pedido?.Cancel();
        ciclo++;
        Monitor.Interromper(false);
        Monitor.LimparHistorico();
    }

    public void Confirmar(string chave, bool valor)
    {
        if (Monitor.Confirmar(chave, valor))
        {
            pedido?.Cancel();
            Mudou?.Invoke();
        }
    }

    public Task<string> VerificarHidAsync(DispositivoUsb d)
    {
        var origem = Monitor.Origem(d);
        return Task.Run(() => HidLinux.Conferir(d, origem, ler));
    }

    // A autorização automática vale somente enquanto a porta vinculada
    // continua acessível, inclusive entre blocos de uma operação.
    private List<DispositivoUsb> ListarPara(DispositivoUsb d, bool exigirVinculo)
    {
        var lista = ler();
        if (exigirVinculo && !Reconhece(d, lista))
            throw new IOException("O vínculo da porta USB mudou. Confira o acesso ao M999.");
        return lista;
    }

    internal async Task<PerfilMouse> PerfilAsync(DispositivoUsb d, CancellationToken janela, Aplicacao? aplicar = null,
        bool exigirVinculo = false)
    {
        if (pedido != null) throw new InvalidOperationException("Aguarde a operação atual.");
        var origem = Monitor.Origem(d);
        if (origem != Vinculo.PeloUsuario || !HidLinux.MesmoMouse(d, Monitor.Visiveis))
            throw new InvalidOperationException("Confirme novamente a conexão USB.");
        List<DispositivoUsb> Listar() => ListarPara(d, exigirVinculo);
        using var fonte = CancellationTokenSource.CreateLinkedTokenSource(janela);
        pedido = fonte;
        try
        {
            var perfil = await Task.Run(() => aplicar == null
                ? HidLinux.LerPerfil(d, origem, Listar, fonte.Token, TesteDePerfil)
                : HidLinux.AplicarPerfil(d, origem, Listar, fonte.Token, aplicar, TesteDePerfil));
            fonte.Token.ThrowIfCancellationRequested();
            if (!Monitor.Marcado(d) || !HidLinux.MesmoMouse(d, Monitor.Visiveis))
                throw new IOException("A conexão mudou durante a operação.");
            return perfil;
        }
        finally { pedido = null; }
    }

    internal async Task<string> ConsultarBateriaAsync(DispositivoUsb d, CancellationToken janela, bool exigirVinculo = false)
    {
        if (pedido != null)
            return "Consulta de bateria em andamento.";
        var origem = Monitor.Origem(d);
        using var fonte = CancellationTokenSource.CreateLinkedTokenSource(janela);
        pedido = fonte;
        try
        {
            var resposta = await Task.Run(() =>
                HidLinux.ConsultarBateria(d, origem, () => ListarPara(d, exigirVinculo), fonte.Token, TransporteDeTeste));
            if (fonte.IsCancellationRequested)
                return "Consulta cancelada.";
            if (Monitor.Anotar(d, resposta.Carga))
                Mudou?.Invoke();
            else if (resposta.Carga != null)
                return "A conexão mudou. A leitura foi descartada.";
            return resposta.Mensagem;
        }
        finally
        {
            pedido = null;
        }
    }

    public async Task AtualizarAsync()
    {
        if (lendo || Mudou == null)
            return;
        lendo = true;
        int atual = ciclo;
        try
        {
            var dados = await Task.Run(ler);
            if (atual != ciclo)
                return;
            var anterior = Monitor.Ativo;
            Monitor.Atualizar(dados);
            if (pedido != null && (anterior == null || !Monitor.Marcado(anterior) ||
                !HidLinux.MesmoMouse(anterior, dados)))
                pedido.Cancel();
        }
        catch (Exception ex)when (ex is IOException or UnauthorizedAccessException)
        {
            if (atual != ciclo)
                return;
            pedido?.Cancel();
            Monitor.Interromper(true);
        }
        finally
        {
            lendo = false;
        }

        Mudou?.Invoke();
    }
}

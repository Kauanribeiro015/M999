using Avalonia.Threading;

namespace M999;
internal enum EstadoPorta { SemVinculo, SemAcesso, Pronta }
internal enum AtividadeUsb { Recente, EmMovimento, AposPausa }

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
    private int operacoes;
    private uint? contador;
    private DateTimeOffset? atividade;
    private DateTimeOffset? pausaPendente;
    private (uint Antes, DateTimeOffset Fim)? consultaDaBase;
    internal bool Ocupada => pedido != null;
    // Com relógio controlado, o teste solicita cada amostra em AtualizarAsync.
    internal bool VarreduraPeriodica { get; init; } = true;
    internal Func<DispositivoUsb, CancellationToken, CargaUsb?>? TransporteDeTeste { get; init; }
    internal Func<byte[], byte[]?>? TesteDePerfil { get; init; }
    internal Func<CanalHid, bool> PortaVinculada { get; init; } = HidLinux.PortaVinculada;
    public MonitorUsb Monitor { get; internal init; } = new();

    internal EstadoPorta VerificarPorta(DispositivoUsb alvo) => VerificarPorta(alvo, Monitor.Visiveis);
    internal bool Reconhece(DispositivoUsb alvo) => VerificarPorta(alvo) == EstadoPorta.Pronta;
    internal bool PodeAtivar(DispositivoUsb alvo, bool exigirVinculo) =>
        VerificarPorta(alvo, Monitor.Visiveis, exigirVinculo) == EstadoPorta.Pronta;

    // O receptor pode continuar conectado com o mouse dormindo. Só o aumento
    // entre duas amostras passivas da mesma conexão sugere uso recente.
    internal bool PodeConsultarNovamente(DispositivoUsb alvo, AtividadeUsb uso = AtividadeUsb.Recente)
    {
        if (HidLinux.CaboApto(alvo)) return uso != AtividadeUsb.AposPausa;
        var sinal = uso == AtividadeUsb.AposPausa ? atividade ?? pausaPendente : atividade;
        if (sinal is not { } hora) return false;
        double segundos = (Monitor.Agora() - hora).TotalSeconds;
        // Uma consulta durante o movimento não deve consumir a futura
        // verificação da base. Esse sinal só vale uma vez, após a pausa.
        if (segundos < 0 || segundos >= 10 || !HidLinux.MesmoReceptor(alvo, Monitor.Visiveis)) return false;
        return uso switch
        {
            AtividadeUsb.EmMovimento => segundos < timer.Interval.TotalSeconds,
            AtividadeUsb.AposPausa => segundos >= 7,
            _ => true
        };
    }

    private void LimparAtividade()
    {
        atividade = pausaPendente = null;
        consultaDaBase = null;
        contador = null;
    }

    private void ObservarAtividade(IReadOnlyList<DispositivoUsb> dados, int antes)
    {
        const uint margemRepouso = 4, pedidoEResposta = 2;
        if (dados is not [var d] || d.Transferencias is not uint atual || !HidLinux.ReceptorApto(d))
        {
            LimparAtividade();
            return;
        }
        if (Ocupada || antes != operacoes) return;
        var consulta = consultaDaBase;
        consultaDaBase = null;
        if (!HidLinux.MesmoReceptor(d, Monitor.Visiveis) || atual < contador)
            atividade = pausaPendente = null;
        // No 0104 parado, a transição de repouso gerou quatro transferências.
        // Um pedido e a resposta de outro programa também podem gerar um par.
        else if (contador is uint anterior && atual - anterior > margemRepouso) atividade = Monitor.Agora();
        // O encaixe pode coincidir com a última consulta antes do repouso.
        // Só a primeira amostra seguinte pode recuperar esse movimento.
        // Desconte o pedido e a resposta do app, além das quatro do repouso.
        else if (consulta is { } c && atual >= c.Antes && atual - c.Antes > margemRepouso + pedidoEResposta)
        {
            var agora = Monitor.Agora();
            if ((agora - c.Fim).TotalSeconds is >= 0 and < 3)
                pausaPendente = agora;
        }
        contador = atual;
    }

    // O tráfego do app nunca conta como atividade para as leituras periódicas.
    private void EncerrarPedido(bool conferirEncaixe = false, bool verificarMovimento = false)
    {
        pedido = null;
        consultaDaBase = verificarMovimento && contador is uint n ? (n, Monitor.Agora()) : null;
        pausaPendente = conferirEncaixe ? atividade : null;
        atividade = null;
        contador = null;
        operacoes++;
    }

    // O link do udev pode aparecer antes da permissão da sessão do KDE.
    // A bandeja distingue as duas etapas. Só Pronta autoriza o acesso automático.
    private EstadoPorta VerificarPorta(DispositivoUsb alvo, IReadOnlyList<DispositivoUsb> encontrados,
        bool exigirVinculo = true)
    {
        if (encontrados is not [var atual] || !HidLinux.MesmoMouse(alvo, encontrados) ||
            HidLinux.Preparar(atual) is not { Interface: "01" } canal || (exigirVinculo && !PortaVinculada(canal)))
            return EstadoPorta.SemVinculo;
        var acesso = atual.Interfaces.Single(i => i.Numero == "01").Acessos;
        return acesso?.Any(a => a.No == canal.No && a.Leitura == true && a.Escrita == true) == true
            ? EstadoPorta.Pronta : EstadoPorta.SemAcesso;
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
        if (VarreduraPeriodica) timer.Start();
        _ = AtualizarAsync();
    }

    public void Sair(Action notificar)
    {
        Mudou -= notificar;
        if (Mudou != null)
            return;
        timer.Stop();
        pedido?.Cancel();
        LimparAtividade();
        ciclo++;
        Monitor.Interromper(false);
        Monitor.LimparHistorico();
    }

    public void Confirmar(string chave, bool valor)
    {
        if (Monitor.Confirmar(chave, valor))
        {
            pedido?.Cancel();
            pausaPendente = null;
            consultaDaBase = null;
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
        if (exigirVinculo && VerificarPorta(d, lista) != EstadoPorta.Pronta)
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
        finally { EncerrarPedido(); }
    }

    internal async Task<string> ConsultarBateriaAsync(DispositivoUsb d, CancellationToken janela,
        bool exigirVinculo = false, bool aposPausa = false)
    {
        if (pedido != null)
            return "Consulta de bateria em andamento.";
        var origem = Monitor.Origem(d);
        bool conferirEncaixe = false;
        bool verificarMovimento = false;
        using var fonte = CancellationTokenSource.CreateLinkedTokenSource(janela);
        pedido = fonte;
        try
        {
            var resposta = await Task.Run(() =>
                HidLinux.ConsultarBateria(d, origem, () => ListarPara(d, exigirVinculo), fonte.Token, TransporteDeTeste));
            if (fonte.IsCancellationRequested)
                return "Consulta cancelada.";
            if (Monitor.Anotar(d, resposta.Carga))
            {
                // Um eco também pode coincidir com o último movimento antes
                // do encaixe. Preserve a pausa sem contar o próprio pedido.
                if (resposta.Carga is not { Carregando: true })
                {
                    verificarMovimento = aposPausa || resposta.Carga == null;
                    conferirEncaixe = !aposPausa && atividade != null &&
                        !PodeConsultarNovamente(d, AtividadeUsb.AposPausa);
                }
                Mudou?.Invoke();
            }
            else if (resposta.Carga != null)
                return "A conexão mudou. A leitura foi descartada.";
            return resposta.Mensagem;
        }
        finally { EncerrarPedido(conferirEncaixe, verificarMovimento); }
    }

    public async Task AtualizarAsync()
    {
        if (lendo || Mudou == null)
            return;
        lendo = true;
        int atual = ciclo;
        int antes = operacoes;
        try
        {
            var dados = await Task.Run(ler);
            if (atual != ciclo)
                return;
            var anterior = Monitor.Ativo;
            ObservarAtividade(dados, antes);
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
            LimparAtividade();
            Monitor.Interromper(true);
        }
        finally
        {
            lendo = false;
        }

        Mudou?.Invoke();
    }
}

namespace M999;
public sealed record MudancaUsb(DispositivoUsb Aparelho, bool Chegou, DateTime Hora);
public enum EstadoUsb
{
    Buscando,
    Indisponivel,
    Ausente,
    AConfirmar,
    Varios,
    Mouse,
    Receptor
}

// A lista contém somente o M999 e pistas específicas dele. Um receptor pode
// ficar no USB mesmo com o mouse desligado. A identidade vale por conexão.
public sealed class MonitorUsb
{
    internal Func<DateTimeOffset> Agora { get; init; } = () => DateTimeOffset.Now;
    private readonly List<MudancaUsb> eventos = [];
    private List<DispositivoUsb> atuais = [];
    private string? escolha;
    private bool iniciou;
    public bool Erro { get; private set; }
    public bool Iniciou => iniciou;
    public IReadOnlyList<DispositivoUsb> Visiveis => atuais;
    public IReadOnlyList<MudancaUsb> Historico => eventos;
    public int VersaoLog { get; private set; }
    internal bool FaltaNivelUsb => Ativo is not { BateriaHid: not null, NivelPendente: false };
    // Só para exibir o horário da última medição na bandeja, sem alimentar alertas.
    internal CargaUsb? UltimaCargaReceptor { get; private set; }

    public DispositivoUsb? Ativo
    {
        get
        {
            var marcado = atuais.FirstOrDefault(Marcado);
            if (marcado != null)
                return marcado;
            var peloNome = atuais.Where(d => Identificacao.Avaliar(d) == Vinculo.PeloNome).ToList();
            return peloNome.Count == 1 ? peloNome[0] : null;
        }
    }

    public EstadoUsb Estado => Erro ? EstadoUsb.Indisponivel : !iniciou ? EstadoUsb.Buscando : Ativo is { } d ? (Identificacao.Receptor(d) ? EstadoUsb.Receptor : EstadoUsb.Mouse) : atuais.Count == 0 ? EstadoUsb.Ausente : atuais.Count > 1 ? EstadoUsb.Varios : EstadoUsb.AConfirmar;

    public static string Chave(DispositivoUsb d) => Identificacao.Chave(d);
    public bool Marcado(DispositivoUsb d) => escolha == Chave(d) && Identificacao.PodeConfirmar(d);
    public Vinculo Origem(DispositivoUsb d) => Marcado(d) ? Vinculo.PeloUsuario : Identificacao.Avaliar(d);
    public string Nome(DispositivoUsb d) => Origem(d) switch
    {
        Vinculo.PeloNome or Vinculo.PeloUsuario => Identificacao.Receptor(d) ? "Receptor do M999 Ultra" : Identificacao.Catalogo.Modelo,
        _ when d.VidPid == "320f:226f" => "Receptor 2,4 GHz a confirmar",
        _ when d.VidPid == "320f:22a4" => "Cabo USB a confirmar",
        _ => Identificacao.Receptor(d) ? "Receptor a confirmar" : "USB a confirmar"
    };
    public string Parecer(DispositivoUsb d)
    {
        if (Origem(d) == Vinculo.Candidato)
        {
            if (!d.Interfaces.Any(i => i.Mouse))
                return "Sem interface de mouse. Pode ser um acessório. O dispositivo fica apenas no diagnóstico.";
            if (d.Instancia <= 0)
                return "Aguardando o número de conexão USB do Linux. Tente reconectar o M999 Ultra.";
            if (HidLinux.ReceptorApto(d))
                return "Outros modelos usam o mesmo código. Se este receptor é do seu M999, marque a caixa à esquerda e clique em Consultar.";
            if (HidLinux.CaboApto(d))
                return "Se este cabo está ligado ao seu M999, marque a caixa à esquerda e use F7 para consultar a bateria.";
            return "O código USB pode ser compartilhado. Marque a caixa à esquerda somente se este item for do seu M999 Ultra.";
        }

        string origem = Marcado(d) ? "Confirmado por você nesta conexão." : "Identificado pelo nome USB e pela interface de mouse.";
        if (HidLinux.CaboApto(d)) return origem + " F7 consulta a bateria pelo cabo. F8 mostra os ajustes na janela principal.";
        return origem + (Identificacao.Receptor(d) ? " O receptor pode continuar conectado com o mouse desligado." : " Os perfis ficam no computador.");
    }

    public static string Carga(DispositivoUsb d, bool portugues = true)
    {
        if (d.NivelPendente)
            return portugues ? "Carregando • Aguardando percentual" : "Charging • Waiting for battery level";
        if (d.BateriaHid is { } leitura)
            return leitura.Resumo(portugues);
        if (d.BateriaLinux is not int n)
            return portugues ? "Não informada" : "Not reported";
        string estado = portugues ? " • Carregando" : " • Charging";
        return n + "%" + (d.CarregandoLinux == true ? estado : "");
    }

    // A leitura voluntária pertence à mesma conexão e expira sem nova consulta.
    internal bool Anotar(DispositivoUsb d, CargaUsb? carga)
    {
        if (!Marcado(d) || !HidLinux.MesmoMouse(d, atuais))
            return false;
        int pos = atuais.FindIndex(Marcado);
        if (pos < 0) return false;
        // Após reconectar o 0104, o sinal de carga pode chegar antes do nível.
        // Guarde a resposta para o diagnóstico. Só mostre zero se houver outra
        // indicação de bateria baixa ainda válida nesta conexão.
        var atual = atuais[pos];
        bool pendente = carga is { Percentual: 0, Carregando: true } &&
            atual.BateriaLinux != 0 && atual.Percentual is not (>= 0 and <= 15);
        atuais[pos] = atual.ComBateria(carga, pendente);
        UltimaCargaReceptor = null;
        return true;
    }

    public bool Confirmar(string chave, bool valor)
    {
        var d = atuais.FirstOrDefault(item => Chave(item) == chave);
        if (d == null || !Identificacao.PodeConfirmar(d))
            return false;
        if (!valor || chave != escolha)
        {
            if (Ativo is { BateriaHid: not null } anterior) Anotar(anterior, null);
            UltimaCargaReceptor = null;
        }
        if (valor)
            escolha = chave;
        else if (escolha == chave)
            escolha = null;
        return true;
    }

    public void LimparHistorico()
    {
        eventos.Clear();
        VersaoLog++;
    }

    public void Interromper(bool erro)
    {
        Erro = erro;
        iniciou = false;
        escolha = null;
        UltimaCargaReceptor = null;
        atuais = [];
    }

    public List<MudancaUsb> Atualizar(List<DispositivoUsb> encontrados)
    {
        Erro = false;
        var novos = encontrados.Where(d => Identificacao.Avaliar(d) != Vinculo.Ignorado).OrderBy(d => d.Porta, StringComparer.Ordinal).ToList();
        List<MudancaUsb> mudancas = [];
        if (iniciou)
        {
            var agora = DateTime.Now;
            foreach (var saiu in Identificacao.Novos(novos, atuais))
                mudancas.Add(new(saiu, false, agora));
            foreach (var entrou in Identificacao.Novos(atuais, novos))
                mudancas.Add(new(entrou, true, agora));
            foreach (var item in mudancas)
                eventos.Insert(0, item);
            if (eventos.Count > 80)
                eventos.RemoveRange(80, eventos.Count - 80);
            if (mudancas.Count != 0)
                VersaoLog++;
        }

        if (escolha != null)
        {
            var antes = atuais.FirstOrDefault(Marcado);
            var depois = novos.FirstOrDefault(Marcado);
            if (antes == null || depois == null || antes.Produto != depois.Produto || antes.Fabricante != depois.Fabricante || antes.RevisaoUsb != depois.RevisaoUsb)
            {
                escolha = null;
                UltimaCargaReceptor = null;
            }
            else if (!HidLinux.MesmoMouse(antes, novos))
                UltimaCargaReceptor = null;
            else if (antes.BateriaHid is { } carga)
            {
                var idade = Agora() - carga.Hora;
                if (idade >= TimeSpan.Zero && idade < TimeSpan.FromMinutes(2))
                    novos[novos.IndexOf(depois)] = depois.ComBateria(carga, antes.NivelPendente && depois.BateriaLinux != 0);
                else if (idade >= TimeSpan.FromMinutes(2) && !antes.NivelPendente)
                    UltimaCargaReceptor = antes.BateriaReceptor;
            }
        }

        atuais = novos;
        iniciou = true;
        return mudancas;
    }

    public static int ListarNoTerminal(bool verificar)
    {
        try
        {
            var m = new MonitorUsb();
            m.Atualizar(LeitorUsb.Listar());
            if (m.Visiveis.Count == 0)
                Console.WriteLine("King Ultra M999 não detectado.");
            foreach (var d in m.Visiveis)
            {
                Console.WriteLine($"{m.Nome(d)} • {d.Produto} • {d.VidPid} • USB {d.Porta} • bateria {Carga(d)}");
                Console.WriteLine(HidLinux.MouseApto(d)
                    ? "Abra o diagnóstico USB, confirme a conexão do M999 e clique em Consultar."
                    : m.Parecer(d));
                foreach (var i in d.Interfaces)
                    Console.WriteLine($"HID {i.Numero}  {string.Join(" ", i.Hidraw)}  {PermissaoHid.Resumir(i)}  {string.Join(" ", i.Usos)}");
                if (HidLinux.MouseApto(d))
                    Console.WriteLine($"Revisão {d.RevisaoUsb} • HID 01 compatível com a consulta de bateria (relatório 04, 64 bytes).");
            }

            if (!verificar)
                return 0;
            if (m.Ativo is not { } ativo)
            {
                if (m.Visiveis.Count > 0)
                    Console.WriteLine("Para confirmar esta conexão, abra o diagnóstico e use F6.");
                return 3;
            }

            var mensagem = HidLinux.Conferir(ativo, m.Origem(ativo), () => LeitorUsb.Listar());
            Console.WriteLine(mensagem);
            return mensagem.StartsWith("HID verificado", StringComparison.Ordinal) ? 0 : 4;
        }
        catch (Exception e)when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(e.Message);
            return 2;
        }
    }
}

using System.Text.Json;

namespace M999;
// As medições pertencem à janela do diagnóstico. Nunca salvar outras portas,
// números de série, conteúdo de dispositivos ou perfis do usuário.
public sealed class RelatorioUsb(MonitorUsb monitor)
{
    public static readonly string[] Etapas = ["M999 Ultra", "Receptor 2,4 GHz", "Cabo de dados", "Base USB"];
    private sealed record Amostra(DispositivoUsb Dispositivo, string Identificacao, DateTimeOffset Hora);
    private readonly Dictionary<int, Amostra> medidas = [];
    public bool TemLeituras => medidas.Count > 0;
    public string Resumo => string.Join("   •   ", medidas.OrderBy(x => x.Key).Select(x => Etapas[x.Key] + "  " + x.Value.Dispositivo.VidPid));

    public bool JaGuardou(int etapa) => medidas.ContainsKey(etapa);
    public void LimparMedidas() => medidas.Clear();
    public void Guardar(int etapa, string chave)
    {
        if (etapa < 0 || etapa >= Etapas.Length)
            throw new ArgumentOutOfRangeException(nameof(etapa));
        var d = monitor.Visiveis.FirstOrDefault(item => MonitorUsb.Chave(item) == chave);
        if (d == null)
            throw new InvalidOperationException("O dispositivo saiu da lista. Aguarde a próxima leitura.");
        string origem = monitor.Origem(d) switch
        {
            Vinculo.PeloNome => "nome_usb",
            Vinculo.PeloUsuario => "confirmado_pelo_usuario",
            _ => "a_confirmar"
        };
        medidas[etapa] = new(d, origem, DateTimeOffset.Now);
    }

    public string Json()
    {
        if (!TemLeituras)
            throw new InvalidOperationException("Guarde uma leitura antes de exportar.");
        var doc = new
        {
            Formato = "m999-diagnostico-usb-v2",
            ModeloAlvo = Identificacao.Catalogo.Modelo,
            EtapasIndicadasPeloUsuario = medidas.OrderBy(x => x.Key).Select(x => new { Etapa = Etapas[x.Key], x.Value.Hora, x.Value.Identificacao, x.Value.Dispositivo, InterfaceHidCandidata = HidLinux.Preparar(x.Value.Dispositivo)?.Interface }),
            EventosUsb = monitor.Historico.Reverse().Where(e => medidas.Values.Any(a => a.Dispositivo.Porta == e.Aparelho.Porta && a.Dispositivo.VidPid == e.Aparelho.VidPid)).Select(e => new { e.Hora, Evento = e.Chegou ? "conectado" : "removido", e.Aparelho.Porta, e.Aparelho.VidPid })
        };
        return JsonSerializer.Serialize(doc, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true });
    }

    public string Exportar(string pasta)
    {
        string dados = Json();
        Directory.CreateDirectory(pasta);
        string caminho = Path.Combine(pasta, $"M999-USB-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}.json");
        var opcoes = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (OperatingSystem.IsLinux())
            opcoes.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var arquivo = new FileStream(caminho, opcoes);
        using var escritor = new StreamWriter(arquivo);
        escritor.WriteLine(dados);
        return caminho;
    }
}

using System.Text.Json.Serialization;

namespace M999;

public sealed record CargaUsb(int Percentual, bool Carregando, DateTimeOffset Hora)
{
    // O texto é calculado na hora. O JSON continua contendo apenas os três dados da leitura.
    public string Resumo(bool portugues = true)
    {
        string estado = Carregando ? "Carregando" : "Sem recarga";
        if (!portugues)
            estado = Carregando ? "Charging" : "Not charging";
        return $"{Percentual}% • {estado}";
    }
}

public sealed record DispositivoUsb(
    string Porta,
    string VidPid,
    string Fabricante,
    string Produto,
    string RevisaoUsb,
    List<InterfaceHid> Interfaces,
    int? BateriaLinux = null,
    int Instancia = 0,
    bool? CarregandoLinux = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CargaUsb? BateriaReceptor { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CargaUsb? BateriaCabo { get; init; }
    // Os relatórios anteriores continuam usando bateria_receptor. O cabo
    // tem sua própria fonte, separada também dos dados de power_supply.
    [JsonIgnore] internal CargaUsb? BateriaHid => VidPid switch
    {
        "320f:22a4" => BateriaCabo,
        "320f:226f" => BateriaReceptor,
        _ => null
    };
    [JsonIgnore] internal bool NivelPendente { get; init; }
    [JsonIgnore] internal uint? Transferencias { get; init; }
    [JsonIgnore] public int? Percentual => NivelPendente ? null : BateriaHid?.Percentual ?? BateriaLinux;
    [JsonIgnore] public bool? Carregando => BateriaHid?.Carregando ?? CarregandoLinux;

    internal DispositivoUsb ComBateria(CargaUsb? carga, bool pendente) => this with
    {
        BateriaCabo = VidPid == "320f:22a4" ? carga : null,
        BateriaReceptor = VidPid == "320f:226f" ? carga : null,
        NivelPendente = pendente
    };
}

public sealed record InterfaceHid(
    string Numero,
    List<string> Hidraw,
    List<string> Usos,
    bool DescritorLido,
    bool Mouse,
    List<FormatoHid>? Relatorios = null,
    bool Completo = false,
    List<PermissaoHid>? Acessos = null);

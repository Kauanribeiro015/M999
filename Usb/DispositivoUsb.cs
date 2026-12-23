using System.Text.Json.Serialization;

namespace M999;

public sealed record CargaReceptor(int Percentual, bool Carregando, DateTimeOffset Hora)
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
    public CargaReceptor? BateriaReceptor { get; init; }
    [JsonIgnore] internal bool NivelPendente { get; init; }
    [JsonIgnore] public int? Percentual => NivelPendente ? null : BateriaReceptor?.Percentual ?? BateriaLinux;
    [JsonIgnore] public bool? Carregando => BateriaReceptor?.Carregando ?? CarregandoLinux;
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

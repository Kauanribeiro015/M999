using System.Text.Json;
using System.Text.RegularExpressions;

namespace M999;
// O arquivo embutido identifica um único modelo. Os dois IDs são pistas, não provas.
public sealed record CodigoM999(string VidPid, bool PossivelReceptor);
public sealed record CatalogoM999(string Modelo, CodigoM999[] Codigos);
public enum Vinculo
{
    Ignorado,
    Candidato,
    PeloNome,
    PeloUsuario
}

public static class Identificacao
{
    public static CatalogoM999 Catalogo { get; } = Carregar();

    public const string UsoMouse = "0001:0002";
    private static CatalogoM999 Carregar()
    {
        using var dados = typeof(Identificacao).Assembly.GetManifestResourceStream("M999.Catalogo");
        return JsonSerializer.Deserialize<CatalogoM999>(dados!) ?? throw new InvalidDataException("Catálogo do M999 Ultra inválido.");
    }

    private static bool Contem(string texto, string padrao) => Regex.IsMatch(texto, padrao, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    public static bool FormatoValido(string id) => Contem(id, @"\A[0-9a-f]{4}:[0-9a-f]{4}\z");
    public static bool NomeDoModelo(string nome) => Contem(nome, @"(?<![a-z0-9])m[\s_-]?999(?:ultra)?(?![a-z0-9])|(?<![a-z0-9])k[i1]ng[\s_-]*ultra(?![a-z0-9])");
    private static bool OutroModelo(string nome) => Contem(nome, @"(?<![a-z0-9])m[\s_-]?(?!999(?:ultra)?(?![a-z0-9]))\d{3,}|(?<![a-z0-9])(lite|pro|mini|max|plus)(?![a-z0-9])");
    public static CodigoM999? Codigo(string id) => Catalogo.Codigos.SingleOrDefault(c => c.VidPid.Equals(id, StringComparison.OrdinalIgnoreCase));
    public static bool Candidato(string id, string nome) => FormatoValido(id) && !OutroModelo(nome) && (Codigo(id) != null || NomeDoModelo(nome));
    public static bool Receptor(DispositivoUsb d) => Codigo(d.VidPid)?.PossivelReceptor == true || Contem(d.Produto, @"\b(receiver|dongle|receptor)\b");
    public static Vinculo Avaliar(DispositivoUsb d)
    {
        if (!Candidato(d.VidPid, d.Produto))
            return Vinculo.Ignorado;
        var identificado = NomeDoModelo(d.Produto);
        bool marca = Contem(d.Fabricante + " " + d.Produto, @"\bredragon\b");
        bool conhecido = Codigo(d.VidPid) != null;
        if (!conhecido && !marca && !d.VidPid.StartsWith("320f:", StringComparison.OrdinalIgnoreCase))
            return Vinculo.Ignorado;
        if (identificado && d.Interfaces.Any(i => i.Mouse) && (conhecido || marca))
            return Vinculo.PeloNome;
        // Mesmo ID ou mesmo fabricante não identifica um M999 sem outros sinais.
        return Vinculo.Candidato;
    }

    public static bool PodeConfirmar(DispositivoUsb d) => Avaliar(d) != Vinculo.Ignorado && d.Interfaces.Any(i => i.Mouse) && d.Instancia > 0;
    // devnum muda se o aparelho voltar antes do próximo ciclo de detecção.
    public static string Chave(DispositivoUsb d) => $"{d.Porta}/{d.VidPid.ToLowerInvariant()}/{d.Instancia}";
    public static List<DispositivoUsb> Novos(List<DispositivoUsb> antes, List<DispositivoUsb> depois)
    {
        var anteriores = antes.Select(Chave).ToHashSet();
        return depois.Where(d => !anteriores.Contains(Chave(d))).ToList();
    }
}

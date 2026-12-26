namespace M999;

public static partial class HidLinux
{
    // EVISION 0104 com o cabo de dados direto no M999. A 00 também
    // declara teclado. Toda a comunicação do perfil fica na interface 01.
    internal static bool CaboApto(DispositivoUsb d) =>
        d is { VidPid: "320f:22a4", Fabricante: "EVISION", Produto: "3-mode mouse",
            RevisaoUsb: "0104", Instancia: > 0 } && d.Interfaces.Count == 3 &&
        d.Interfaces.Any(i => i is { Numero: "00", Mouse: true, Completo: true, DescritorLido: true } &&
            i.Usos.SequenceEqual(["0001:0000", Identificacao.UsoMouse, "0001:0006", "0001:0080", "000c:0001"])) &&
        d.Interfaces.Any(i => CanalM999(i) && i.Usos.SequenceEqual(["000c:0001", "ff1c:0092"]) &&
            i.Relatorios!.SequenceEqual([new FormatoHid(2, "Input", 3), new(4, "Input", 64), new(4, "Output", 64)])) &&
        d.Interfaces.Any(i => i is { Numero: "02", Mouse: false, Completo: true, DescritorLido: true } &&
            i.Usos.SequenceEqual(["ffef:0000"]) && i.Relatorios?.SequenceEqual(
                [new FormatoHid(5, "Feature", 64), new(5, "Input", 64), new(5, "Output", 64)]) == true) &&
        Preparar(d)?.Interface == "01";

    private static bool MesmoCabo(DispositivoUsb d, IReadOnlyList<DispositivoUsb> encontrados) =>
        CaboApto(d) && encontrados is [var atual] && CaboApto(atual) &&
        Identificacao.Chave(atual) == Identificacao.Chave(d) && Preparar(atual)!.No == Preparar(d)!.No;

    internal static bool MesmoMouse(DispositivoUsb d, IReadOnlyList<DispositivoUsb> encontrados) =>
        MesmoReceptor(d, encontrados) || MesmoCabo(d, encontrados);

    // Limite adicional do transporte direto. Uma leitura nunca abre uma sessão
    // de gravação. Mesmo na gravação, só admita as tabelas que foram escolhidas.
    private static bool PacoteCaboPermitido(ReadOnlySpan<byte> pacote, Aplicacao? aplicar)
    {
        if (pacote.Length != 64 || pacote[0] != 4 || pacote[7] != 0) return false;
        int n = pacote[4];
        int posicao = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(pacote[5..]);
        if (n > 24 || pacote[(8 + n)..].ContainsAnyExcept((byte)0)) return false;
        if (pacote[3] is 3 or 5 or 7 or 8) return !pacote[8..].ContainsAnyExcept((byte)0);
        if (aplicar == null) return false;
        bool botoes = aplicar.Partes.HasFlag(Parte.Botoes);
        return pacote[3] switch
        {
            1 or 2 => n == 0 && posicao == 0,
            6 => (aplicar.Partes & (Parte.Dpi | Parte.Taxa | Parte.Desempenho)) != 0 &&
                 n > 0 && posicao + n <= PerfilMouse.Tamanho,
            9 => botoes && n > 0 && posicao + n <= PerfilMouse.Tabela,
            0x15 => botoes && aplicar.ConfirmarBanco && n > 0 && posicao + n <= MacrosMouse.Capacidade,
            _ => false
        };
    }
}

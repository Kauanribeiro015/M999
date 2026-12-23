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

    internal static bool MesmoAlvoDeLeitura(DispositivoUsb d, IReadOnlyList<DispositivoUsb> encontrados) =>
        MesmoReceptor(d, encontrados) || MesmoCabo(d, encontrados);

    private static PerfilMouse LerPorCabo(DispositivoUsb alvo, Vinculo origem, Func<List<DispositivoUsb>> listar,
        CancellationToken cancelar, Func<byte[], byte[]?>? teste)
    {
        if (origem != Vinculo.PeloUsuario)
            throw new InvalidOperationException("Confirme o M999 conectado pelo cabo USB.");
        if (!consulta.Wait(0))
            throw new InvalidOperationException("Já existe uma operação USB em andamento.");
        try
        {
            bool Presente() => MesmoCabo(alvo, listar());
            void Verificar()
            {
                cancelar.ThrowIfCancellationRequested();
                if (!Presente()) throw new IOException("Conecte só o M999 pelo cabo e confirme a conexão novamente.");
            }

            Verificar();
            using var arquivo = teste == null ? AbrirCanalValidado(alvo, Presente) : null;
            var protocolo = new ProtocoloPerfil(pedido =>
            {
                // Admitir apenas consultas do modelo, perfil, fábrica e botões.
                if (pedido[3] is not (3 or 5 or 7 or 8) || pedido.AsSpan(8).ContainsAnyExcept((byte)0))
                    throw new InvalidOperationException("O modo por cabo só permite ler os ajustes.");
                Verificar();
                return teste == null ? Trocar(arquivo!, pedido, cancelar) : teste(pedido);
            });
            var leitura = protocolo.LerDados();
            if (!leitura.Igual(protocolo.LerDados()))
                throw new IOException("As duas leituras por cabo foram diferentes. Consulte o mouse novamente.");
            Verificar();
            return leitura;
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException("Sem acesso ao cabo. Use permitir-receptor.sh --cabo e tente de novo.");
        }
        finally { consulta.Release(); }
    }
}

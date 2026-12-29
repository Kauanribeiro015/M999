using System.Buffers.Binary;

namespace M999;

public static partial class HidLinux
{
    internal static PerfilMouse LerPerfil(DispositivoUsb alvo, Vinculo origem, Func<List<DispositivoUsb>> listar,
        CancellationToken cancelar, Func<byte[], byte[]?>? teste = null) =>
        ComMouse(alvo, origem, listar, cancelar, teste, null);

    internal static PerfilMouse AplicarPerfil(DispositivoUsb alvo, Vinculo origem, Func<List<DispositivoUsb>> listar,
        CancellationToken cancelar, Aplicacao pedido, Func<byte[], byte[]?>? teste = null) =>
        ComMouse(alvo, origem, listar, cancelar, teste, pedido);

    private static PerfilMouse ComMouse(DispositivoUsb alvo, Vinculo origem, Func<List<DispositivoUsb>> listar,
        CancellationToken cancelar, Func<byte[], byte[]?>? teste, Aplicacao? aplicar)
    {
        bool cabo = CaboApto(alvo);
        if (origem != Vinculo.PeloUsuario || (!cabo && !ReceptorApto(alvo)))
            throw new InvalidOperationException("Confirme a conexão USB do M999 antes de continuar.");
        if (!consulta.Wait(0))
            throw new InvalidOperationException("Já existe uma operação USB em andamento.");
        try
        {
            bool Presente() => MesmoMouse(alvo, listar());
            void Verificar()
            {
                cancelar.ThrowIfCancellationRequested();
                if (!Presente())
                    throw new IOException("Confira a conexão. Use somente o cabo direto ou o receptor do M999.");
            }

            Verificar();
            using var arquivo = teste == null ? AbrirCanalValidado(alvo, Presente) : null;
            var protocolo = new ProtocoloPerfil(pedido =>
            {
                if (cabo && !PacoteCaboPermitido(pedido, aplicar))
                    throw new InvalidOperationException("Operação fora dos ajustes autorizados para o cabo.");
                Verificar();
                return teste == null ? Trocar(arquivo!, pedido, cancelar) : teste(pedido);
            }, cabo);
            var resultado = aplicar == null ? protocolo.Ler() : protocolo.Aplicar(aplicar);
            Verificar();
            return resultado;
        }
        catch (UnauthorizedAccessException) when (cabo && aplicar == null)
        {
            throw new UnauthorizedAccessException("Sem acesso ao cabo. Use permitir-receptor.sh --vincular-cabo no Konsole.");
        }
        finally { consulta.Release(); }
    }
}

// O modelo 0104 usa relatórios de 64 bytes com até 24 bytes por transferência.
// A API pública desta classe oferece só as duas operações da tela de perfis.
internal sealed class ProtocoloPerfil(Func<byte[], byte[]?> trocar, bool cabo = false)
{
    private const int Bloco = 24;

    private byte[] Enviar(byte comando, int inicio = 0, int tamanho = 0, ReadOnlySpan<byte> carga = default)
    {
        var pedido = new byte[64];
        pedido[0] = 4;
        pedido[3] = comando;
        pedido[4] = checked((byte)tamanho);
        BinaryPrimitives.WriteUInt16LittleEndian(pedido.AsSpan(5), checked((ushort)inicio));
        carga.CopyTo(pedido.AsSpan(8, Bloco));
        ushort soma = 0;
        foreach (byte b in pedido.AsSpan(3)) soma += b;
        BinaryPrimitives.WriteUInt16LittleEndian(pedido.AsSpan(1), soma);

        var resposta = trocar(pedido);
        int minimo = comando switch { 0xaa => 9, 3 or 5 or 7 or 8 => 8 + tamanho, _ => 8 };
        if (resposta == null || resposta.Length < minimo || resposta.Length > 64 || resposta[7] != 0 ||
            !resposta.AsSpan(0, 7).SequenceEqual(pedido.AsSpan(0, 7)))
            throw new IOException("O mouse não confirmou a operação. Mova o mouse e leia os ajustes novamente.");
        return resposta[8..minimo];
    }

    private byte[] LerBlocos(byte comando, int total)
    {
        var dados = new byte[total];
        for (int i = 0; i < total; i += Bloco)
            Enviar(comando, i, Math.Min(Bloco, total - i)).CopyTo(dados, i);
        return dados;
    }

    private void Acordado()
    {
        if (!cabo && Enviar(0xaa)[0] != 0xff)
            throw new IOException("Acorde o mouse em 2,4 GHz e tente novamente.");
    }

    internal PerfilMouse Ler()
    {
        Acordado();
        var perfil = LerDados();
        if (cabo && !perfil.Igual(LerDados()))
            throw new IOException("As duas leituras por cabo foram diferentes. Consulte o mouse novamente.");
        Acordado();
        return perfil;
    }

    // O estado do rádio (AA) só se aplica ao receptor. Os dois caminhos
    // conferem a identificação, o sensor e os botões de fábrica antes do perfil.
    private PerfilMouse LerDados()
    {
        var baseUsb = LerBlocos(3, 24);
        if (BinaryPrimitives.ReadUInt16LittleEndian(baseUsb) != 0x55aa || baseUsb[5] != 42 ||
            baseUsb[6] != 24 || baseUsb[7] != 21 || BinaryPrimitives.ReadUInt16LittleEndian(baseUsb.AsSpan(9)) != 0x70 ||
            LerBlocos(5, 1)[0] != 0 || !LerBlocos(7, 24).AsSpan().StartsWith(PerfilMouse.Fabrica))
            throw new InvalidDataException("O modelo, o sensor ou o perfil do mouse não é compatível.");
        var perfil = LerBlocos(5, PerfilMouse.Tamanho);
        var teclas = LerBlocos(8, PerfilMouse.Tabela);
        return new(perfil, teclas);
    }

    private void GravarBlocos(byte comando, ReadOnlySpan<byte> dados)
    {
        Acordado();
        Enviar(1);
        try
        {
            Acordado();
            for (int i = 0; i < dados.Length; i += Bloco)
            {
                int tamanho = Math.Min(Bloco, dados.Length - i);
                Enviar(comando, i, tamanho, dados.Slice(i, tamanho));
            }
        }
        finally
        {
            // Sem nova tentativa nem troca de descritor. Se a conexão mudou,
            // o transporte bloqueia inclusive o encerramento no novo dispositivo.
            Acordado();
            Enviar(2);
        }
    }

    internal PerfilMouse Aplicar(Aplicacao pedido)
    {
        var antes = pedido.Anterior;
        var (destino, banco) = antes.Planejar(pedido.Destino, pedido.Partes, pedido.Botoes, pedido.BancoAnterior);
        if (banco != null && (!pedido.ConfirmarBanco || pedido.Botoes == null))
            throw new InvalidOperationException("Confirme a substituição do banco de macros antes do envio.");
        if (banco == null && antes.Igual(destino)) throw new InvalidOperationException("Não há alterações para aplicar.");
        if (!antes.Igual(Ler()))
            throw new IOException("Os ajustes do mouse mudaram. Confira de novo antes de aplicar.");
        if (pedido.RevalidarCopia is { } copia && !copia.ContinuaSalvo(pedido.Pasta))
            throw new IOException("A cópia das macros mudou. Confira os botões antes de enviar.");
        antes.SalvarCopia(pedido.Pasta);
        if (antes.TemMacros && pedido.BancoAnterior?.MesmosVinculos(antes) == true && pedido.Partes.HasFlag(Parte.Botoes))
            pedido.BancoAnterior.Guardar(pedido.Pasta, historico: true);
        try
        {
            if (!destino.Dados.SequenceEqual(antes.Dados))
            {
                GravarBlocos(6, destino.Dados);
                var conferido = Ler();
                if (!conferido.Dados.SequenceEqual(destino.Dados) || !conferido.Teclas.SequenceEqual(antes.Teclas))
                    throw new IOException();
                if (banco == null && conferido.Igual(destino)) return conferido;
            }
            if (banco != null)
            {
                // Nenhum botão deve apontar para uma sequência pela metade.
                // Desvincular só as macros reconhecidas e já incluídas na seleção.
                var durante = antes;
                if (antes.TemMacros)
                {
                    durante = antes.Alterar(new Profile(), Parte.Botoes, antes.BotoesComMacro);
                    if (durante.TemMacros) throw new InvalidDataException("O banco ainda tem vínculos.");
                    GravarBlocos(9, durante.Teclas);
                    var livre = Ler();
                    if (!livre.Dados.SequenceEqual(destino.Dados) || !livre.Teclas.SequenceEqual(durante.Teclas))
                        throw new IOException("Não foi possível liberar o banco.");
                }
                // O M999 não oferece uma leitura de eventos conhecida. Exigir resposta a
                // cada bloco e conferir o perfil antes de habilitar qualquer vínculo.
                GravarBlocos(0x15, banco);
                var aposBanco = Ler();
                if (!aposBanco.Dados.SequenceEqual(destino.Dados) || !aposBanco.Teclas.SequenceEqual(durante.Teclas))
                    throw new IOException("O perfil mudou durante o envio das macros.");
            }
            GravarBlocos(9, destino.Teclas);
            var resultado = Ler();
            if (!resultado.Igual(destino)) throw new IOException();
            return resultado;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or OperationCanceledException)
        {
            throw new IOException("Gravação não confirmada. Pode haver mudanças parciais. Use Ler do mouse para conferir.", e);
        }
    }
}

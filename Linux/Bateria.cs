using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tests")]

namespace M999;

internal sealed record ResultadoBateria(CargaUsb? Carga, string Mensagem);

public static partial class HidLinux
{
    // Bateria e perfil usam a mesma validação do canal USB e o mesmo bloqueio.
    private const uint HidDesc = 0x90044802;
    private static int sequencia = Random.Shared.Next(65535);
    private static readonly SemaphoreSlim consulta = new(1, 1);

    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LerMapa(SafeFileHandle fd, nuint pedido, [In, Out] byte[] descritor);
    [DllImport("libc", EntryPoint = "write", SetLastError = true)]
    private static extern nint Enviar(SafeFileHandle fd, byte[] dados, nuint quantidade);
    [DllImport("libc", EntryPoint = "read", SetLastError = true)]
    private static extern nint Receber(SafeFileHandle fd, [Out] byte[] dados, nuint quantidade);

    internal static bool ReceptorApto(DispositivoUsb d) =>
        d is { VidPid: "320f:226f", Fabricante: "Telink", Produto: "2.4G Wireless Receiver",
               RevisaoUsb: "0104", Instancia: > 0 } &&
        d.Interfaces.Count == 2 &&
        d.Interfaces.Any(i => i.Numero == "00" && i.Mouse && i.Completo && i.Usos.Contains(Identificacao.UsoMouse)) &&
        d.Interfaces.Any(i => CanalM999(i) &&
            i.Usos.SequenceEqual(["0001:0006", "000c:0001", "ff1c:0092"]) &&
            i.Relatorios!.SequenceEqual([new FormatoHid(1, "Input", 9), new(1, "Output", 2),
                new(2, "Input", 3), new(4, "Input", 64), new(4, "Output", 64)])) &&
        Preparar(d)?.Interface == "01";

    internal static bool MesmoReceptor(DispositivoUsb d, IReadOnlyList<DispositivoUsb> encontrados)
    {
        if (!ReceptorApto(d) || encontrados.Any(e => e.VidPid == "320f:22a4"))
            return false;
        var outros = encontrados.Where(e => e.VidPid == "320f:226f").ToArray();
        return outros.Length == 1 && ReceptorApto(outros[0]) &&
            Identificacao.Chave(outros[0]) == Identificacao.Chave(d) &&
            Preparar(outros[0])!.No == Preparar(d)!.No;
    }

    internal static bool MouseApto(DispositivoUsb d) => ReceptorApto(d) || CaboApto(d);

    // O pedido tem ID 04 e um número para identificar a resposta desta vez.
    // O restante do relatório de saída de 64 bytes fica preenchido com zero.
    internal static byte[] PedidoBateria(ushort numero)
    {
        if (numero == 0) throw new ArgumentOutOfRangeException(nameof(numero));
        byte[] pedido = new byte[64];
        pedido[0] = 4;
        BinaryPrimitives.WriteUInt16LittleEndian(pedido.AsSpan(1), numero);
        pedido[3] = 0x1a;
        pedido[4] = 2;
        return pedido;
    }

    // Na revisão 0104, o receptor também pode devolver uma cópia do pedido.
    // Nesse caso, 00 00 não distingue bateria vazia de ausência de medição.
    // Com indicação de recarga, até 0% é uma leitura utilizável.
    private static bool TemLeitura(ReadOnlySpan<byte> dados) =>
        dados.Length is >= 10 and <= 64 && dados[7] == 0 &&
        dados[8] <= 100 && dados[9] <= 2 && (dados[8] != 0 || dados[9] != 0);

    internal static CargaUsb? InterpretarBateria(ReadOnlySpan<byte> dados, ushort numero)
    {
        if (numero == 0 || !TemLeitura(dados) || dados[0] != 4 ||
            BinaryPrimitives.ReadUInt16LittleEndian(dados[1..]) != numero ||
            dados[3] != 0x1a || dados[4] != 2 || dados[5] != 0 || dados[6] != 0)
            return null;
        return new(dados[8], dados[9] is 1 or 2, DateTimeOffset.Now);
    }

    internal static ResultadoBateria ConsultarBateria(DispositivoUsb alvo, Vinculo origem,
        Func<List<DispositivoUsb>> listar, CancellationToken cancelar,
        Func<DispositivoUsb, CancellationToken, CargaUsb?>? transporte = null)
    {
        if (origem != Vinculo.PeloUsuario)
            return new(null, "Confirme primeiro a conexão USB do seu M999 Ultra.");
        if (!MouseApto(alvo))
            return new(null, "F7 exige um M999 compatível com a interface 01 do cabo ou do receptor.");
        bool cabo = CaboApto(alvo);
        if (!consulta.Wait(0))
            return new(null, "Já existe uma consulta de bateria em andamento.");
        try
        {
            cancelar.ThrowIfCancellationRequested();
            var lista = listar();
            if (!MesmoMouse(alvo, lista))
                return new(null, "Conecte apenas o cabo direto ou o receptor do M999 e confirme de novo a conexão.");
            cancelar.ThrowIfCancellationRequested();
            var carga = transporte == null ? ConsultarCargaUsb(alvo, listar, cancelar) : transporte(alvo, cancelar);
            cancelar.ThrowIfCancellationRequested();
            if (!MesmoMouse(alvo, listar()))
                return new(null, "A conexão mudou durante a consulta. Leitura descartada.");
            if (carga == null)
                return new(null, cabo ? "Sem resposta válida de bateria. Confira o cabo e tente F7 de novo."
                    : "Sem resposta válida de bateria. Mova o mouse ou encaixe-o na base e tente F7 de novo.");
            string fonte = cabo ? "Cabo USB" : "Receptor";
            return new(carga, $"{fonte} às {carga.Hora:HH:mm:ss} • {carga.Resumo()}. Leitura válida por 2 minutos. F7 consulta de novo.");
        }
        catch (UnauthorizedAccessException)
        {
            return new(null, cabo ? "Sem acesso à interface 01. Confira a permissão em permitir-receptor.sh --cabo."
                : "Sem acesso à interface 01. Confira a permissão temporária em permitir-receptor.sh.");
        }
        catch (OperationCanceledException)
        {
            return new(null, "Consulta cancelada.");
        }
        catch (IOException)
        {
            return new(null, "Não foi possível validar o M999 ou concluir a consulta HID. Confira a conexão e use F6.");
        }
        catch (PlatformNotSupportedException)
        {
            return new(null, "A consulta de bateria requer Linux x86-64.");
        }
        finally
        {
            consulta.Release();
        }
    }

    private static SafeFileHandle AbrirCanalValidado(DispositivoUsb alvo, Func<bool> presente)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException();
        if (!presente())
            throw new IOException("A conexão USB mudou. Confirme novamente.");
        var canal = Preparar(alvo)!;
        int fd = Abrir(canal.No, SomenteLeitura | 2); // O_RDWR, sem seguir links e sem bloquear a leitura
        if (fd < 0)
        {
            if (Marshal.GetLastPInvokeError() is 1 or 13) throw new UnauthorizedAccessException();
            throw new IOException();
        }

        var arquivo = new SafeFileHandle((IntPtr)fd, ownsHandle: true);
        try
        {
            ValidarArquivo(arquivo, alvo, presente);
            return arquivo;
        }
        catch
        {
            arquivo.Dispose();
            throw;
        }
    }

    private static void ValidarArquivo(SafeFileHandle arquivo, DispositivoUsb alvo, Func<bool> presente)
    {
        // Valida no descritor de arquivo aberto para evitar usar um hidraw reaproveitado.
        if (LerInfo(arquivo, HidRawInfo, out var id) < 0 || id.Bus != BusUsb ||
            id.Vendor != 0x320f || $"320f:{id.Product:x4}" != alvo.VidPid ||
            LerTamanho(arquivo, HidDescSize, out var tamanho) < 0 || tamanho is <= 0 or > 4096)
            throw new IOException();
        var dados = new byte[4100]; // struct hidraw_report_descriptor
        BinaryPrimitives.WriteInt32LittleEndian(dados, tamanho);
        if (LerMapa(arquivo, HidDesc, dados) < 0 || BinaryPrimitives.ReadInt32LittleEndian(dados) != tamanho)
            throw new IOException();
        var mapa = DescritorHid.Analisar(dados[4..(4 + tamanho)]);
        var esperado = alvo.Interfaces.Single(CanalM999);
        if (!mapa.Completo || !mapa.Usos.SequenceEqual(esperado.Usos) ||
            !mapa.Relatorios.SequenceEqual(esperado.Relatorios!) || !presente())
            throw new IOException();

    }

    private static CargaUsb? ConsultarCargaUsb(DispositivoUsb alvo, Func<List<DispositivoUsb>> listar,
        CancellationToken cancelar)
    {
        using var arquivo = AbrirCanalValidado(alvo, () => MesmoMouse(alvo, listar()));
        sequencia = sequencia % 65535 + 1;
        ushort numero = (ushort)sequencia;
        var pedido = PedidoBateria(numero);
        var resposta = Trocar(arquivo, pedido, cancelar);
        return resposta == null ? null : InterpretarBateria(resposta, numero);
    }

    // Uma resposta vazia de bateria não encerra o prazo da consulta. Os comandos
    // de perfil têm outras regras e podem confirmar a operação sem dados extras.
    internal static bool RespostaEsperada(ReadOnlySpan<byte> pedido, ReadOnlySpan<byte> resposta) =>
        pedido.Length >= 7 && resposta.Length is >= 8 and <= 64 &&
        resposta[..7].SequenceEqual(pedido[..7]) && (pedido[3] != 0x1a || TemLeitura(resposta));

    private static byte[]? Trocar(SafeFileHandle arquivo, byte[] pedido, CancellationToken cancelar)
    {
        cancelar.ThrowIfCancellationRequested();
        if (Enviar(arquivo, pedido, (nuint)pedido.Length) != pedido.Length)
            throw new IOException();

        var tempo = Stopwatch.StartNew();
        byte[] entrada = new byte[65];
        while (tempo.ElapsedMilliseconds < 1000)
        {
            cancelar.ThrowIfCancellationRequested();
            int lidos = (int)Receber(arquivo, entrada, (nuint)entrada.Length);
            if (lidos < 0 && Marshal.GetLastPInvokeError() is 4 or 11)
            {
                Thread.Sleep(10);
                continue;
            }
            if (lidos <= 0) throw new IOException();
            if (RespostaEsperada(pedido, entrada.AsSpan(0, lidos)))
                return entrada[..lidos];
            Array.Clear(entrada); // nenhum evento bruto vai para arquivo, interface ou log
        }
        return null;
    }
}

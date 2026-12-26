using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace M999;
// Os códigos de retorno do Linux distinguem uma permissão negada de um nó removido.
public sealed record PermissaoHid(string No, bool? Leitura, bool? Escrita, string Estado)
{
    public static string Resumir(InterfaceHid i)
    {
        var estados = i.Acessos?.Select(a => a.Estado).Distinct().ToList();
        return estados?.Count switch
        {
            1 => estados[0],
            > 1 => "Variável",
            _ => "Sem nó"
        };
    }
}

public sealed record CanalHid(string No, string Interface, string VidPid, string Instancia, List<FormatoHid> Formatos);
public sealed record IdentidadeHid(uint Barramento, string VidPid, int TamanhoDescritor);
public static partial class HidLinux
{
    // Linux x86-64. Valores conferidos com <fcntl.h> e <linux/hidraw.h>.
    private const int AtFdcwd = -100, AtEaccess = 0x200, Leitura = 4, Escrita = 2;
    private const int SomenteLeitura = 0xA0800; // O_RDONLY | O_CLOEXEC | O_NOFOLLOW | O_NONBLOCK
    private const uint HidRawInfo = 0x80084803, HidDescSize = 0x80044801, BusUsb = 3;
    [StructLayout(LayoutKind.Sequential)]
    private struct Dados
    {
        public uint Bus;
        public ushort Vendor, Product;
    }

    [DllImport("libc", EntryPoint = "faccessat", SetLastError = true)]
    private static extern int Acesso(int dirfd, string arquivo, int modo, int flags);
    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int Abrir(string arquivo, int modo);
    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LerInfo(SafeFileHandle fd, nuint pedido, out Dados dados);
    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LerTamanho(SafeFileHandle fd, nuint pedido, out int tamanho);
    public static bool NoValido(string no) => Regex.IsMatch(no, @"\A/dev/hidraw[0-9]{1,6}\z");

    // O udev atribui este link apenas à interface 01 na porta física configurada.
    // Um hidrawN salvo em disco poderia apontar para outro aparelho no próximo login.
    internal static bool PortaVinculada(CanalHid canal)
    {
        if (!OperatingSystem.IsLinux() || canal.Interface != "01" || !NoValido(canal.No)) return false;
        string? vinculo = canal.VidPid switch
        {
            "320f:226f" => "/dev/m999/receptor-0104",
            "320f:22a4" => "/dev/m999/cabo-0104",
            _ => null
        };
        if (vinculo == null) return false;
        try
        {
            return File.ResolveLinkTarget(vinculo, true)?.FullName == canal.No;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool? Verificar(string caminho, int modo, out int erro)
    {
        if (Acesso(AtFdcwd, caminho, modo, AtEaccess) == 0)
        {
            erro = 0;
            return true;
        }

        erro = Marshal.GetLastPInvokeError();
        return erro is 1 or 13 or 30 ? false : null;
    }

    public static PermissaoHid Permissoes(string no)
    {
        if (!NoValido(no) || !OperatingSystem.IsLinux())
            return new(no, null, null, "Indisponível");
        // faccessat consulta os direitos da sessão sem abrir, ler ou escrever no dispositivo.
        var r = Verificar(no, Leitura, out int er);
        var w = Verificar(no, Escrita, out int ew);
        string estado = (r, w) switch
        {
            (true, true) => "Ler e gravar",
            (true, false) => "Só leitura",
            (false, true) => "Só escrita",
            (false, false) => "Sem acesso",
            _ when er == 2 || ew == 2 => "Ausente",
            _ => "Indefinido"
        };
        return new(no, r, w, estado);
    }

    // Sem escolher hidraw0 por convenção. Os números podem mudar a cada conexão.
    public static CanalHid? Preparar(DispositivoUsb d)
    {
        if (!Identificacao.PodeConfirmar(d))
            return null;
        // Nos dois modos USB observados a interface 01 usa Input/Output.
        // Os relatórios Feature da 00 e da 02 não são usados nesta consulta.
        var candidatos = d.Interfaces.Where(i => i.Usos.Contains("ff1c:0092") &&
            i.Relatorios?.Any(f => f.Id == 4 && f.Tipo is "Input" or "Output") == true).ToArray();
        if (candidatos.Length > 0)
        {
            if (candidatos.Length != 1 || !CanalM999(candidatos[0]))
                return null;
            var i = candidatos[0];
            return new(i.Hidraw[0], i.Numero, d.VidPid, Identificacao.Chave(d),
                i.Relatorios!.Where(f => f.Id == 4).ToList());
        }

        // Somente conferência de metadados (F6) para outros descritores.
        // A revisão observada não pode trocar de interface se a 01 falhar.
        if (d.RevisaoUsb == "0104" && Identificacao.Codigo(d.VidPid) != null)
            return null;
        var opcoes = d.Interfaces.Where(i => i.Completo && i.DescritorLido && i.Hidraw.Count == 1 &&
            NoValido(i.Hidraw[0]) && i.Usos.Any(u => u.StartsWith("ff", StringComparison.OrdinalIgnoreCase)) &&
            i.Relatorios?.Any(f => f.Tipo == "Feature") == true).ToArray();
        if (opcoes.Length != 1)
            return null;
        var alvo = opcoes[0];
        return new(alvo.Hidraw.Single(), alvo.Numero, d.VidPid, Identificacao.Chave(d),
            alvo.Relatorios!.Where(r => r.Tipo == "Feature").ToList());
    }

    private static bool CanalM999(InterfaceHid i) =>
        i.Numero == "01" && i.Completo && i.DescritorLido && !i.Mouse &&
        i.Hidraw.Count == 1 && NoValido(i.Hidraw[0]) && i.Usos.Contains("ff1c:0092") &&
        i.Relatorios?.Where(f => f.Id == 4).OrderBy(f => f.Tipo, StringComparer.Ordinal)
            .SequenceEqual([new FormatoHid(4, "Input", 64), new FormatoHid(4, "Output", 64)]) == true;

    public static string Conferir(DispositivoUsb esperado, Vinculo origem, Func<List<DispositivoUsb>> listar, Func<string, IdentidadeHid>? consultar = null)
    {
        if (origem is not (Vinculo.PeloNome or Vinculo.PeloUsuario) || (origem == Vinculo.PeloNome && Identificacao.Avaliar(esperado) != Vinculo.PeloNome) || !Identificacao.PodeConfirmar(esperado))
            return "O diagnóstico HID exige um M999 Ultra identificado ou confirmado nesta conexão.";
        var canal = Preparar(esperado);
        if (canal == null)
            return "Não foi encontrada uma única interface HID compatível com descritor completo.";
        bool Presente()
        {
            var atual = listar().FirstOrDefault(d => Identificacao.Chave(d) == canal.Instancia);
            return atual != null && atual.Produto == esperado.Produto && atual.Fabricante == esperado.Fabricante && Preparar(atual)is { } novo && novo.No == canal.No && novo.Interface == canal.Interface && novo.Formatos.SequenceEqual(canal.Formatos);
        }

        try
        {
            if (!Presente())
                return "A conexão mudou. Atualize a lista antes de conferir.";
            var info = (consultar ?? ConsultarKernel)(canal.No);
            if (info.Barramento != BusUsb || !info.VidPid.Equals(canal.VidPid, StringComparison.OrdinalIgnoreCase) || info.TamanhoDescritor <= 0 || !Presente())
                return "O dispositivo mudou ou os dados HID divergem da leitura USB.";
            return $"HID verificado em {canal.No} • {info.VidPid} • descritor de {info.TamanhoDescritor} bytes. Sem enviar comandos.";
        }
        catch (UnauthorizedAccessException)
        {
            return "O Linux negou a leitura da interface HID. Confira as permissões da sessão.";
        }
        catch (IOException)
        {
            return "Não foi possível conferir a interface HID. Reconecte o dispositivo e atualize a lista.";
        }
        catch (PlatformNotSupportedException)
        {
            return "A verificação direta está disponível em Linux x86-64.";
        }
    }

    // Chamado apenas por F6 ou --verificar-hid. Não há leitura de cliques, envio de
    // pacotes ou operações GET/SET_FEATURE. Os dois ioctls consultam dados do kernel.
    private static IdentidadeHid ConsultarKernel(string no)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException();
        if (!NoValido(no))
            throw new IOException();
        int fd = Abrir(no, SomenteLeitura);
        if (fd < 0)
        {
            if (Marshal.GetLastPInvokeError()is 1 or 13)
                throw new UnauthorizedAccessException();
            throw new IOException();
        }

        using var arquivo = new SafeFileHandle((IntPtr)fd, ownsHandle: true);
        if (LerInfo(arquivo, HidRawInfo, out var info) < 0 || LerTamanho(arquivo, HidDescSize, out int tamanho) < 0)
            throw new IOException();
        return new(info.Bus, $"{info.Vendor:x4}:{info.Product:x4}", tamanho);
    }
}

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace M999;
public static class Desktop
{
    public static string AutoPath => Path.Combine(Store.ConfigHome, "autostart", "m999-preview3.desktop");
    public static string AppPath => Environment.GetEnvironmentVariable("APPIMAGE")is string path && Path.IsPathFullyQualified(path) ? path : Environment.ProcessPath ?? throw new IOException("Executável indisponível.");

    public static string Exec(string name)
    {
        if (!Path.IsPathFullyQualified(name) || name.Any(char.IsControl))
            throw new InvalidDataException("Caminho inválido.");
        var b = new StringBuilder("\"");
        foreach (char c in name)
        {
            if (c is '"' or '\\' or '`' or '$')
                b.Append('\\');
            if (c == '%')
                b.Append('%');
            b.Append(c);
        }

        return b.Append('"').ToString().Replace("\\", "\\\\");
    }

    // O arquivo .desktop é exclusivo deste usuário e só é criado após clicar em OK.
    public static void Autostart(bool enable, string path, string executable)
    {
        if (File.Exists(path) && !File.ReadAllText(path).Contains("X-M999-Managed=true"))
            throw new IOException("Já existe outra entrada de inicialização com esse nome.");
        if (!enable)
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }

        string cmd = Exec(executable);
        if (Path.GetFileName(executable) == "dotnet")
            cmd += " " + Exec(typeof(App).Assembly.Location);
        Store.AtomicText(path, $"""
            [Desktop Entry]
            Type=Application
            Name=King Ultra M999 • {Program.Edicao}
            Exec={cmd} --autostart
            Terminal=false
            X-M999-Managed=true
            X-GNOME-Autostart-enabled=true

            """);
    }

    static ProcessStartInfo Command(string file, params string[] args)
    {
        var start = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string a in args)
            start.ArgumentList.Add(a);
        return start;
    }

    public static bool HasTray()
    {
        if (!OperatingSystem.IsLinux())
            return false;
        try
        {
            var cmd = Command("gdbus", "call", "--session", "--dest", "org.freedesktop.DBus", "--object-path", "/org/freedesktop/DBus", "--method", "org.freedesktop.DBus.NameHasOwner", "org.kde.StatusNotifierWatcher");
            using var p = Process.Start(cmd);
            if (p == null)
                return false;
            if (!p.WaitForExit(900))
            {
                p.Kill();
                return false;
            }

            return p.ExitCode == 0 && p.StandardOutput.ReadToEnd().Contains("true");
        }
        catch
        {
            return false;
        }
    }

    public static void AbrirPonteiro()
    {
        const string kcm = "/usr/bin/kcmshell6";
        if (!File.Exists(kcm)) throw new IOException("Abra as configurações de mouse do seu ambiente gráfico.");
        using var processo = Process.Start(new ProcessStartInfo(kcm, "kcm_mouse") { UseShellExecute = false });
    }

    public static void NotifyBattery(int battery, bool real=false)
    {
        if (!OperatingSystem.IsLinux())
            return;
        try
        {
            using var process = Process.Start(Command("notify-send", real ? "King Ultra M999 • USB" : "M999 • Simulação", "Bateria baixa • " + battery + "%"));
        }
        catch
        { /* O indicador e o aviso dentro da janela continuam disponíveis. */
        }
    }
}

// Abrir o programa novamente restaura a janela que já estava na bandeja.
public sealed class Instance : IDisposable
{
    internal sealed class AlreadyRunningException() : IOException("O M999 já está aberto.") { }

    const int LockExclusive = 2, LockNonBlocking = 4, WouldBlock = 11;
    const int SharingViolation = unchecked((int)0x80070020);
    [DllImport("libc", EntryPoint = "flock", SetLastError = true)]
    static extern int Lock(SafeFileHandle file, int operation);

    readonly SafeFileHandle handle;
    readonly string request;
    public Instance(string folder)
    {
        Directory.CreateDirectory(folder);
        request = Path.Combine(folder, "show.request");
        bool stale = File.Exists(request);
        try
        {
            handle = OpenLock(Path.Combine(folder, "app.lock"));
        }
        catch (IOException e) when (e.HResult == (OperatingSystem.IsLinux() ? WouldBlock : SharingViolation))
        {
            Store.AtomicText(request, "open");
            throw new AlreadyRunningException();
        }

        if (stale)
        {
            try { File.Delete(request); }
            catch { handle.Dispose(); throw; }
        }
    }

    static SafeFileHandle OpenLock(string path)
    {
        var file = File.OpenHandle(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        // No Linux, o runtime pode ignorar o bloqueio do FileShare. Confirme o
        // mesmo flock no descritor e mantenha-o aberto enquanto a janela existir.
        if (OperatingSystem.IsLinux() && Lock(file, LockExclusive | LockNonBlocking) != 0)
        {
            int error = Marshal.GetLastPInvokeError();
            file.Dispose();
            throw new IOException(Marshal.GetPInvokeErrorMessage(error), error);
        }
        return file;
    }

    public bool Request()
    {
        if (!File.Exists(request))
            return false;
        try
        {
            File.Delete(request);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Dispose() => handle.Dispose();
}

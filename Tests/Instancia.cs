using System.Diagnostics;
using M999;

static class TestesInstancia
{
    internal static void Executar(string temp, Action<bool, string> check)
    {
        string home = Path.Combine(temp, "instancia");
        string pasta = Path.Combine(home, "M999-Preview3");
        string pedido = Path.Combine(pasta, "show.request");
        using (var primeira = new Instance(pasta))
        {
            check(Abrir(home) == 0 && primeira.Request() && !primeira.Request(),
                "instância • nova abertura encerra e pede restauração uma única vez");
            if (OperatingSystem.IsLinux())
                check(Abrir(home, semBloqueioRuntime: true) == 0 && primeira.Request(),
                    "instância • exclusão mútua mesmo sem o bloqueio automático do .NET");

            Directory.CreateDirectory(pedido);
            check(Abrir(home) == 1 && Directory.Exists(pedido),
                "instância • erro ao entregar o pedido impede a segunda abertura");
            Directory.Delete(pedido);
        }
        using (var nova = new Instance(pasta))
            check(!nova.Request(), "instância • saída libera o bloqueio sem deixar pedido pendente");

        string bloqueio = Path.Combine(pasta, "app.lock");
        File.Delete(bloqueio);
        Directory.CreateDirectory(bloqueio);
        check(Abrir(home) == 1 && !File.Exists(pedido),
            "instância • falha de acesso ao bloqueio encerra com erro sem solicitar restauração");
    }

    // Testa a entrada do aplicativo em outro processo, sem acesso ao perfil real.
    static int Abrir(string home, bool semBloqueioRuntime = false)
    {
        var inicio = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardError = true,
            ArgumentList = { typeof(App).Assembly.Location, "--simulador" }
        };
        inicio.Environment["XDG_CONFIG_HOME"] = home;
        inicio.Environment.Remove("DISPLAY");
        inicio.Environment.Remove("WAYLAND_DISPLAY");
        if (semBloqueioRuntime) inicio.Environment["DOTNET_SYSTEM_IO_DISABLEFILELOCKING"] = "1";
        using var processo = Process.Start(inicio) ?? throw new IOException("Falha ao iniciar o M999.");
        if (!processo.WaitForExit(15000))
        {
            processo.Kill();
            throw new TimeoutException("A segunda instância não encerrou.");
        }
        return processo.ExitCode;
    }
}

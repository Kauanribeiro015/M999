using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using System.Reflection;

namespace M999;
internal static class Program
{
    internal const string Edicao = "3.0.2";
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Contains("--version"))
        {
            var versao = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            Console.WriteLine($"M999 {versao?.InformationalVersion.Split('+')[0] ?? Edicao} • USB");
            return;
        }

        if (args.Contains("--help") || args.Contains("--ajuda"))
        {
            Console.WriteLine($"""
                M999 {Edicao} para Linux
                ./M999                  Abrir o King Ultra M999 no último modo escolhido
                ./M999 --real           Iniciar com a leitura USB real
                ./M999 --simulador      Iniciar com valores simulados
                ./M999 --diagnostico    Abrir o diagnóstico USB e mostrar resultados de F6 e F7 no terminal
                ./M999 --listar-usb     Listar apenas o M999 e os candidatos compatíveis
                ./M999 --verificar-hid  Conferir a interface HID identificada, sem enviar comandos
                ./M999 --version        Conferir a versão

                F7    Consultar a bateria pelo cabo USB ou receptor de 2,4 GHz
                F8    Mostrar ou ocultar as ferramentas Linux sem interromper a gravação automática
                F8 → Engrenagem → Language and connection    Escolher Português (Brasil)
                F8 → Engrenagem          Acessar Diagnóstico USB e Idioma e conexão
                """);
            return;
        }

        if (args.Contains("--listar-usb") || args.Contains("--verificar-hid"))
        {
            Environment.ExitCode = MonitorUsb.ListarNoTerminal(args.Contains("--verificar-hid"));
            return;
        }

        App.UsbDireto = args.Contains("--diagnostico");
        App.ModoInicial = args.Contains("--real") ? true : args.Contains("--simulador") ? false : null;
        if (App.UsbDireto)
        {
            AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
            return;
        }
        try
        {
            App.Lease = new Instance(Path.Combine(Store.ConfigHome, "M999-Preview3"));
        }
        catch (Instance.AlreadyRunningException)
        {
            // A primeira instância pode já ter consumido o pedido de restauração.
            return;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("M999 • Falha ao iniciar com acesso exclusivo. " + e.Message);
            Environment.ExitCode = 1;
            return;
        }

        using var lease = App.Lease;
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
    }
}

public class App : Application
{
    internal static bool UsbDireto;
    internal static bool? ModoInicial;
    internal static Instance? Lease;
    TrayIcon? tray;
    MainWindow window = null!;
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
        Resources["SystemAccentColor"] = Color.Parse("#E71919");
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (UsbDireto)
            {
                var diagnostico = new UsbWindow();
                diagnostico.ConsultaConcluida += Console.WriteLine;
                desktop.MainWindow = diagnostico;
                desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
                base.OnFrameworkInitializationCompleted();
                return;
            }
            var loja = new Store();
            if (ModoInicial is bool real) loja.Data.Real = real;
            window = new MainWindow(loja);
            desktop.MainWindow = window;
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(750)
            };
            timer.Tick += (_, _) =>
            {
                if (Lease?.Request() == true)
                    ShowWindow();
            };
            timer.Start();
            void Refresh(bool onlyTime = false)
            {
                try
                {
                    if (onlyTime && tray != null) tray.ToolTipText = window.DicaBandeja;
                    else UpdateMenu();
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e.Message);
                    tray?.Dispose();
                    tray = null;
                }
            }

            window.StateSaved += () => Refresh();
            window.HoraBateriaAtualizada += () => Refresh(onlyTime: true);
            Refresh();
            bool CanHide() => window.Data.Tray && tray != null && Desktop.HasTray();
            window.RequestedMinimize += () =>
            {
                if (CanHide())
                    window.Hide();
                else
                    window.WindowState = WindowState.Minimized;
            };
            window.Opened += Initial;
            void Initial(object? sender, EventArgs e)
            {
                window.Opened -= Initial;
                // Com o vínculo ativo, abrir pelo menu deve exibir a janela mesmo após sair.
                bool login = desktop.Args?.Contains("--autostart") == true;
                if (window.Data.StartHidden && ModoInicial == null &&
                    (login || !(window.Data.AutoConnect || window.Data.AutoBattery)))
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (CanHide())
                            window.Hide();
                        else
                            window.WindowState = WindowState.Minimized;
                    });
            }

            desktop.Exit += (_, _) =>
            {
                timer.Stop();
                tray?.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    void ShowWindow()
    {
        if (!window.IsVisible)
            window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }

    void UpdateMenu()
    {
        var d = window.Data;
        if (!d.Tray)
        {
            if (tray != null)
            {
                tray.IsVisible = false;
                tray.Dispose();
                tray = null;
            }

            return;
        }

        if (tray == null)
        {
            using var stream = AssetLoader.Open(new Uri("avares://M999/Assets/app.png"));
            tray = new TrayIcon
            {
                Icon = new WindowIcon(stream),
                IsVisible = true
            };
            tray.Clicked += (_, _) => ShowWindow();
        }

        tray.ToolTipText = window.DicaBandeja;
        tray.Menu = MenuBandeja(window, ShowWindow);
    }

    internal static NativeMenu MenuBandeja(MainWindow window, Action mostrar)
    {
        var d = window.Data;
        string T(string a, string b) => window.T(a, b);
        NativeMenu menu = new();
        void Command(NativeMenu root, string title, Action run)
        {
            var item = new NativeMenuItem(title);
            item.Click += (_, _) => Dispatcher.UIThread.Post(run);
            root.Items.Add(item);
        }

        // Skin/menu.xml do M999 contém Settings, About e Exit. O clique no
        // ícone continua restaurando a janela. Os atalhos do KDE ficam no F8.
        if (window.LinuxTools)
        {
            Command(menu, T("Open M999", "Abrir M999"), mostrar);
            menu.Items.Add(new NativeMenuItem(window.EstadoBandeja) { IsEnabled = false });
            if (window.BotoesPendentes != 0)
                Command(menu, window.TituloRevisao, () =>
                {
                    if (!window.LinuxTools) return;
                    mostrar();
                    window.RevisarBotoes();
                });
            var profiles = new NativeMenu();
            string marca = window.AplicandoEdicoes ? "…  " : window.BotoesPendentes != 0 ? "⚠  " : "✓  ";
            foreach (var p in d.Profiles)
                Command(profiles, (p == d.Selected ? marca : "") + p.Name, () =>
                {
                    if (window.LinuxTools) window.ProfileAt(d.Profiles.IndexOf(p));
                });
            menu.Items.Add(new NativeMenuItem(T("Profiles", "Perfis")) { Menu = profiles });
        }
        Command(menu, T("Settings", "Configurações"), () =>
        {
            mostrar();
            window.ShowSettings();
        });
        Command(menu, T("About", "Sobre"), () =>
        {
            mostrar();
            window.ShowAbout();
        });
        if (window.LinuxTools)
        {
            Command(menu, T("USB diagnostics", "Diagnóstico USB"), () =>
            {
                if (!window.LinuxTools) return;
                mostrar();
                window.AbrirDiagnostico();
            });
            menu.Items.Add(new NativeMenuItemSeparator());
        }
        Command(menu, T("Exit", "Sair"), () => window.Close());
        return menu;
    }
}

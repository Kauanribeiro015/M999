using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using M999.Telas;

namespace M999;
public partial class MainWindow : Window
{
    readonly Store store;
    internal Settings Data => store.Data;

    Profile P => Data.Selected;

    int tab;
    bool fullscreenStatus;
    bool writing;
    public event Action? StateSaved;
    public event Action? RequestedMinimize;
    internal string T(string en, string br) => Data.Portuguese ? br : en;
    public MainWindow() : this(new Store())
    {
    }

    public MainWindow(Store data, SessaoUsb? origem=null)
    {
        store = data;
        sessao=origem ?? new SessaoUsb();
        InitializeComponent();
        timer.Tick += (_, _) =>
        {
            Notice.IsVisible = false;
            timer.Stop();
        };
        Choices.PointerPressed += (_, e) =>
        {
            if (e.Source == Choices)
            {
                e.Handled = true;
                CloseMenu();
            }
        };
        KeyUp += (_, e) => { if (e.Key == Key.F7) f7Pressionado = false; };
        Deactivated += (_, _) => f7Pressionado = false;
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F7 && e.KeyModifiers == KeyModifiers.None && Data.Real && !fullscreenStatus &&
                !Modal.IsVisible && !Choices.IsVisible && !recording && e.Source is not TextBox)
            {
                e.Handled = true;
                if (f7Pressionado) return;
                f7Pressionado = true;
                AcionarBateria();
            }
            else if (e.Key == Key.Escape)
            {
                if (Choices.IsVisible)
                    CloseMenu();
                else if (Modal.IsVisible)
                    EndDialog();
                else if (fullscreenStatus)
                    ShowSettings();
                else if (tab == 0)
                    Draw();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && Modal.IsVisible && !Choices.IsVisible && accept != null)
            {
                accept();
                e.Handled = true;
            }
        };
        Opened += (_, _) =>
        {
            SincronizarModo();
            if (Screens.ScreenFromWindow(this)is { } screen)
            {
                double scale = Math.Min(1, Math.Min(screen.WorkingArea.Width / (1000 * screen.Scaling), screen.WorkingArea.Height / (640 * screen.Scaling)));
                if (scale < 1)
                {
                    Width = 1000 * scale;
                    Height = 640 * scale;
                }
            }
        };
        Closing += (_, e) =>
        {
            if (gravandoMouse)
            {
                e.Cancel = true;
                return;
            }
            if (observando) sessao.Sair(AtualizarUsb);
            observando=false;
            StopInteractions();
            EndDialog();
            timer.Stop();
        };
        Draw();
        if (store.Warning != null)
            Toast(store.Warning);
    }

    private void ArrastarJanela(object? sender, PointerPressedEventArgs e)
    {
        if (!Modal.IsVisible && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    internal void Save()
    {
        if (writing)
            return;
        writing = true;
        try
        {
            store.Save();
            AtualizarEstadoPerfil();
            StateSaved?.Invoke();
        }
        catch (Exception e)
        {
            Toast("Falha ao salvar no computador. " + e.Message);
        }
        finally
        {
            writing = false;
        }
    }

    void StopInteractions()
    {
        StopPreview();
        if (recording)
            EndDialog();
    }

    void Draw()
    {
        CloseMenu();
        StopInteractions();
        Top.Children.Clear();
        Sidebar.Children.Clear();
        Host.Children.Clear();
        Offline.Children.Clear();
        fullscreenStatus = SemConexao;
        DrawTop();
        DrawSidebar();
        Sidebar.IsVisible = Host.IsVisible = !fullscreenStatus;
        Offline.IsVisible = fullscreenStatus;
        if (fullscreenStatus)
        {
            DrawOffline();
            if (!Data.Real) return;
        }

        switch (tab)
        {
            case 0:
                Host.Children.Add(new Botoes(this));
                break;
            case 1:
                DrawMacros();
                break;
            case 2:
                DrawDpi();
                break;
            case 3:
                DrawPerformance();
                break;
        }
    }

    internal void ProfileAt(int index)
    {
        if (ocupadoPerfil || index < 0 || index >= Data.Profiles.Count)
            return;
        StopInteractions();
        EndDialog();
        Data.Current = index;
        macroIndex = rowIndex = -1;
        Draw();
        Save();
    }

    void DrawTop()
    {
        At(Top, IconButton(Data.Real ? T("Settings • USB", "Configurações • USB") : T("Settings • Simulation", "Configurações • Simulação"), "sysbtn/btn_Skin_normal", ShowSettings, "sysbtn/btn_Skin_hot"), 896, 12, 20, 20);
        At(Top, IconButton("Minimizar", "sysbtn/btn_mini_normal", () =>
        {
            if (RequestedMinimize == null)
                WindowState = WindowState.Minimized;
            else
                RequestedMinimize();
        }, "sysbtn/btn_mini_hot"), 931, 12, 20, 20);
        At(Top, IconButton("Fechar", "sysbtn/btn_close_normal", Close, "sysbtn/btn_close_hot"), 966, 12, 20, 20);
        Title = "King Ultra M999 • 3.0 Preview 3 • " + EstadoBandeja;
        if (fullscreenStatus) return;
        if (Data.Real)
        {
            IndicadorReal();
            return;
        }
        var battery = new Canvas
        {
            Width = 162,
            Height = 30,
            Background = Brushes.Transparent
        };
        if (Data.Connection == Link.Wireless)
            At(battery, Pic("power/wuxian_logo"), 5, 3, 33, 24);
        else if (Data.Connection == Link.Bluetooth)
            At(battery, new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M1 5 L14 18 L8 23 L8 1 L14 6 L1 19"), Stroke = Brushes.White, StrokeThickness = 2 }, 16, 3, 18, 24);
        else
            Put(battery, "USB", 1, 2, 40, 27, 13, true);
        bool low = Data.Battery <= 15 && !Data.Charging;
        double width = Math.Round(52 * Data.Battery / 100d);
        At(battery, Rule(low ? Red : Brushes.White), 99 - width, 7, width, 16);
        // A moldura vazada deixa a carga visível, inclusive quando está em 0%.
        At(battery, Pic(Data.Charging ? "power/powering" : "power/powered"), 41, 3, 62, 24);
        var val = Put(battery, Data.Battery + "%", 108, 0, 53, 30, 13.5);
        val.FontWeight = FontWeight.SemiBold;
        if (low)
            val.Foreground = Brush.Parse("#FF6565");
        At(Top, Art(T("Simulated battery • Edit connection", "Bateria simulada • Editar conexão"), battery, ShowSettings), 524, 72, 162, 30);
    }

    void DrawSidebar()
    {
        Drop(Sidebar, P.Name, Data.Profiles.Select(p => p.Name), ProfileAt, 1, 33, 155, true);
        At(Sidebar, IconButton(T("New profile", "Criar perfil"), "common/profile_add_normal", () => Prompt(T("New profile", "Novo perfil"), Store.Unique("Profile" + (Data.Profiles.Count + 1), Data.Profiles.Select(p => p.Name)), name =>
        {
            StopInteractions();
            store.Add(new(), name);
            macroIndex = rowIndex = -1;
        })), 157, 33, 30, 30);
        string[] names = [T("Button Settings", "Botões"), T("Macro Management", "Macros"), T("Other Settings", "Outros ajustes"), T("Performance Setting", "Desempenho")];
        string[] icons = ["key", "marco", "DPI", "key"];
        for (int i = 0; i < names.Length; i++)
        {
            int n = i;
            var stem = "Control/" + icons[i];
            var layer = Pair(stem + (tab == i ? "_down" : "_normal"), tab == i ? null : stem + "_hot");
            var text = Label(names[i]);
            text.Margin = new Thickness(44, 0, 0, 0);
            text.Foreground = tab == i ? Brushes.White : Brush.Parse("#CACACA");
            layer.Children.Add(text);
            var nav = Art(names[i], layer, () =>
            {
                if (tab != n)
                {
                    tab = n;
                    Draw();
                }
            }, false);
            nav.Name = "Tab" + i;
            At(Sidebar, nav, 0, 98 + i * 35, 187, 35);
        }

        void Rename() => Prompt(T("Rename profile", "Renomear perfil"), P.Name, name => P.Name = Store.Title(name, Data.Profiles.Where(p => p != P).Select(p => p.Name)));
        var current = Btn(P.Name, Rename);
        current.BorderBrush = Brushes.White;
        At(Sidebar, current, 1, 356, 155, 30);
        At(Sidebar, IconButton(T("Rename", "Renomear"), "common/profile_editname_normal", Rename), 157, 356, 30, 30);
        At(Sidebar, new Border { Background = Coal, BorderThickness = new Thickness(1), BorderBrush = Brushes.White }, 0, 526, 187, 35);
        void Tool(int n, string key, string hint, Action action)
        {
            At(Sidebar, IconButton(hint, "common/profile_" + key + "_normal", action), 1 + n * 38.75, 528, 30, 30);
        }

        Tool(0, "import", T("Import profile", "Importar perfil"), () => _ = FileAction(true, true));
        Tool(1, "copy", T("Duplicate profile", "Duplicar perfil"), () => Prompt(T("Duplicate profile", "Duplicar perfil"), Store.Unique(P.Name, Data.Profiles.Select(p => p.Name)), name =>
        {
            StopInteractions();
            store.Add(Store.Copy(P), name);
            macroIndex = rowIndex = -1;
        }));
        Tool(2, "reset", T("Reset profile", "Restaurar perfil"), () => Prompt(T("Reset settings and macros? ", "Restaurar ajustes e apagar macros? ") + P.Name, null, _ =>
        {
            StopInteractions();
            Data.Profiles[Data.Current] = new Profile
            {
                Name = P.Name
            };
            macroIndex = rowIndex = -1;
        }));
        Tool(3, "sub", T("Delete profile", "Excluir perfil"), () => Prompt(T("Delete profile and its macros? ", "Excluir perfil e macros? ") + P.Name, null, _ =>
        {
            StopInteractions();
            store.Delete();
            macroIndex = rowIndex = -1;
        }));
        Tool(4, "export", T("Export profile", "Exportar perfil"), () => _ = FileAction(false, true));
    }

    static readonly FilePickerFileType JsonKind = new("M999 • JSON")
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"]
    };
    async Task FileAction(bool import, bool profile)
    {
        StopInteractions();
        string what = profile ? T("profile", "perfil") : "macro";
        try
        {
            if (import)
            {
                var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = T("Import ", "Importar ") + what, FileTypeFilter = [JsonKind], AllowMultiple = false });
                if (selected.Count == 0)
                    return;
                using var item = selected[0];
                await using var input = await item.OpenReadAsync();
                if (profile)
                {
                    var p = Store.Import<Profile>(input);
                    store.Add(p, Store.Unique(p.Name, Data.Profiles.Select(x => x.Name)));
                    macroIndex = rowIndex = -1;
                }
                else
                {
                    var m = Store.Import<Sequence>(input);
                    m.Name = Store.Unique(m.Name, P.Macros.Select(x => x.Name));
                    AddMacro(m);
                }

                Draw();
                Save();
            }
            else
            {
                if (!profile && CurrentMacro == null)
                {
                    Toast(T("Select a macro.", "Selecione uma macro."));
                    return;
                }

                var bytes = profile ? Store.Export(P) : Store.Export(CurrentMacro!);
                using var output = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = T("Export ", "Exportar ") + what, DefaultExtension = "json", ShowOverwritePrompt = true, SuggestedFileName = (profile ? P.Name : CurrentMacro!.Name) + ".json", FileTypeChoices = [JsonKind] });
                if (output == null)
                    return;
                await using var stream = await output.OpenWriteAsync();
                if (stream.CanSeek)
                    stream.SetLength(0);
                await stream.WriteAsync(bytes);
                await stream.FlushAsync();
            }

            Toast(import ? T("Imported.", "Importação concluída.") : T("Exported.", "Exportação concluída."));
        }
        catch (Exception e)
        {
            Toast(T("File error. ", "Erro no arquivo. ") + e.Message);
        }
    }
}

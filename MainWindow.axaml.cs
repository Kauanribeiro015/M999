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
    internal int? SelectedKey { get; set; }
    bool fullscreenStatus;
    internal bool LinuxTools => Root.Classes.Contains("extended");
    bool f8Pressionado;

    void AlternarFerramentas()
    {
        // Somente a apresentação muda. Não reconstruir a aba, descartar o
        // rascunho nem tocar na sessão USB ou no temporizador de gravação.
        bool versoes = Root.Classes.Contains("versions");
        if (versoes) EndDialog();
        Root.Classes.Set("extended", !LinuxTools);
        if (versoes) ShowVersions();
        StateSaved?.Invoke();
    }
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
        pausaEnvio.Tick += (_, _) => _ = EnviarEdicoesAsync();
        bateriaAuto.Tick += (_, _) => _ = CargaAutomaticaAsync();
        // O driver usa Verdana. No Linux, Inter acompanha o aplicativo.
        if (FontManager.Current.SystemFonts.Any(f => f.Name == "Verdana"))
            FontFamily = new FontFamily("Verdana");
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
        KeyUp += (_, e) =>
        {
            if (e.Key == Key.F7) f7Pressionado = false;
            if (e.Key == Key.F8) f8Pressionado = false;
        };
        Deactivated += (_, _) => f7Pressionado = f8Pressionado = false;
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
            else if (e.Key == Key.F8 && e.KeyModifiers == KeyModifiers.None &&
                (!Modal.IsVisible || Root.Classes.Contains("versions")) && !Choices.IsVisible && !recording &&
                e.Source is not TextBox { IsReadOnly: true })
            {
                e.Handled = true;
                if (!f8Pressionado) AlternarFerramentas();
                f8Pressionado = true;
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
                {
                    SelectedKey = null;
                    Draw();
                }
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
            if (iniciouPelaPorta && Usb.FaltaNivelUsb) _ = CargaAutomaticaAsync();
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
            if (gravandoMouse || enviandoAuto)
            {
                e.Cancel = true;
                return;
            }
            if (automatico?.Pendente == true && !Modal.IsVisible && !recording && diagnostico == null)
            {
                e.Cancel = true;
                _ = FecharAposEnvio();
                return;
            }
            PararAutomatico();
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

    internal void Save(Parte partes = Parte.Nenhuma, int botoes = 0, Action<Profile>? ajuste = null,
        bool selecionarPerfil = false)
    {
        if (writing)
            return;
        writing = true;
        try
        {
            store.Save();
            Agendar(partes, botoes, ajuste, selecionarPerfil);
            AtualizarEstadoPerfil();
            StateSaved?.Invoke();
        }
        catch (Exception e)
        {
            PararAutomatico();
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
        if (index < 0 || index >= Data.Profiles.Count)
            return;
        if (ocupadoPerfil)
        {
            // Conclua a escrita em curso antes de usar a última escolha.
            if (enviandoAuto && automatico != null) proximoPerfil = Data.Profiles[index];
            else Toast(T("Wait for the mouse reading to finish.", "Aguarde a leitura do mouse terminar."));
            Sidebar.Children.Clear();
            DrawSidebar();
            return;
        }
        StopInteractions();
        EndDialog();
        Data.Current = index;
        SelectedKey = null;
        macroIndex = rowIndex = -1;
        Draw();
        Save(selecionarPerfil: true);
    }

    void DrawTop()
    {
        ProfileUsb.Children.Clear();
        estadoPerfil = null;
        chaveAutomatica = null;
        statusAutomatico = null;
        var gear = IconButton(T("Settings", "Configurações"),
            "sysbtn/btn_Skin_normal", ShowVersions, "sysbtn/btn_Skin_hot");
        gear.ContextRequested += (_, e) => { e.Handled = true; ShowSettings(); };
        At(Top, gear, 897, 12, 20, 20);
        At(Top, IconButton("Minimizar", "sysbtn/btn_mini_normal", () =>
        {
            if (RequestedMinimize == null)
                WindowState = WindowState.Minimized;
            else
                RequestedMinimize();
        }, "sysbtn/btn_mini_hot"), 932, 12, 20, 20);
        At(Top, IconButton(T("Close", "Fechar"), "sysbtn/btn_close_normal", Close, "sysbtn/btn_close_hot"), 967, 12, 20, 20);
        Title = $"King Ultra M999 • {Program.Edicao} • {EstadoBandeja}";
        if (fullscreenStatus) return;
        if (Data.Real)
        {
            IndicadorReal();
            return;
        }
        DesenharBateria(Data.Connection, Data.Battery, Data.Charging,
            T("Simulated battery • Edit connection", "Bateria simulada • Editar conexão"), ShowSettings);
    }

    void DesenharBateria(Link link, int? percentual, bool carregando, string dica, Action consultar)
    {
        var tela = new Canvas { Width = 162, Height = 30, Background = Brushes.Transparent };
        if (link == Link.Wireless)
            At(tela, Pic("power/wuxian_logo"), 0, 3, 33, 24);
        else if (link == Link.Bluetooth)
            At(tela, new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M1 5 L14 18 L8 23 L8 1 L14 6 L1 19"), Stroke = Brushes.White, StrokeThickness = 2 }, 10, 3, 18, 24);
        else
            Put(tela, "USB", 0, 0, 33, 30, 13, true);

        bool baixa = percentual is <= 15 && !carregando;
        if (percentual is int n)
        {
            double largura = Math.Round(51 * n / 100d);
            At(tela, Rule(baixa ? Red : Brushes.White), 95 - largura, 7, largura, 16);
        }
        else if (!carregando)
            Put(tela, "?", 44, 0, 51, 30, 13, true);
        At(tela, Pic(carregando ? "power/powering" : "power/powered"), 38, 3, 62, 24);
        var texto = Put(tela, percentual.HasValue ? percentual + "%" : "—", 105, 0, 55, 30);
        if (baixa) texto.Foreground = Brush.Parse("#FF6565");
        At(Top, Art(dica, tela, consultar), 530, 71, 162, 30);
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
            var text = Label(names[i], 13);
            text.Margin = new Thickness(44, 0, 0, 0);
            text.Foreground = tab == i ? Brushes.White : Brush.Parse("#DADADA");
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

        var nome = At(Sidebar, Input(P.Name, 24, true), 1, 356, 155, 30);
        nome.BorderBrush = Brushes.White;
        nome.FontSize = 13;
        string dica = T("Rename profile • Enter to save, Esc to cancel", "Renomear perfil • Enter salva, Esc cancela");
        Avalonia.Automation.AutomationProperties.SetName(nome, dica);
        ToolTip.SetTip(nome, dica);
        void Renomear()
        {
            if (nome.Text == P.Name)
            {
                nome.Focus();
                nome.SelectAll();
                return;
            }
            Guard(() =>
            {
                P.Name = Store.Title(nome.Text, Data.Profiles.Where(p => p != P).Select(p => p.Name));
                // Não recriar a aba atual nem descartar a atribuição que está sendo editada.
                Sidebar.Children.Clear();
                DrawSidebar();
                Save();
            });
        }
        nome.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) Renomear();
            else if (e.Key == Key.Escape) nome.Text = P.Name;
            else return;
            e.Handled = true;
        };
        At(Sidebar, IconButton(T("Rename", "Renomear"), "common/profile_editname_normal", Renomear), 157, 356, 30, 30);
        At(Sidebar, new Border { Background = Coal, BorderThickness = new Thickness(1), BorderBrush = Brushes.White }, 0, 526, 187, 35);
        void Tool(int n, string key, string hint, Action action)
        {
            At(Sidebar, IconButton(hint, "common/profile_" + key + "_normal", action), 1 + n * 39, 527, 30, 30);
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
        Patterns = ["*.json", "*.Json", "*.JSON"],
        MimeTypes = ["application/json"]
    };
    static readonly FilePickerFileType MacroWindows = new("M999 • Windows (.mac)")
    {
        Patterns = ["*.mac", "*.MAC"]
    };
    async Task FileAction(bool import, bool profile)
    {
        StopInteractions();
        string what = profile ? T("profile", "perfil") : "macro";
        try
        {
            if (import)
            {
                var selected = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = T("Import ", "Importar ") + what, FileTypeFilter = profile ? [JsonKind] : [JsonKind, MacroWindows], AllowMultiple = false });
                if (selected.Count == 0)
                    return;
                using var item = selected[0];
                await using var input = await item.OpenReadAsync();
                if (profile)
                {
                    var p = Store.ImportarArquivo<Profile>(input, item.Name);
                    store.Add(p, Store.Unique(p.Name, Data.Profiles.Select(x => x.Name)));
                    macroIndex = rowIndex = -1;
                }
                else
                {
                    var m = Store.ImportarArquivo<Sequence>(input, item.Name);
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
                var macro = profile ? null : new Sequence { Name = CurrentMacro!.Name, Steps = [..CurrentMacro.Steps] };
                using var output = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = T("Export ", "Exportar ") + what, DefaultExtension = "json", ShowOverwritePrompt = true, SuggestedFileName = (profile ? P.Name : CurrentMacro!.Name) + ".json", FileTypeChoices = profile ? [JsonKind] : [JsonKind, MacroWindows] });
                if (output == null)
                    return;
                if (macro != null && output.Name.EndsWith(".mac", StringComparison.OrdinalIgnoreCase))
                    bytes = ArquivosWindows.ExportarMacro(macro);
                await using var stream = await output.OpenWriteAsync();
                if (stream.CanSeek)
                    stream.SetLength(0);
                await stream.WriteAsync(bytes);
                await stream.FlushAsync();
            }

            if (import && profile && P.Keys.Any(b => b.Type == Mode.Preserved))
                Toast(T("Imported. Unknown assignments and macro indices are protected.",
                    "Perfil importado. Atribuições desconhecidas e índices de macro ficaram protegidos."));
            else Toast(import ? T("Imported.", "Importação concluída.") : T("Exported.", "Exportação concluída."));
        }
        catch (Exception e)
        {
            Toast(T("File error. ", "Erro no arquivo. ") + e.Message);
        }
    }
}

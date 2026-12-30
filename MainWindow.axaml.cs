using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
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
        if (fullscreenStatus) DrawOffline();
        AtualizarRevisaoBotoes();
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
            if (gravandoMouse || AplicandoEdicoes)
            {
                e.Cancel = true;
                if (!saidaPendente)
                {
                    saidaPendente = true;
                    // Evite um segundo Close dentro do próprio evento Closing.
                    Dispatcher.UIThread.Post(FecharAposEnvio);
                }
                return;
            }
            saidaPendente = false;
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

    // O resultado indica a persistência local. A confirmação do mouse é assíncrona.
    internal bool Save(Parte partes = Parte.Nenhuma, int botoes = 0, Action<Profile>? ajuste = null,
        bool selecionarPerfil = false)
    {
        if (writing)
            return false;
        writing = true;
        bool salvo = false;
        try
        {
            store.Save();
            salvo = true;
            Agendar(partes, botoes, ajuste, selecionarPerfil);
            AtualizarEstadoPerfil();
            StateSaved?.Invoke();
        }
        catch (Exception e)
        {
            PararAutomatico();
            Toast((salvo ? T("Saved locally. ", "Salvo no computador. ")
                : T("Failed to save on this computer. ", "Falha ao salvar no computador. ")) + e.Message);
        }
        finally
        {
            writing = false;
        }
        return salvo;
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
        // A confirmação anterior só diz respeito ao perfil que acabou de sair.
        Notice.IsVisible = false;
        Data.Current = index;
        SelectedKey = null;
        macroIndex = rowIndex = -1;
        Draw();
        Save(selecionarPerfil: true);
    }

    void Minimizar()
    {
        if (RequestedMinimize == null) WindowState = WindowState.Minimized;
        else RequestedMinimize();
    }

    void DrawTop()
    {
        ProfileUsb.Children.Clear();
        estadoPerfil = null;
        chaveAutomatica = null;
        statusAutomatico = null;
        var gear = IconButton(T("Settings", "Configurações"),
            "sysbtn/btn_Skin_normal", ShowVersions, "sysbtn/btn_Skin_hot", "sysbtn/btn_Skin_down");
        gear.ContextRequested += (_, e) => { e.Handled = true; ShowSettings(); };
        At(Top, gear, 897, 12, 20, 20);
        At(Top, IconButton(T("Minimize", "Minimizar"), "sysbtn/btn_mini_normal",
            Minimizar, "sysbtn/btn_mini_hot", "sysbtn/btn_mini_down"), 932, 12, 20, 20);
        At(Top, IconButton(T("Close", "Fechar"), "sysbtn/btn_close_normal", Close, "sysbtn/btn_close_hot", "sysbtn/btn_close_down"), 967, 12, 20, 20);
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
        At(Sidebar, ProfileIcon(T("Add", "Criar perfil"), "add", () => Prompt(T("Confirm the addition profile?", "Adicionar um perfil?"), () =>
        {
            StopInteractions();
            var padrao = new Profile { Fixed = P.Fixed, Interval = P.Interval };
            store.Add(padrao, Store.Unique("Profile" + (Data.Profiles.Count + 1), Data.Profiles.Select(p => p.Name)), selecionar: false);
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
            if (tab != i)
            {
                text.ClearValue(TextBlock.ForegroundProperty);
                text.Classes.Add("inactiveTab");
            }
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

        revisaoBotoes = Btn(TituloRevisao, RevisarBotoes);
        revisaoBotoes.Name = "ReviewBindings";
        At(Sidebar, revisaoBotoes, 1, 292, 185, 30);
        AtualizarRevisaoBotoes();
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
        At(Sidebar, ProfileIcon(T("Rename", "Renomear"), "editname", Renomear), 157, 356, 30, 30);
        At(Sidebar, new Border { Background = Brush.Parse("#1C1C1C"), BorderThickness = new Thickness(1), BorderBrush = Brushes.White }, 0, 526, 187, 36);
        void Tool(int n, string key, string hint, Action action)
        {
            At(Sidebar, ProfileIcon(hint, key, action), n * 39, 526, 30, 30);
        }

        Tool(0, "import", T("Import", "Importar perfil"), () => _ = ImportarArquivo(perfil: true));
        Tool(1, "copy", T("Copy", "Duplicar perfil"), () => Prompt(T("Confirm replication profile?", "Duplicar o perfil?"), () =>
        {
            StopInteractions();
            string sufixo = T(" copy", " cópia");
            string nome = P.Name[..Math.Min(P.Name.Length, 24 - sufixo.Length)] + sufixo;
            store.Add(Store.Copy(P), Store.Unique(nome, Data.Profiles.Select(p => p.Name)), selecionar: false);
        }));
        Tool(2, "reset", T("Reset", "Restaurar perfil"), () => Prompt(T("Reset to default settings?", "Restaurar os ajustes padrão deste perfil?"), () =>
        {
            StopInteractions();
            var limpo = new Profile { Name = P.Name, Fixed = P.Fixed, Interval = P.Interval, Macros = P.Macros };
            Data.IncluirBiblioteca(limpo);
            Data.Profiles[Data.Current] = limpo;
            macroIndex = rowIndex = -1;
            SelectedKey = null;
        }, aplicarPerfil: true));
        Tool(3, "sub", T("Delete Selected", "Excluir perfil"), () => Prompt(T("Confirm deletion profile?", "Excluir o perfil selecionado?"), () =>
        {
            StopInteractions();
            store.Delete();
            macroIndex = rowIndex = -1;
            SelectedKey = null;
        }, aplicarPerfil: true));
        Tool(4, "export", T("Export", "Exportar perfil"), () => EscolherExportacao(perfil: true));
    }
}

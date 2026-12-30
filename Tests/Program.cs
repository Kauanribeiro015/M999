using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Media.Imaging;
using M999;

var global = Directory.CreateTempSubdirectory("m999-test-").FullName;
Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", global);
int count = 0;
void Check(bool ok, string name)
{
    if (!ok)
        throw new Exception("FAIL " + name);
    Console.WriteLine("OK " + ++count + " " + name);
}

// Executa o protocolo em memória mesmo sem servidor gráfico ou receptor.
if (args.Contains("--so-perfil"))
{
    TestesPerfil.Executar(global, Check);
    Console.WriteLine($"Concluído • {count} verificações do perfil");
    return;
}
string dir = args.Length > 0 ? args[0] : Path.Combine(global, "pics");
Directory.CreateDirectory(dir);

void Refuse(Action run, string name)
{
    bool rejected = false;
    try
    {
        run();
    }
    catch (InvalidDataException)
    {
        rejected = true;
    }

    Check(rejected, name);
}

AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
var store = new Store();
store.Data.Real = false;
Check(!store.Data.Portuguese, "instalação nova segue o idioma do driver original");
var win = new MainWindow(store);
win.Show();
void Flush()
{
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
}

void Move(int x, int y)
{
    win.MouseMove(new Point(x, y));
    Flush();
}

void Click(int x, int y)
{
    Move(x, y);
    var pt = new Point(x, y);
    win.MouseDown(pt, MouseButton.Left);
    win.MouseUp(pt, MouseButton.Left);
    Flush();
}

void Foto(string destino)
{
    Flush();
    using var fb = win.CaptureRenderedFrame();
    fb!.Save(Path.Combine(dir, destino + ".png"));
    Console.WriteLine("Render " + destino);
}

void Tab(int i)
{
    Click(115, 177 + i * 35);
    Move(850, 450);
}

void KeyTap(Key k)
{
    win.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);
    win.KeyRelease(k, RawInputModifiers.None, PhysicalKey.None, null);
    Flush();
}

bool Modal() => win.FindControl<Grid>("Modal")!.IsVisible;
TextBox Field(int n = 0) => win.FindControl<Grid>("Modal")!.GetVisualDescendants().OfType<TextBox>().ElementAt(n);
void SelectRow(int n)
{
    var host = win.FindControl<Canvas>("Choices")!;
    Check(host.IsVisible, "menu de seleção aberto");
    var lista = host.Children.OfType<ListBox>().Single();
    lista.ScrollIntoView(n);
    Flush();
    var item = (ListBoxItem)lista.ContainerFromIndex(n)!;
    var origin = item.TranslatePoint(new Point(48, 12), win)!.Value;
    Click((int)origin.X, (int)origin.Y);
    Check(!host.IsVisible, "seleção confirmada");
}

void BatteryTests()
{
    // Verifica o desenho renderizado. Conferir só o texto não detectaria uma barra coberta.
    foreach (int percent in new[] { 0, 15, 16, 50, 100 })
    {
        var sample = new Store(Path.Combine(global, "battery"));
        sample.Data.Portuguese = true;
        sample.Data.Real = false;
        sample.Data.Selected.Name = "CS2";
        sample.Data.Battery = percent;
        var display = new MainWindow(sample);
        display.Show();
        Flush();
        using var frame = display.CaptureRenderedFrame();
        using var encoded = new MemoryStream();
        frame!.Save(encoded);
        using var pixels = SkiaSharp.SKBitmap.Decode(encoded.ToArray());
        int red = 0, white = 0;
        for (int x = 574; x <= 624; x++)
        {
            var pixel = pixels.GetPixel(x, 87);
            if (pixel.Red > 190 && pixel.Green < 100 && pixel.Blue < 100) red++;
            if (pixel.Red > 220 && pixel.Green > 220 && pixel.Blue > 220) white++;
        }
        Check(Math.Abs(red+white-51*percent/100.0)<=1 && (percent<=15 ? white==0 : red==0),
            $"bateria simulada {percent}% • {red} px vermelhos e {white} brancos");
        if (percent==15) frame.Save(Path.Combine(dir, "10-Bateria.png"));
        display.Close();
    }
}

void StateTests()
{
    var folder = Path.Combine(global, "data");
    var repo = new Store(folder);
    var p = repo.Data.Selected;
    Refuse(() => repo.Delete(), "proteção do último perfil");
    Refuse(() => repo.Add(new Profile(), "profile1"), "nome duplicado");
    for (int i = 0; i < 4; i++)
        p.Enable(i);
    Refuse(() => p.Enable(4), "proteção do último nível de DPI");
    Check(p.Active == 4, "seleção alternativa de DPI");
    var m = new Sequence
    {
        Name = "Demo",
        Steps = [new Step("K", Stroke.Down, 0), new Step("K", Stroke.Up, 30)]
    };
    p.Macros.Add(m);
    p.Keys[4] = new Binding(Mode.Macro, m.Name);
    p.Rate = 500;
    p.RenameMacro(m, "Tecla K");
    Check(p.Keys[4].Value == "Tecla K", "vínculo após renomear macro");
    var bytes = Store.Export(p);
    var copy = Store.Import<Profile>(new MemoryStream(bytes));
    repo.Add(copy, Store.Unique(p.Name, [p.Name]));
    repo.Save();
    var again = new Store(folder);
    Check(again.Data.Current == 1 && again.Data.Selected.Macros[0].Steps.Count == 2 && again.Data.Selected.Rate == 500, "persistência de perfil e macro");
    Check(again.Data.Selected.Name == "Profile1 (2)", "colisão de nomes na importação");
    copy.RemoveMacro(copy.Macros[0]);
    Check(copy.Keys[4] == new Binding(Mode.Mouse, "Backward") && p.Macros.Count == 1, "remoção e cópias independentes");
    var exported = Store.Export(m);
    var imported = Store.Import<Sequence>(new MemoryStream(exported));
    Check(imported.Steps.SequenceEqual(m.Steps), "exportação e reimportação de macro");
    Refuse(() => Store.Import<Sequence>(new MemoryStream(bytes)), "tipo de arquivo incorreto");
    Refuse(() => Store.Import<Profile>(new MemoryStream([7, 1])), "JSON inválido");
    Refuse(() => Store.Import<Profile>(new MemoryStream(new byte[2100000])), "limite de leitura");
    Refuse(() => Store.Validate(new Profile { Rate = 999 }), "taxa inválida");
    Refuse(() => Store.Validate(new Profile { Active = 8 }), "índice inválido");
    Refuse(() => Store.Validate(new Sequence { Steps = [new Step("V", Stroke.Click, -1)] }), "tempo negativo");
    File.WriteAllText(repo.FilePath, "{");
    var recovered = new Store(folder);
    Check(recovered.Warning != null && Directory.GetFiles(folder, "*.bak").Length == 1, "preservação de configuração corrompida");
    string executavel = OperatingSystem.IsWindows() ? @"C:\com espaço\M999" : "/opt/com espaço/M999";
    Desktop.Autostart(true, Desktop.AutoPath, executavel);
    string esperado = OperatingSystem.IsWindows() ? @"C:\\\\com espaço\\\\M999" : executavel;
    Check(File.ReadAllText(Desktop.AutoPath).Contains($"Exec=\"{esperado}\" --autostart"), "inicialização no perfil temporário");
    Check(File.ReadAllText(Desktop.AutoPath).Contains(M999.Program.Edicao),
        "KDE • o nome da entrada de login acompanha a versão da janela");
    Desktop.Autostart(false, Desktop.AutoPath, "/tmp/exemplo");
    Check(!File.Exists(Desktop.AutoPath), "remoção da inicialização");
    using var lock1 = new Instance(folder);
    try
    {
        using var lock2 = new Instance(folder);
    }
    catch (IOException)
    {
    }

    Check(lock1.Request(), "segunda abertura solicita restauração da janela");
}

try
{
    if (args.Contains("--so-bandeja"))
    {
        TestesConexao.TestarBateriaBandeja(global, Check);
        Console.WriteLine($"Concluído • {count} verificações da bateria na bandeja");
        return;
    }
    if (args.Contains("--so-troca"))
    {
        TestesConexao.TestarTrocaMacros(global, dir, Check);
        Console.WriteLine($"Concluído • {count} verificações de perfis com macros");
        return;
    }
    Check(store.FilePath == Path.Combine(global, "M999-Preview3", "settings.json") &&
          Desktop.AutoPath == Path.Combine(global, "autostart", "m999-preview3.desktop"),
          "3.0 mantém a configuração e o atalho das prévias");
    TestesInstancia.Executar(global, Check);
    TestesConexao.CapturarComparacao(global, dir, Check);
    TestesConexao.TestarArquivos(global, dir, Check);
    TestesConexao.TestarMenuMacro(global, dir, Check);
    TestesConexao.TestarAtalhos302(global, Check);
    if (!args.Contains("--so-interface"))
    {
        TestesBateria.Executar(Check);
        TestesPerfil.Executar(global, Check);
        TestesConexao.TestarFechamento(global, Check);
        TestesConexao.TestarPerfilCabo(global, dir, Check);
        TestesConexao.TestarDpiAposTroca(global, (ok, nome) => Check(ok, "Cabo • " + nome), cabo: true);
        TestesConexao.TestarDpiAposTroca(global, Check);
        TestesConexao.TestarDesempenho24(global, Check);
        TestesConexao.TestarInicioAutomatico(global, dir, Check);
        TestesConexao.TestarBateriaBandeja(global, Check);
        TestesConexao.TestarAutorizacao(global, dir, Check);
        TestesConexao.TestarAutomatico(global, dir, Check);
        TestesConexao.TestarTrocaMacros(global, dir, Check);
        TestesConexao.TestarPerfil(global, dir, Check);
        TestesConexao.TestarTelaPrincipal(global, dir, Check);
        TestesConexao.TestarF7(global, dir, Check);
        TestesConexao.TestarF7(global, dir, (ok, nome) => Check(ok, "Cabo • " + nome), cabo: true);
        UsbTests.Run(global, dir, Check);
        if (args.Contains("--so-usb")) { win.Close(); return; }
    }
    StateTests();
    Flush();
    Move(890, 340);
    Foto("01-Botoes");
    Check(win.FindControl<Canvas>("ProfileUsb")!.Children.Count == 0, "simulador não oferece gravação no aparelho");
    var bts = win.FindControl<Grid>("Host")!;
    var parts = new[]
    {
        ("Esquerdo", 600, 280),
        ("Direito", 483, 240),
        ("Roda", 528, 256),
        ("Avancar", 656, 266),
        ("Voltar", 690, 227)
    };
    foreach (var(id, x, y)in parts)
    {
        Move(x, y);
        Check(bts.GetVisualDescendants().OfType<Image>().Any(img => img.Name == id && img.IsVisible), "área " + id);
    }
    // Coordenadas relativas à imagem de 447 × 260. Incluem as interseções
    // e os extremos que as curvas aproximadas não cobriam.
    var limites = new (int X, int Y, string? Alvo)[] {
        (138, 88, "Direito"), (196, 88, "Esquerdo"), (138, 154, "Roda"), (194, 154, "Esquerdo"),
        (271, 111, "Esquerdo"), (304, 111, "Voltar"), (304, 158, "Avancar"), (273, 158, "Avancar"),
        (303, 73, "Voltar"), (334, 73, "Voltar"), (303, 123, "Voltar"), (335, 122, "Voltar"),
        (277, 114, "Esquerdo"), (53, 36, null), (219, 48, "Direito"), (160, 156, "Esquerdo"),
        (171, 138, "Esquerdo"), (222, 79, "Esquerdo")
    };
    foreach (var (x, y, alvo) in limites)
    {
        Move(369 + x, 135 + y);
        var aceso = bts.GetVisualDescendants().OfType<Image>()
            .SingleOrDefault(img => img.IsVisible && parts.Any(p => p.Item1 == img.Name));
        Check(aceso?.Name == alvo, $"região do original em ({x}, {y}) • {alvo ?? "fora"}");
    }
    Click(646, 249);
    Move(830, 391);
    Check(win.SelectedKey == 0, "clicar na borda usa a mesma máscara do destaque");
    KeyTap(Key.Escape);

    var perfil = store.Data.Selected;
    var anterior = perfil.Keys[3];
    perfil.Keys[3] = new Binding(Mode.Dpi, Profile.DpiKeys[0]);
    store.Save();
    var original = File.ReadAllText(store.FilePath);
    Click(656, 266);
    KeyTap(Key.F8);
    Click(848, 466);
    Check(bts.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("1600 DPI") == true),
          "Testar exibe a simulação do próximo nível");
    Check(perfil.Active == 1 && File.ReadAllText(store.FilePath) == original && new Store().Data.Selected.Active == 1,
          "Testar não altera os 800 DPI em memória nem no arquivo");
    KeyTap(Key.F8);
    perfil.Keys[3] = anterior;
    store.Save();
    Move(600, 280);
    Foto("01-Hover");
    Click(600, 280);
    Move(890, 340);
    Foto("02-Selecao");
    Check(bts.GetVisualDescendants().OfType<Image>().Any(img => img.Name == "Esquerdo" && img.IsVisible),
        "seleção do botão permanece destacada ao sair da foto");
    bool TextoNaAba(string s) => bts.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == s);
    Check(TextoNaAba("Default Function"), "botão de fábrica exibe a função padrão");
    Click(502, 469);
    Foto("02-Funcoes");
    var opcoes = win.FindControl<Canvas>("Choices")!;
    Check(opcoes.Children.OfType<ListBox>().Single().ItemCount == 9, "nove categorias no menu original");
    SelectRow(8);
    Click(500, 532);
    SelectRow(4);
    Check(perfil.Keys[0].Value == "LB", "atalho escolhido só altera o rascunho");
    KeyTap(Key.F8);
    KeyTap(Key.F8);
    Check(TextoNaAba("Copy") && perfil.Keys[0].Value == "LB", "F8 conserva o rascunho do botão sem salvá-lo");
    Click(952, 467);
    Check(perfil.Keys[0] == new Binding(Mode.Office, "Control + C") && TextoNaAba("Copy"),
        "Copiar usa o atalho de teclado compatível com o perfil");
    Foto("02-Atalho");
    Click(502, 469);
    SelectRow(0);
    Check(perfil.Keys[0].Type == Mode.Office, "restaurar a função também requer o disquete");
    Click(952, 467);
    Check(perfil.Keys[0] == new Binding(Mode.Mouse, "LB"), "retorno à função original do botão");
    void Categoria(int n)
    {
        Click(511, 467);
        SelectRow(n);
        Move(845, 381);
    }
    void Submenu(int total)
    {
        Click(519, 535);
        Check(opcoes.Children.OfType<ListBox>().Single().ItemCount == total, "submenu com " + total + " opções");
    }
    Click(656, 266);
    Categoria(1);
    Submenu(5);
    Foto("02-Mouse");
    SelectRow(1);
    Check(TextoNaAba("MB"), "botão central é a segunda opção");
    Categoria(2);
    Submenu(3);
    SelectRow(2);
    Check(TextoNaAba("DPI Cycle"), "alternar DPI na terceira posição");
    Categoria(3);
    var numeros = bts.GetVisualDescendants().OfType<TextBox>().ToArray();
    Check(numeros.Length == 2 && numeros[0].Text == "50" && numeros[1].Text == "2", "disparo começa com 50 ms e 2 cliques");
    Foto("02-Disparo");
    numeros[0].Text = "0";
    Click(944, 467);
    Check(perfil.Keys[3] == anterior && TextoNaAba("Enter 1 to 255."), "intervalo inválido impede salvar");
    numeros[0].Text = "42";
    numeros[1].Text = "3";
    Click(944, 467);
    Check(new Store().Data.Selected.Keys[3] == Binding.Fire(42, 3) && !TextoNaAba("Local profile only"),
        "intervalo e quantidade personalizados reabrem no perfil local");
    numeros = bts.GetVisualDescendants().OfType<TextBox>().ToArray();
    numeros[0].Text = "9";
    Check(TextoNaAba("Will save as 10 ms"), "o editor avisa antes de ajustar o intervalo mínimo");
    Click(944, 467);
    Check(new Store().Data.Selected.Keys[3] == Binding.Fire(10, 3),
        "o disquete ajusta o disparo para 10 ms e preserva a quantidade");
    Categoria(5);
    Submenu(18);
    Foto("02-Midia");
    SelectRow(17);
    Click(944, 467);
    Check(perfil.Keys[3] == new Binding(Mode.Media, "Email"), "último comando multimídia");
    Categoria(6);
    Submenu(3);
    SelectRow(1);
    Click(944, 467);
    Check(perfil.Keys[3] == new Binding(Mode.SystemKey, "Sleep") && TextoNaAba("System power control"),
        "controle de energia tem aviso e não é executado pelo editor");
    Categoria(7);
    Check(TextoNaAba("Regular") && TextoNaAba("Assigned Macros"), "macro vazia ainda mostra a forma de liberação");
    Click(944, 467);
    Check(perfil.Keys[3].Value == "Sleep", "não atribui macro inexistente");
    Categoria(8);
    Submenu(11);
    SelectRow(10);
    Check(TextoNaAba("Zoom In"), "último atalho de escritório");
    Categoria(4);
    Click(239, 555);
    KeyTap(Key.K);
    Move(841, 386);
    Foto("02-Teclado");
    Click(944, 467);
    Check(perfil.Keys[3] == new Binding(Mode.Keyboard, "Control + K"), "CTRL clicável combinado com tecla digitada");
    Categoria(0);
    Click(944, 467);
    Check(perfil.Keys[3] == anterior, "restaura botão após percorrer os menus");
    Tab(1);
    Foto("03-Macros");
    Check(!bts.GetVisualDescendants().OfType<Button>().Single(b =>
        Avalonia.Automation.AutomationProperties.GetName(b) == "Record in this window").IsEnabled,
        "gravação aguarda uma macro selecionada");
    TextBox TempoFixo() => bts.GetVisualDescendants().OfType<TextBox>().Single(t =>
        Avalonia.Automation.AutomationProperties.GetName(t) == "Fixed delay (ms)");
    Check(TempoFixo() is { Text: "", IsEnabled: false } && perfil.Interval == 50,
        "o editor vazio mantém a espera no perfil sem mostrar um intervalo de macro");
    var cabecalhos = bts.GetVisualDescendants().OfType<TextBlock>()
        .Where(t => t.Text is "Keystroke" or "Action" or "Delay(ms)")
        .Select(t => t.TranslatePoint(new Point(t.Bounds.Width / 2, 0), win)!.Value.X).ToArray();
    Check(cabecalhos.Length == 3 && cabecalhos.Zip(new[] { 512, 692, 872 }).All(p => Math.Abs(p.First - p.Second) <= 2),
        "a tabela usa as três colunas observadas no original");
    Tab(2);
    Foto("04-DPI");
    Tab(3);
    Foto("05-Desempenho");
    Click(907, 22);
    Move(869, 420);
    Foto("06-Configuracoes");
    var textos = win.FindControl<Grid>("Modal")!.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
    Check(textos.Contains("Software/Hardware") && textos.Contains("Version Information") &&
          textos.Contains("—") && !textos.Contains("Latest Version") && !textos.Contains("Not checked") &&
          !textos.Any(t => t?.Contains("Linux") == true || t?.Contains("F8") == true),
          "versões sem controles técnicos ou informações de atualização inventadas");
    var modal = win.FindControl<Grid>("Modal")!;
    Check(modal.Children.Single().Bounds == new Rect(340, 60, 630, 500) &&
          !textos.Contains("Language") && !textos.Contains("OK") && textos.Contains("MS") && !textos.Contains("Software"), "engrenagem na posição do M999, apenas a linha MS");
    void Idioma(int indice)
    {
        KeyTap(Key.F8);
        Click(638, 527);
        Click(747, 144);
        SelectRow(indice);
        Click(723, 534);
        KeyTap(Key.F8);
        Click(907, 22);
    }
    Idioma(1);
    Check(store.Data.Portuguese && Modal() && !win.LinuxTools, "F8 preserva a escolha do idioma");
    Foto("06-Configuracoes-PT");
    Idioma(0);
    Check(!store.Data.Portuguese && Modal() && !win.LinuxTools, "voltar ao inglês pela engrenagem com F8");
    Click(945, 86);
    Check(!Modal(), "fechar configurações");
    win.ShowAbout();
    Flush();
    Check(Modal() && win.FindControl<Grid>("Modal")!.GetVisualDescendants().OfType<TextBlock>()
        .Any(t => t.Text?.Contains(M999.Program.Edicao) == true), "Sobre mostra a versão do aplicativo Linux");
    Foto("06-Sobre");
    Click(708, 198);
    Check(!Modal() && !win.LinuxTools, "fechar Sobre mantém as ferramentas ocultas");
    Click(189, 109);
    Check(Modal() && modal.Children.Single().Bounds == new Rect(250, 170, 500, 300) &&
        !modal.GetVisualDescendants().OfType<TextBox>().Any(), "adicionar perfil pede só confirmação como em msg.xml");
    Foto("06-Adicionar-perfil");
    Click(663, 439);
    Check(!Modal() && store.Data.Profiles.Count == 1, "Cancelar descarta a criação");
    Click(189, 109);
    Click(545, 438);
    Check(!Modal() && store.Data.Profiles.Last().Name == "Profile2" && store.Data.Current == 0,
        "OK adiciona o perfil e mantém a seleção até a troca explícita");
    Click(155, 107);
    SelectRow(1);
    Click(190, 433);
    win.FindControl<Canvas>("Sidebar")!.Children.OfType<TextBox>().Single().Text = "CS2";
    KeyTap(Key.Enter);
    Check(store.Data.Selected.Name == "CS2", "nome editável após adicionar o perfil");
    Click(72, 606);
    Check(Modal(), "duplicar");
    Click(725, 190);
    Check(!Modal() && store.Data.Profiles.Count == 2, "o X não duplica o perfil");
    Click(72, 606);
    KeyTap(Key.Enter);
    Check(store.Data.Profiles.Count == 3 && store.Data.Selected.Name == "CS2" &&
        store.Data.Profiles[2].Name == "CS2 copy", "cópia mantém o perfil ativo e usa o sufixo do original");
    Click(155, 107);
    SelectRow(2);
    Click(151, 606);
    KeyTap(Key.Escape);
    Check(!Modal() && store.Data.Profiles.Count == 3, "Esc cancela a exclusão");
    Click(151, 606);
    KeyTap(Key.Enter);
    Check(store.Data.Profiles.Count == 2, "exclusão");
    Click(155, 107);
    var listaPerfis = opcoes.Children.OfType<ListBox>().Single();
    var primeiro = listaPerfis.ContainerFromIndex(0)!.TranslatePoint(new Point(44, 11), win)!.Value;
    win.MouseMove(primeiro);
    win.MouseDown(primeiro, MouseButton.Right);
    win.MouseUp(primeiro, MouseButton.Right);
    Flush();
    Check(opcoes.IsVisible && store.Data.Current == 1, "clique direito não aplica outro perfil");
    SelectRow(0);
    Check(store.Data.Current == 0, "troca de perfil");
    Click(155, 107);
    SelectRow(1);
    Click(190, 433);
    var nomePerfil = win.FindControl<Canvas>("Sidebar")!.Children.OfType<TextBox>().Single();
    Check(nomePerfil.IsFocused && !Modal(), "lápis edita o nome no próprio perfil");
    nomePerfil.Text = "Descartar";
    KeyTap(Key.Escape);
    Check(nomePerfil.Text == "CS2" && store.Data.Selected.Name == "CS2", "Esc reverte o nome sem salvar");
    nomePerfil.Text = "CS2 - treino";
    KeyTap(Key.Enter);
    Check(store.Data.Selected.Name == "CS2 - treino", "renomear");
    Click(634, 196);
    SelectRow(2);
    Check(store.Data.Selected.Debounce == 12, "debounce");
    Click(407, 198);
    SelectRow(0);
    Check(store.Data.Selected.Sleep[0] == 1, "suspensão");
    Click(634, 271);
    SelectRow(0);
    Check(store.Data.Selected.Led == "Steady" && TextoNaAba("Normal"), "Normal mantém o código de luz fixa");
    Click(634, 271);
    SelectRow(1);
    Check(store.Data.Selected.Led == "Breath", "segunda entrada do menu é Respiração");
    Tab(2);
    Click(401, 580);
    Check(store.Data.Selected.Rate == 500, "taxa USB");
    Click(360, 274);
    Check(store.Data.Selected.Active == 2, "nível DPI");
    Click(261, 274);
    Check(!store.Data.Selected.Enabled[2] && store.Data.Selected.Active != 2, "desativar nível");
    Move(400, 184);
    win.MouseDown(new Point(400, 184), MouseButton.Left);
    win.MouseMove(new Point(580, 184), RawInputModifiers.LeftMouseButton);
    win.MouseUp(new Point(580, 184), MouseButton.Left);
    Flush();
    Check(store.Data.Selected.Dpi[0] > 15000, "arrastar DPI");
    var field = bts.GetVisualDescendants().OfType<TextBox>().First();
    field.Focus();
    field.Text = "45000";
    KeyTap(Key.Enter);
    Check(store.Data.Selected.Dpi[0] == 45000, "limite de 45000 DPI");
    field.Focus();
    field.Text = "42001";
    KeyTap(Key.Enter);
    Check(store.Data.Selected.Dpi[0] == 42002 && field.Text == "42002", "editor usa o DPI efetivo do sensor");
    field.Focus();
    field.Text = "1,5";
    Flush();
    Check(field.Text == "42002" && store.Data.Selected.Dpi[0] == 42002, "DPI rejeita entrada não numérica inteira");
    field.Text = "1350";
    KeyTap(Key.Enter);
    Check(store.Data.Selected.Dpi[0] == 1350, "digitar DPI");
    Click(427, 484);
    Check(Modal(), "painel de ponteiro");
    KeyTap(Key.Escape);
    Tab(1);
    Click(319, 594);
    Check(Modal() && store.Data.Selected.Macros.Count == 0, "o sinal + aguarda confirmação da macro");
    Foto("03-Adicionar-macro");
    Click(662, 435);
    var nomeMacro = bts.GetVisualDescendants().OfType<TextBox>()
        .Single(b => Avalonia.Automation.AutomationProperties.GetName(b) == "New macro name");
    Check(!Modal() && nomeMacro.MaxLength == 10 && store.Data.Selected.Macros.Count == 0,
        "Cancelar preserva o editor vazio");
    nomeMacro.Text = "Exemplo";
    Click(319, 594);
    KeyTap(Key.Escape);
    Check(nomeMacro.Text == "Exemplo" && !Modal() && store.Data.Selected.Macros.Count == 0,
        "Esc preserva o nome digitado sem criar a macro");
    Click(319, 594);
    Click(543, 438);
    var macro = store.Data.Selected.Macros.Single();
    Check(macro.Name == "Exemplo", "confirmar a macro usa o nome digitado");
    Check(TempoFixo() is { Text: "", IsEnabled: false } && macro.DelayAfter && macro.Shared,
        "macro nova mede intervalos e compartilha a sequência entre perfis");
    Click(494, 594);
    Check(TempoFixo() is { Text: "50", IsEnabled: true }, "ativar tempo fixo recupera 50 ms");
    Click(275, 384);
    Check(macro.Steps.Count == 1 && macro.Steps[0].Event == Stroke.MoveLeft, "inserir movimento");
    Click(447, 595);
    Check(Modal(), "gravação local");
    KeyTap(Key.A);
    KeyTap(Key.B);
    Check(macro.Steps.Count == 1 && win.GetVisualDescendants().OfType<ListBox>()
        .Single(l => l.Classes.Contains("macroSteps")).ItemCount == 5, "REC mostra os passos sem gravar antes de STOP");
    Foto("03-Macro-REC");
    Click(446, 595);
    Check(macro.Steps.Count == 5 && macro.Steps[1].Key == "A" && macro.Steps[4].Event == Stroke.Up, "gravação A/B");
    Check(macro.Steps.All(s => s.Delay == 50), "o clique em STOP não entra na macro de tempo fixo");
    Click(494, 594);
    Click(446, 595);
    KeyTap(Key.K);
    Click(704, 381);
    KeyTap(Key.M);
    Click(446, 595);
    Check(macro.Steps.Count == 11 &&
        macro.Steps.Skip(5).Select(s => s.Key).SequenceEqual(["K","K","LB","LB","M","M"]) &&
        macro.Steps[7].Event == Stroke.Down && macro.Steps[8].Event == Stroke.Up && macro.Steps[^1].Delay == 10,
        "REC mede K, clique e M na janela e conclui a última espera com 10 ms");
    Check(bts.GetVisualDescendants().OfType<ListBox>().Single(l => l.Classes.Contains("macroSteps"))
        .GetVisualDescendants().OfType<Image>().Count() >= 10, "a tabela usa os ícones de teclado, mouse e ação");
    var ordem = macro.Steps.ToArray();
    Click(820, 596);
    Click(855, 596);
    Check(ordem.SequenceEqual(macro.Steps) && bts.GetVisualDescendants().OfType<Button>()
        .Count(b => Avalonia.Automation.AutomationProperties.GetName(b) is "Down" or "Bottom" && b.IsEnabled) == 2,
        "as setas continuam ativas na última linha sem mover a ação");
    Foto("03-Teclado-Mouse");
    Click(446, 595);
    Click(620, 329);
    KeyTap(Key.Escape);
    Check(!Modal() && macro.Steps.Count == 11, "Esc descarta o clique provisório");
    macro.Steps.RemoveRange(5,6);
    Tab(2);
    Tab(1);
    Click(494, 594);
    KeyTap(Key.F8);
    Click(758, 147);
    Check(Modal(), "adicionar tecla");
    Field().Text = "V";
    KeyTap(Key.Enter);
    Check(macro.Steps.Count == 6 && macro.Steps[5].Key == "V", "passo manual");
    Click(750, 595);
    Check(macro.Steps[0].Key == "V", "reordenar");
    Click(560, 204);
    KeyTap(Key.Enter);
    Check(Modal(), "editar linha");
    Field(1).Text = "75";
    KeyTap(Key.Enter);
    Check(macro.Steps[0].Delay == 75, "alterar tempo");
    Move(700, 360);
    Foto("07-Editor");
    Click(795, 147);
    Flush();
    Thread.Sleep(420);
    Flush();
    Check(macro.Steps.Count == 6, "simular sequência");
    KeyTap(Key.F8);
    Tab(0);
    Click(656, 266);
    Click(502, 469);
    SelectRow(7);
    Click(954, 467);
    Check(store.Data.Selected.Keys[3] == new Binding(Mode.Macro, "Exemplo"), "macro no botão lateral");
    Click(866, 559);
    Check(opcoes.Children.OfType<ListBox>().Single().ItemCount == 5, "cinco modos de macro");
    Foto("02-Modos");
    SelectRow(4);
    var vezes = bts.GetVisualDescendants().OfType<TextBox>().Single();
    Check(vezes.IsEffectivelyVisible && vezes.Text == "1", "último modo revela as repetições");
    vezes.Text = "256";
    Click(944, 467);
    Check(store.Data.Selected.Keys[3].Release == ReleaseMode.Regular, "não salva 256 repetições");
    vezes.Text = "3";
    Click(944, 467);
    Move(810, 350);
    Foto("02-Repeticoes");
    Check(new Store().Data.Selected.Keys[3] is { Release: ReleaseMode.Counted, Count: 3 }, "reabre a quantidade salva");
    Click(690, 227);
    Click(502, 469);
    SelectRow(4);
    Click(605, 569);
    KeyTap(Key.K);
    Click(952, 467);
    Check(store.Data.Selected.Keys[4] == new Binding(Mode.Keyboard, "K"), "atalho no botão");
    KeyTap(Key.F8);
    Click(909, 21);
    Click(638, 527);
    Click(747, 144);
    SelectRow(1);
    Click(751, 242);
    SelectRow(3);
    Click(221, 392);
    Click(723, 534);
    Check(store.Data.Portuguese && File.Exists(Desktop.AutoPath) && store.Data.Connection == Link.Disconnected, "idioma, login, desconexão");
    Foto("08-Desconectado");
    Click(907, 22);
    Click(638, 527);
    Click(751, 242);
    SelectRow(2);
    Field().Text = "86";
    Click(220, 393);
    Click(725, 533);
    Check(store.Data.Connection == Link.Bluetooth && !File.Exists(Desktop.AutoPath), "reconectar via Bluetooth");
    Click(907, 22);
    Click(638, 527);
    Click(751, 242);
    SelectRow(1);
    Click(570, 283);
    Click(725, 533);
    Check(store.Data.Connection == Link.Usb && store.Data.Charging, "USB e carregamento");
    Click(907, 22);
    Click(638, 527);
    Foto("09-Preferencias");
    Click(792, 89);
    var next = new Store();
    Check(next.Data.Selected.Keys[3].Value == "Exemplo" && next.Data.Selected.Macros.Single().Steps[0].Delay == 75 && next.Data.Selected.Dpi[0] == 1350 && next.Data.Selected.Rate == 500 && next.Data.Portuguese, "reabrir estado completo");
    Click(112, 608);
    KeyTap(Key.Enter);
    var restaurado = new Store().Data;
    Check(restaurado.Selected.Dpi[0] == 400 && restaurado.Selected.Keys.SequenceEqual(new Profile().Keys),
        "restaurar perfil recupera o DPI e os botões de fábrica");
    Check(restaurado.Selected.Macros.Single() is { Name: "Exemplo", Shared: true } preservada &&
        preservada.Steps[0].Delay == 75 && restaurado.Profiles.All(p => p.Macros.Contains(preservada)),
        "restaurar perfil mantém a biblioteca de macros depois de reabrir");
    Click(975, 22);
    Check(!win.IsVisible, "fechar");
    BatteryTests();
    Console.WriteLine($"Concluído • {count} verificações");
}
catch
{
    Foto("Erro");
    throw;
}
finally
{
    Directory.Delete(global, true);
}

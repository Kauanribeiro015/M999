using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace M999;
public partial class MainWindow
{
    // A ordem das listas segue a janela de configuração do M999, não os bytes USB.
    enum Funcao { Padrao, Mouse, Dpi, Disparo, Teclado, Midia, Sistema, Macro, Escritorio, Desativar, Preservada }
    static readonly string[] Atalhos = Profile.OfficeKeys;
    string[] NomesMidia => Data.Portuguese
        ? ["Abrir reprodutor", "Tocar / Pausar", "Parar", "Anterior", "Próxima", "Volume -", "Volume +",
            "Silenciar", "Página inicial", "Atualizar", "Parar carregamento", "Voltar", "Avançar",
            "Favoritos", "Pesquisar", "Meu computador", "Calculadora", "E-mail"]
        : ["Open Player", "Play/Pause", "Stop", "Pre Track", "Next Track", .. Profile.MediaMenu[5..]];
    string[] NomesSistema => Data.Portuguese ? ["Desligar", "Suspender", "Despertar"] : Profile.SystemKeys;
    string[] NomesEscritorio => Data.Portuguese
        ? ["Abrir", "Novo", "Desfazer", "Salvar", "Copiar", "Recortar", "Colar", "Localizar",
            "Selecionar tudo", "Reduzir zoom", "Ampliar zoom"]
        : ["Open", "New", "Undo", "Save", "Copy", "Cut", "Paste", "Find", "Select All", "Zoom Out", "Zoom In"];
    string[] NomesModos => Data.Portuguese
        ? ["Normal", "Parar ao soltar", "Ao pressionar", "Soltar imediatamente", "Parar após o número de repetições"]
        : ["Regular", "Release Stop", "Press Down", "Release Immediately", "Stop after the specified number of times"];

    string NomeBotao(int i) => Data.Portuguese ? i switch
    {
        0 => "Esquerdo", 1 => "Direito", 2 => "Meio", 3 => "Avançar", 4 => "Voltar",
        5 => "Clique duplo", 6 => "Rolar para cima", _ => "Rolar para baixo"
    } : Profile.MouseKeys[i];

    internal Control DicaBotao(int i)
    {
        var comando = P.Keys[i];
        string destino = NomeAtribuicao(comando);
        Border Linha(string texto, IBrush cor) => new()
        {
            Background = cor, Height = 40, MinWidth = 100, Padding = new Thickness(12, 0),
            Child = Label(texto, 13, true)
        };
        return new StackPanel { Children = { Linha(NomeBotao(i), Brush.Parse("#444444")), Linha(destino, Brushes.Black) } };
    }

    internal void DrawKey(Canvas pane, int key) => EditarFuncao(pane, key, null);

    void EditarFuncao(Canvas pane, int key, Funcao? escolha)
    {
        StopPreview();
        pane.Children.Clear();
        var p = P;
        var padrao = new Binding(Mode.Mouse, Profile.MouseKeys[key]);
        var salvo = p.Keys[key];
        var categoria = salvo.Type switch
        {
            Mode.Mouse when salvo == padrao => Funcao.Padrao,
            Mode.Mouse when salvo.Value == "Double Click" => Funcao.Disparo,
            Mode.Mouse => Funcao.Mouse,
            Mode.Fire => Funcao.Disparo,
            Mode.Dpi => Funcao.Dpi,
            Mode.Office => Funcao.Escritorio,
            Mode.Preserved => Funcao.Preservada,
            Mode.Keyboard => Funcao.Teclado,
            Mode.Media => Funcao.Midia,
            Mode.SystemKey => Funcao.Sistema,
            Mode.Macro => Funcao.Macro,
            _ => Funcao.Desativar
        };
        var funcao = escolha ?? categoria;
        var value = funcao == categoria ? salvo : funcao switch
        {
            Funcao.Padrao => padrao,
            Funcao.Mouse => new Binding(Mode.Mouse, "LB"),
            Funcao.Dpi => new Binding(Mode.Dpi, "DPI +"),
            Funcao.Disparo => Binding.Fire(50, 2),
            Funcao.Teclado => new Binding(Mode.Keyboard, ""),
            Funcao.Midia => new Binding(Mode.Media, Profile.MediaMenu[0]),
            Funcao.Sistema => new Binding(Mode.SystemKey, Profile.SystemKeys[0]),
            Funcao.Macro => new Binding(Mode.Macro, p.Macros.FirstOrDefault()?.Name ?? ""),
            Funcao.Escritorio => new Binding(Mode.Office, Atalhos[0]),
            _ => new Binding(Mode.Disabled, "-")
        };
        string[] modes = Data.Portuguese
            ? ["Função padrão", "Botão do mouse", "DPI", "Disparo", "Tecla do teclado", "Multimídia",
                "Função do sistema", "Macro", "Atalhos de escritório", "Desativar"]
            : ["Default Function", "Mouse Key", "DPI Key", "The fire key", "Standard keyboard button",
                "Multimedia Key", "System Function", "Macro Function", "Office Key", "Disable"];
        string titulo = funcao == Funcao.Preservada ? NomeAtribuicao(salvo) : modes[(int)funcao];
        Drop(pane, titulo, modes, n => EditarFuncao(pane, key, (Funcao)n),
            7, 11, 300, compact: true, classicCount: 9);
        var status = Put(pane, "", 320, 11, 246, 30, 12);
        status.Foreground = Brush.Parse("#DADADA");
        bool OferecerEnvio() => value.Type == Mode.Macro && automatico is { Macros: false, Leitura.TemMacros: false };
        void Gravar(bool local)
        {
            p.Keys[key] = value is { Type: Mode.Fire, Interval: < 10 } ? value with { Interval = 10 } : value;
            if (local) Save();
            else Save(Parte.Botoes, 1 << key);
            DrawKey(pane, key);
        }
        var salvar = ProfileIcon(T("Save mapping", "Salvar atribuição"), "save", () =>
        {
            if (OferecerEnvio()) ConfirmarPrimeiraMacro(key, value, Gravar);
            else Gravar(false);
        });
        At(pane, salvar, 713, 11, 30, 30);

        Profile? amostra = null;
        var testar = Btn(T("Test", "Testar"), () =>
        {
            status.Classes.Add("linux");
            if (value.Type == Mode.Dpi)
            {
                amostra ??= Store.Copy(p);
                amostra.Cycle(value.Value == "DPI -" ? -1 : 1);
                status.Text = T("Simulated • ", "Simulação • ") + amostra.Dpi[amostra.Active] + " DPI";
            }
            else if (value.Type == Mode.Macro)
                _ = Preview(p.Macros.First(m => m.Name == value.Value), status, null, Math.Max(1, value.Count));
            else
            {
                var resumo = value.Type switch
                {
                    Mode.Disabled => modes[(int)Funcao.Desativar],
                    Mode.Fire => $"{value.Count} × {value.Interval} ms",
                    _ => value.Value
                };
                status.Text = T("Simulated • ", "Simulação • ") + resumo;
            }
        });
        if (funcao != Funcao.Macro || p.Macros.Count > 0)
            At(pane, testar, 578, 11, 121, 30).Classes.Add("linux");
        void Atualizar(bool valido = true)
        {
            StopPreview();
            testar.IsEnabled = valido && value.Value.Length != 0 && value.Type != Mode.Preserved;
            salvar.IsEnabled = testar.IsEnabled && (value != salvo || OferecerEnvio());
            bool protegida = testar.IsEnabled && value.Type == Mode.Macro &&
                automatico is { Leitura.TemMacros: true, Banco: null };
            status.Classes.Set("linux", protegida);
            status.Text = !valido ? T("Enter 1 to 255.", "Informe de 1 a 255.")
                : !testar.IsEnabled ? ""
                : protegida ? T("Protected macros", "Macros protegidas")
                : value.Type == Mode.Macro ? ""
                : value.Type == Mode.SystemKey ? T("System power control", "Controle de energia")
                : value.Type == Mode.Fire && value.Interval < 10 ? T("Will save as 10 ms", "Será salvo como 10 ms")
                : !ComandosMouse.Suporta(value) ? T("Local profile only", "Apenas no perfil local") : "";
            ToolTip.SetTip(salvar, protegida ? T("Save to profile", "Salvar no perfil") :
                status.Text.Length > 0 ? status.Text :
                OferecerEnvio() ? T("Save to the profile or mouse", "Salvar no perfil ou no mouse") :
                automatico != null ? T("Save to mouse", "Gravar no mouse") : T("Save locally", "Salvar no perfil"));
        }
        Atualizar();
        void Select(string[] keys, string[] labels, int classicCount = 0)
        {
            Put(pane, T("Please select a function", "Selecione uma função"), 17, 51, 350, 30);
            Drop(pane, labels[Array.IndexOf(keys, value.Value)], labels, i =>
            {
                value = new Binding(value.Type, keys[i]);
                Atualizar();
            }, 17, 81, 300, height: 28, compact: funcao == Funcao.Dpi, classicCount: classicCount);
        }

        switch (funcao)
        {
            case Funcao.Mouse:
                int[] ordem = [0, 2, 1, 3, 4, 6, 7];
                Select(ordem.Select(i => Profile.MouseKeys[i]).ToArray(), ordem.Select(NomeBotao).ToArray(), 5);
                break;
            case Funcao.Midia:
                Select(Profile.MediaMenu, NomesMidia);
                break;
            case Funcao.Sistema:
                Select(Profile.SystemKeys, NomesSistema);
                break;
            case Funcao.Dpi:
                Select(["DPI +", "DPI -", "DPI Cycle"], ["DPI+", "DPI-", T("DPI Cycle", "Alternar DPI")]);
                break;
            case Funcao.Escritorio:
                Select(Atalhos, NomesEscritorio);
                break;
            case Funcao.Disparo:
                Put(pane, T("Please enter interval time(ms)", "Informe o intervalo (ms)"), 17, 51, 250, 30);
                Put(pane, T("Please enter the number of keys", "Informe o número de cliques"), 17, 89, 250, 30);
                var tempo = At(pane, Numero(value.Type == Mode.Fire ? value.Interval.ToString() : "50", 3, true), 267, 51, 140, 30);
                var cliques = At(pane, Numero(value.Type == Mode.Fire ? value.Count.ToString() : "2", 3, true), 267, 89, 140, 30);
                void Disparo()
                {
                    if (byte.TryParse(tempo.Text, out byte ms) && ms > 0 && byte.TryParse(cliques.Text, out byte n) && n > 0)
                    {
                        value = Binding.Fire(ms, n);
                        Atualizar();
                    }
                    else Atualizar(false);
                }
                tempo.TextChanging += (_, _) => Disparo();
                cliques.TextChanging += (_, _) => Disparo();
                break;
            case Funcao.Macro:
                EditarMacro(pane, value, (b, ok) => { value = b; Atualizar(ok); });
                break;
            case Funcao.Preservada:
                Put(pane, T("This assignment is on the mouse. The original events are unavailable.",
                    "A função está no mouse. Os eventos originais não estão disponíveis."), 17, 51, 700, 30);
                break;
            case Funcao.Desativar:
                Put(pane, T("Button disabled", "Botão desativado"), 17, 79, 226, 30);
                break;
            case Funcao.Teclado:
                EditarTecla(pane, value.Value, tecla => { value = new Binding(Mode.Keyboard, tecla); Atualizar(); });
                break;
        }
    }

    void EditarMacro(Canvas pane, Binding value, Action<Binding, bool> mudar)
    {
        var nomes = P.Macros.Select(m => m.Name).ToArray();
        string[] modos = NomesModos;
        Put(pane, T("Assigned Macros", "Macros atribuídas"), 17, 51, 300, 30);
        Put(pane, T("Please choose a way of releasing", "Escolha como liberar a macro"), 17, 99, 300, 30);
        var repetir = At(pane, new Canvas(), 17, 139, 630, 30);
        Put(repetir, T("Repeat this macro", "Repetir esta macro"), 0, 0, 300, 30);
        var vezes = At(repetir, Numero(Math.Max(1, value.Count).ToString(), 3), 300, 0, 140, 30);
        Put(repetir, T("Rate", "Vezes"), 445, 0, 145, 30);
        void Atualizar()
        {
            repetir.IsVisible = value.Release == ReleaseMode.Counted;
            byte n = 0;
            bool valido = !repetir.IsVisible || byte.TryParse(vezes.Text, out n) && n > 0;
            value = value with { Count = n };
            mudar(value, valido);
        }
        Drop(pane, value.Value, nomes, i =>
        {
            value = value with { Value = nomes[i] };
            Atualizar();
        }, 317, 51, 350, height: 35);
        Drop(pane, modos[(int)value.Release], modos, i =>
        {
            value = value with { Release = (ReleaseMode)i };
            Atualizar();
        }, 317, 99, 350, height: 35);
        vezes.TextChanging += (_, _) => Atualizar();
        Atualizar();
        if (nomes.Length == 0)
        {
            var criar = Btn(T("Create a macro", "Criar macro"), () =>
            {
                tab = 1;
                Draw();
            });
            At(pane, criar, 578, 11, 121, 30).Classes.Add("linux");
        }
    }

    void EditarTecla(Canvas pane, string atalho, Action<string> mudar)
    {
        string[] partes = atalho.Split(" + ");
        var mods = KeyModifiers.None;
        string tecla = partes[^1];
        foreach (var parte in partes[..^1])
            if (Enum.TryParse<KeyModifiers>(parte, out var mod)) mods |= mod;
        KeyModifiers[] flags = [KeyModifiers.None, KeyModifiers.Shift, KeyModifiers.Control, KeyModifiers.Alt, KeyModifiers.Meta];
        string[] titulos = [T("None", "Nenhum"), "SHIFT", "CTRL", "ALT", "WIN"];
        var marcas = flags.Select(_ => Marca(false, 14)).ToArray();
        Put(pane, "+", 252, 106, 22, 30, 17, true);
        Put(pane, T("Please enter a button", "Pressione uma tecla"), 297, 86, 280, 30);
        var campo = At(pane, Input(tecla, 32, true), 297, 116, 230, 30);
        campo.IsReadOnly = true;
        string Combinacao() => tecla == "" ? "" :
            (mods == KeyModifiers.None ? "" : mods.ToString().Replace(", ", " + ") + " + ") + tecla;
        void Mostrar(bool alterar)
        {
            for (int i = 0; i < flags.Length; i++)
                marcas[i].Source = Source((i == 0 ? mods == KeyModifiers.None : mods.HasFlag(flags[i]))
                    ? "Control/checked" : "Control/unchecked");
            campo.Text = tecla;
            if (alterar)
            {
                string nome = Combinacao();
                if (nome.Length > Profile.MaxShortcut) Toast(T("Shortcut too long.", "Atalho longo demais."));
                mudar(nome.Length <= Profile.MaxShortcut ? nome : "");
            }
        }
        for (int i = 0; i < flags.Length; i++)
        {
            int linha = i;
            var opcao = new Canvas { Width = 196, Height = 25, Background = Brushes.Transparent };
            At(opcao, marcas[i], 0, 5, 14, 14);
            Put(opcao, titulos[i], 31, 0, 164, 25);
            At(pane, Art(titulos[i], opcao, () =>
            {
                mods = linha == 0 ? KeyModifiers.None : mods ^ flags[linha];
                Mostrar(true);
                campo.Focus();
            }, false), 16, 52 + i * 25, 196, 25);
        }
        campo.AddHandler(KeyDownEvent, (_, e) =>
        {
            // Com o foco neste campo, Tab e Esc fazem parte do atalho.
            e.Handled = true;
            if (e.Key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift
                or Key.RightShift or Key.LWin or Key.RWin or Key.None) return;
            if (e.KeyModifiers != KeyModifiers.None) mods = e.KeyModifiers;
            tecla = e.Key.ToString();
            Mostrar(true);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Mostrar(false);
    }
}

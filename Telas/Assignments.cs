using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace M999;
public partial class MainWindow
{
    // O menu do Windows separa a função original e os atalhos de escritório.
    // Ambos usam comandos já compreendidos pelo perfil do M999.
    enum Funcao { Padrao, Mouse, Dpi, Teclado, Midia, Macro, Escritorio, Desativar }
    static readonly string[] Atalhos = ["Control + O", "Control + N", "Control + Z", "Control + S",
        "Control + C", "Control + X", "Control + V", "Control + F", "Control + A"];

    string NomeBotao(int i) => Data.Portuguese ? i switch
    {
        0 => "Esquerdo", 1 => "Direito", 2 => "Meio", 3 => "Avançar", 4 => "Voltar",
        5 => "Clique duplo", 6 => "Rolar para cima", _ => "Rolar para baixo"
    } : Profile.MouseKeys[i];

    internal string DicaBotao(int i)
    {
        var comando = P.Keys[i];
        string destino = comando.Type switch
        {
            Mode.Mouse => NomeBotao(Array.IndexOf(Profile.MouseKeys, comando.Value)),
            Mode.Disabled => T("Disabled", "Desativado"),
            _ => comando.Value
        };
        if (comando == new Binding(Mode.Mouse, Profile.MouseKeys[i]))
            destino = T("Default Function", "Função padrão");
        return $"{NomeBotao(i)}  •  {destino}";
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
            Mode.Mouse => Funcao.Mouse,
            Mode.Dpi => Funcao.Dpi,
            Mode.Keyboard when Atalhos.Contains(salvo.Value) => Funcao.Escritorio,
            Mode.Keyboard => Funcao.Teclado,
            Mode.Media => Funcao.Midia,
            Mode.Macro => Funcao.Macro,
            _ => Funcao.Desativar
        };
        var funcao = escolha ?? categoria;
        var value = funcao == categoria ? salvo : funcao switch
        {
            Funcao.Padrao => padrao,
            Funcao.Mouse => salvo.Type == Mode.Mouse ? salvo : padrao,
            Funcao.Dpi => new Binding(Mode.Dpi, "DPI +"),
            Funcao.Teclado => salvo.Type == Mode.Keyboard ? salvo : new Binding(Mode.Keyboard, "V"),
            Funcao.Midia => new Binding(Mode.Media, "Play / Pause"),
            Funcao.Macro => new Binding(Mode.Macro, p.Macros.FirstOrDefault()?.Name ?? ""),
            Funcao.Escritorio => new Binding(Mode.Keyboard, Atalhos[0]),
            _ => new Binding(Mode.Disabled, "-")
        };

        string[] modes = Data.Portuguese
            ? ["Função padrão", "Botão do mouse", "DPI", "Tecla do teclado", "Multimídia", "Macro", "Atalhos de escritório", "Desativar"]
            : ["Default Function", "Mouse Key", "DPI Key", "Standard keyboard button", "Multimedia Key", "Macro Function", "Office Key", "Disable"];
        Drop(pane, modes[(int)funcao], modes, n => EditarFuncao(pane, key, (Funcao)n), 7, 11, 300);
        Put(pane, T("Button  ", "Botão  ") + NomeBotao(key), 326, 11, 350, 30).Foreground = Brush.Parse("#CDCDCD");
        var status = Put(pane, "", 17, 129, 725, 28, 12);
        var salvar = IconButton(T("Save mapping", "Salvar atribuição"), "common/profile_save_normal", () =>
        {
            p.Keys[key] = value;
            Save();
            DrawKey(pane, key);
        }, "common/profile_save_hot");
        At(pane, salvar, 722, 11, 30, 30);
        void MostrarDestino()
        {
            bool alterado = p.Keys[key] != value;
            salvar.IsEnabled = alterado && value.Value.Length != 0;
            status.Text = alterado ? T("Click the disk to save.", "Clique no disquete para salvar.") : "";
            if (!Data.Real || ProfileUsb.Children.Count == 0) return;
            if (!ComandosMouse.Suporta(value) || perfilLido?.Perfil.BotoesConhecidos == false)
                status.Text = T("Local only. This function cannot be written to the mouse.",
                    "Apenas no perfil local. Esta função ainda não pode ser gravada no mouse.");
            else if (alterado)
                status.Text = T("Save with the disk, then use Apply to mouse.", "Clique no disquete e depois em Aplicar no mouse.");
            else if (perfilLido?.Perfil.Diferencas(p).HasFlag(Parte.Botoes) == true)
                status.Text = T("Saved locally. Choose Apply to mouse to review.", "Salvo no perfil. Use Aplicar no mouse para revisar.");
        }
        MostrarDestino();
        void Select(string[] keys, string[] labels)
        {
            Put(pane, T("Please select a function", "Selecione uma função"), 17, 48, 350, 30);
            Drop(pane, labels[Array.IndexOf(keys, value.Value)], labels, i =>
            {
                StopPreview();
                value = new Binding(value.Type, keys[i]);
                MostrarDestino();
            }, 17, 79, 300);
        }

        switch (funcao)
        {
            case Funcao.Padrao:
                return;
            case Funcao.Mouse:
                int[] ordem = [0, 2, 1, 3, 4, 5, 6, 7];
                Select(ordem.Select(i => Profile.MouseKeys[i]).ToArray(), ordem.Select(NomeBotao).ToArray());
                break;
            case Funcao.Midia:
                string[] media = ["Play / Pause", "Previous", "Next", "Volume -", "Volume +", "Mute"];
                Select(media, Data.Portuguese ? ["Tocar / Pausar", "Anterior", "Próxima", "Volume -", "Volume +", "Silenciar"] :
                    ["Play/Pause", "Pre Track", "Next Track", "Volume -", "Volume +", "Mute"]);
                break;
            case Funcao.Dpi:
                Select(["DPI +", "DPI -", "DPI Cycle"], ["DPI+", "DPI-", T("DPI Cycle", "Alternar DPI")]);
                break;
            case Funcao.Escritorio:
                Select(Atalhos, Data.Portuguese
                    ? ["Abrir", "Novo", "Desfazer", "Salvar", "Copiar", "Recortar", "Colar", "Localizar", "Selecionar tudo"]
                    : ["Open", "New", "Undo", "Save", "Copy", "Cut", "Paste", "Find", "Select All"]);
                break;
            case Funcao.Macro:
                var names = p.Macros.Select(m => m.Name).ToArray();
                if (names.Length == 0)
                {
                    At(pane, Btn(T("Create a macro", "Criar uma macro"), () =>
                    {
                        tab = 1;
                        Draw();
                    }), 17, 79, 224, 30);
                    status.Text = T("Add a macro before assigning it.", "Crie uma macro antes de atribuí-la.");
                    return;
                }

                Select(names, names);
                break;
            case Funcao.Desativar:
                Put(pane, T("Button disabled", "Botão desativado"), 17, 79, 226, 30);
                break;
            case Funcao.Teclado:
                Put(pane, T("Click the field and press a key.", "Clique no campo e pressione uma tecla."), 17, 48, 450, 30);
                var capture = Input(value.Value, 32);
                capture.IsReadOnly = true;
                capture.AddHandler(KeyDownEvent, (_, e) =>
                {
                    if (e.Key is Key.Escape or Key.Tab)
                        return;
                    e.Handled = true;
                    if (e.Key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift)
                        return;
                    string name = (e.KeyModifiers == KeyModifiers.None ? "" : e.KeyModifiers.ToString().Replace(", ", " + ") + " + ") + e.Key;
                    if (name.Length > 32)
                    {
                        Toast(T("Shortcut too long.", "Atalho longo demais."));
                        return;
                    }

                    value = new Binding(Mode.Keyboard, name);
                    capture.Text = name;
                    MostrarDestino();
                }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
                At(pane, capture, 17, 79, 300, 30);
                break;
        }

        // Uma sequência de testes percorre os níveis sem editar o perfil salvo.
        Profile? amostra = null;
        At(pane, Btn(T("Test", "Testar"), () =>
        {
            if (value.Type == Mode.Dpi)
            {
                amostra ??= Store.Copy(p);
                amostra.Cycle(value.Value == Profile.DpiKeys[2] ? -1 : 1);
                status.Text = T("Simulated • ", "Simulação • ") + amostra.Dpi[amostra.Active] + " DPI";
            }
            else if (value.Type == Mode.Macro)
                _ = Preview(p.Macros.First(m => m.Name == value.Value), status, null);
            else
                status.Text = T("Simulated • ", "Simulação • ") + NomeBotao(key) + " → " +
                    (value.Type == Mode.Disabled ? modes[(int)Funcao.Desativar] : value.Value);
        }), 578, 79, 121, 30);
    }
}

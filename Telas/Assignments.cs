using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace M999;
public partial class MainWindow
{
    internal void DrawKey(Canvas pane, int key, Binding? draft = null)
    {
        StopPreview();
        pane.Children.Clear();
        var p = P;
        var value = draft ?? p.Keys[key];
        string[] modes = Data.Portuguese ? ["Botão do mouse", "Tecla do teclado", "Multimídia", "DPI", "Macro", "Desativar"] : ["Mouse Key", "Keyboard Key", "Media Function", "DPI Key", "Macro Function", "Disable"];
        string[] mouse = Data.Portuguese ? ["Esquerdo", "Direito", "Meio", "Avançar", "Voltar", "Clique duplo", "Rolar para cima", "Rolar para baixo"] : Profile.MouseKeys;
        string[] media = Data.Portuguese ? ["Volume +", "Volume -", "Silenciar", "Tocar / Pausar", "Anterior", "Próxima"] : Profile.Media;
        string[] dpis = Data.Portuguese ? ["Alternar DPI", "DPI +", "DPI -"] : Profile.DpiKeys;
        Drop(pane, modes[(int)value.Type], modes, n =>
        {
            var mode = (Mode)n;
            string initial = mode switch
            {
                Mode.Mouse => Profile.MouseKeys[key],
                Mode.Keyboard => "V",
                Mode.Media => Profile.Media[0],
                Mode.Dpi => Profile.DpiKeys[0],
                Mode.Macro => p.Macros.FirstOrDefault()?.Name ?? "",
                _ => "-"
            };
            DrawKey(pane, key, p.Keys[key].Type == mode ? p.Keys[key] : new Binding(mode, initial));
        }, 7, 11, 300);
        Put(pane, T("Button  ", "Botão  ") + mouse[key], 326, 11, 222, 30).Foreground = Brush.Parse("#CDCDCD");
        var status = Put(pane, T("Local preview only", "Prévia local"), 17, 129, 715, 28);
        void MostrarDestino()
        {
            if (!Data.Real || perfilLido == null && ReceptorPendente == null && Usb.Ativo == null) return;
            if (!ComandosMouse.Suporta(value) || perfilLido?.Perfil.BotoesConhecidos == false)
                status.Text = T("Local only. This function cannot be written to the mouse.",
                    "Apenas no perfil local. Esta função ainda não pode ser gravada no mouse.");
            else if (p.Keys[key] != value)
                status.Text = T("Save with the disk, then use Apply to mouse.", "Clique no disquete e depois em Aplicar no mouse.");
            else status.Text = T("Saved in profile ", "Salvo no perfil ") + p.Name +
                T("  •  Use Apply to mouse to review.", "  •  Use Aplicar no mouse para conferir.");
        }
        MostrarDestino();
        void Select(string[] keys, string[] labels)
        {
            Drop(pane, labels[Array.IndexOf(keys, value.Value)], labels, i =>
            {
                StopPreview();
                value = new Binding(value.Type, keys[i]);
                status.Text = T("Click the disk to save.", "Clique no disquete para salvar.");
                MostrarDestino();
            }, 17, 79, 226);
        }

        switch (value.Type)
        {
            case Mode.Mouse:
                Select(Profile.MouseKeys, mouse);
                break;
            case Mode.Media:
                Select(Profile.Media, media);
                break;
            case Mode.Dpi:
                Select(Profile.DpiKeys, dpis);
                break;
            case Mode.Macro:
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
            case Mode.Disabled:
                Put(pane, T("Button disabled", "Botão desativado"), 17, 79, 226, 30);
                break;
            case Mode.Keyboard:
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
                At(pane, capture, 17, 79, 226, 30);
                Put(pane, T("Click the field and press a key.", "Clique no campo e pressione uma tecla."), 258, 79, 297, 30, 12);
                break;
        }

        At(pane, IconButton(T("Save mapping", "Salvar atribuição"), "common/profile_save_normal", () =>
        {
            p.Keys[key] = value;
            Save();
            status.Text = T("Saved in profile ", "Salvo no perfil ") + p.Name;
            MostrarDestino();
        }, "common/profile_save_hot"), 722, 11, 30, 30);
        At(pane, Btn(T("Default", "Padrão"), () =>
        {
            p.Keys[key] = new Binding(Mode.Mouse, Profile.MouseKeys[key]);
            Save();
            DrawKey(pane, key);
        }), 578, 11, 121, 30);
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
                status.Text = T("Simulated • ", "Simulação • ") + mouse[key] + " → " + (value.Type == Mode.Disabled ? modes[5] : value.Value);
        }), 578, 79, 121, 30);
    }
}

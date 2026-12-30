using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarAtalhos302(string temp, Action<bool, string> check)
    {
        var pasta = Path.Combine(temp, "atalhos-302");
        var loja = new Store(pasta);
        loja.Data.Real = false;
        var janela = new MainWindow(loja);
        void Tecla(Key tecla, RawInputModifiers mods = RawInputModifiers.None)
        {
            janela.KeyPress(tecla, mods, PhysicalKey.None, null);
            janela.KeyRelease(tecla, mods, PhysicalKey.None, null);
            Flush();
        }

        janela.Show();
        try
        {
            Clicar(janela, 656, 266); // Avançar
            EscolherAjuste(janela, 511, 467, 4); // Teclado
            var aba = janela.FindControl<Grid>("Host")!;
            void Conferir(Key tecla, RawInputModifiers mods, string nome, byte modificadores, byte uso)
            {
                var antes = loja.Data.Selected.Keys[3];
                var campo = aba.GetVisualDescendants().OfType<TextBox>().Single();
                Clicar(janela, 555, 570);
                Tecla(tecla, mods);
                check(campo.IsFocused && campo.Text == tecla.ToString() && janela.SelectedKey == 3 &&
                      loja.Data.Selected.Keys[3] == antes, $"atalho • {nome} mantém o foco e aguarda o disquete");
                Clicar(janela, 944, 467);
                var salvo = new Store(pasta).Data.Selected.Keys[3];
                byte[] esperado = [0x20, modificadores, uso];
                check(salvo == new Binding(Mode.Keyboard, nome) &&
                      ComandosMouse.Codificar(salvo).SequenceEqual(esperado) &&
                      ComandosMouse.Decodificar(esperado) == salvo, $"atalho • {nome} no perfil e no protocolo USB");
            }

            Conferir(Key.Tab, RawInputModifiers.None, "Tab", 0, 43);
            Conferir(Key.Escape, RawInputModifiers.None, "Escape", 0, 41);
            Conferir(Key.Tab, RawInputModifiers.Shift, "Shift + Tab", 2, 43);
            Clicar(janela, 239, 505); // Nenhum
            Clicar(janela, 239, 555); // CTRL
            Conferir(Key.Escape, RawInputModifiers.None, "Control + Escape", 1, 41);

            Clicar(janela, 511, 467);
            Tecla(Key.Escape);
            check(!janela.FindControl<Canvas>("Choices")!.IsVisible && janela.SelectedKey == 3,
                "atalho • Esc no menu fecha somente a lista");
            Tecla(Key.Escape);
            check(janela.SelectedKey == null, "atalho • Esc fora do campo encerra a edição do botão");
            var nome = janela.FindControl<Canvas>("Sidebar")!.GetVisualDescendants().OfType<TextBox>().Single();
            bool focou = nome.Focus();
            Tecla(Key.Tab);
            check(focou && !nome.IsFocused, "atalho • Tab fora do campo continua navegando entre controles");
        }
        finally { janela.Close(); }
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarMenuMacro(string temp, string fotos, Action<bool, string> check)
    {
        var pasta = Path.Combine(temp, "menu-macro");
        var loja = new Store(pasta);
        loja.Data.Real = false;
        loja.Data.Portuguese = true;
        var inicio = new Step("12", Stroke.MoveRight, 40);
        var fim = new Step("12", Stroke.MoveLeft, 75);
        var macro = new Sequence { Name = "Movimento", Steps = [inicio, fim] };
        loja.Data.Selected.Macros.Add(macro);
        loja.Data.Selected.Interval = 85;
        loja.Save();
        var janela = new MainWindow(loja);
        var modal = janela.FindControl<Grid>("Modal")!;
        ListBox Tabela() => janela.GetVisualDescendants().OfType<ListBox>().Single(b => b.Classes.Contains("macroSteps"));
        void Tecla(Key k)
        {
            janela.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(k, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        ContextMenu Abrir(int indice)
        {
            var tabela = Tabela();
            var alvo = indice < 0 ? tabela : tabela.ContainerFromIndex(indice)!;
            var ponto = alvo.TranslatePoint(new Point(40, 15), janela)!.Value;
            janela.MouseMove(ponto);
            janela.MouseDown(ponto, MouseButton.Right);
            janela.MouseUp(ponto, MouseButton.Right);
            Flush();
            var menu = tabela.ContextMenu!;
            check(menu.IsOpen && tabela.SelectedIndex == indice,
                indice < 0 ? "macro • clique direito na tabela vazia" : "macro • clique direito na linha " + (indice + 1));
            return menu;
        }
        void Escolher(ContextMenu menu, params string[] caminho)
        {
            ItemsControl atual = menu;
            foreach (string nome in caminho)
            {
                var item = atual.Items.OfType<MenuItem>().Single(i => (string?)i.Header == nome && i.IsEnabled);
                var janelaMenu = TopLevel.GetTopLevel(item)!;
                var ponto = item.TranslatePoint(new Point(55, item.Bounds.Height / 2), janelaMenu)!.Value;
                janelaMenu.MouseMove(ponto);
                janelaMenu.MouseDown(ponto, MouseButton.Left);
                janelaMenu.MouseUp(ponto, MouseButton.Left);
                Flush();
                atual = item;
            }
            check(!menu.IsOpen, "macro • o menu fecha ao escolher " + caminho[^1]);
        }

        janela.Show();
        try
        {
            Clicar(janela, 115, 211);
            var tabela = Tabela();
            var extras = janela.FindControl<Grid>("Host")!.GetVisualDescendants().OfType<Control>()
                .Where(c => c.Classes.Contains("linux")).ToArray();
            check(extras.Length == 3 && extras.All(c => !c.IsEffectivelyVisible),
                "macro • editor sem controles extras na faixa acima da tabela");
            Captura(janela, fotos, "M999-Macro-Editor");
            Clicar(janela, 550, 234);
            F8(janela);
            check(extras.All(c => c.IsEffectivelyVisible), "macro • F8 exibe inserção manual e prévia");
            F8(janela);
            check(Tabela() == tabela && tabela.SelectedIndex == 1 && extras.All(c => !c.IsEffectivelyVisible),
                "macro • F8 preserva a tabela e a linha selecionada");
            var menu = Abrir(0);
            using (var foto = TopLevel.GetTopLevel(menu)!.CaptureRenderedFrame())
                foto!.Save(Path.Combine(fotos, "M999-Macro-Menu.png"));
            var botoes = ((MenuItem)menu.Items[2]!).Items.OfType<MenuItem>().ToArray();
            check(botoes.Length == 5 && botoes.All(i => i.Items.Count == 3),
                "macro • os cinco botões oferecem pressionar, soltar e clicar");
            Escolher(menu, "Inserir ação do mouse", "Meio", "Clique");
            var meio = new Step("MB", Stroke.Click, 85);
            check(macro.Steps.SequenceEqual([inicio, meio, fim]) && Tabela().SelectedIndex == 1,
                "macro • insere o botão do meio após a linha apontada com a espera do perfil");
            Escolher(Abrir(1), "Gravar antes", "Ignorar espera");
            Tecla(Key.A);
            Clicar(janela, 658, 407);
            check(macro.Steps.SequenceEqual([inicio, new("A", Stroke.Down, 0), new("A", Stroke.Up, 0), meio, fim]),
                "macro • grava antes da linha sem espera com tempo fixo ativo");
            Escolher(Abrir(3), "Gravar depois", "Gravar");
            Tecla(Key.B);
            Clicar(janela, 658, 407);
            check(macro.Steps.Count == 7 && macro.Steps[4] == new Step("B", Stroke.Down, 0) &&
                macro.Steps[5] is { Key: "B", Event: Stroke.Up } && macro.Steps[6] == fim,
                "macro • grava depois da linha sem substituir a ação seguinte");
            var salvo = File.ReadAllText(loja.FilePath);
            Escolher(Abrir(0), "Gravar antes", "Gravar");
            Tecla(Key.C);
            Tecla(Key.Escape);
            check(!modal.IsVisible && macro.Steps.Count == 7 && File.ReadAllText(loja.FilePath) == salvo,
                "macro • cancelar descarta as teclas da gravação");
            Escolher(Abrir(3), "Editar");
            var campos = modal.GetVisualDescendants().OfType<TextBox>().ToArray();
            check(modal.IsVisible && campos[0].Text == "MB", "macro • editar abre a linha apontada");
            campos[1].Text = "90";
            Tecla(Key.Enter);
            var perfil = new Store(pasta).Data.Selected;
            check(perfil.Macros.Single().Steps[3] == meio with { Delay = 90 } && perfil.Fixed && perfil.Interval == 85,
                "macro • persiste a edição preservando o tempo fixo do perfil");
            Clicar(janela, 319, 594);
            Tecla(Key.Enter);
            var vazio = Abrir(-1);
            check(vazio.Items.OfType<MenuItem>().Single(i => i.IsEnabled).Header as string == "Inserir ação do mouse",
                "macro • a tabela vazia oferece apenas a inserção");
            Escolher(vazio, "Inserir ação do mouse", "Voltar", "Pressionar");
            Escolher(Abrir(0), "Inserir ação do mouse", "Voltar", "Soltar");
            check(loja.Data.Selected.Macros.Last().Steps.SequenceEqual([
                new Step("Backward", Stroke.Down, 85), new Step("Backward", Stroke.Up, 85)]),
                "macro • pressionar e soltar o botão lateral inicia a nova sequência");
        }
        finally { janela.Close(); }
    }
}

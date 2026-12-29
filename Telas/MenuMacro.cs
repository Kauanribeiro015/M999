using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace M999;

public partial class MainWindow
{
    enum TempoGravacao { Perfil, Medido, SemEspera }

    // Ações da tabela do M999. O menu edita passos e nunca reproduz a macro.
    void ConfigurarMenuMacro(ListBox linhas, Sequence macro)
    {
        var menu = new ContextMenu { Background = Brush.Parse("#333333"), MinWidth = 300 };
        int linha = -1;

        MenuItem Acao(string titulo, Action executar)
        {
            var item = new MenuItem { Header = titulo };
            item.Click += (_, _) =>
            {
                if (CurrentMacro == macro && linhas.IsEffectivelyVisible && !Modal.IsVisible)
                    Guard(executar);
            };
            return item;
        }

        MenuItem Gravar(string titulo, int deslocamento) => new()
        {
            Header = titulo,
            Items =
            {
                Acao(T("Record", "Gravar"), () => Record(linhas, macro, linha + deslocamento, TempoGravacao.Medido)),
                Acao(T("Ignore Latency", "Ignorar espera"), () => Record(linhas, macro, linha + deslocamento, TempoGravacao.SemEspera))
            }
        };

        var antes = Gravar(T("Before Recording", "Gravar antes"), 0);
        var depois = Gravar(T("After Recording", "Gravar depois"), 1);
        var mouse = new MenuItem { Header = T("Insert the mouse action", "Inserir ação do mouse") };
        foreach (int botao in new[] { 0, 2, 1, 3, 4 })
        {
            var grupo = new MenuItem { Header = NomeBotao(botao) };
            foreach (var tipo in new[] { Stroke.Down, Stroke.Up, Stroke.Click })
                grupo.Items.Add(Acao(StepsText[(int)tipo], () =>
                {
                    int posicao = linha < 0 ? macro.Steps.Count : linha + 1;
                    InserirPassos(macro, posicao, [new(Profile.MouseKeys[botao], tipo, P.Fixed ? P.Interval : 0)]);
                }));
            mouse.Items.Add(grupo);
        }
        var editar = Acao(T("Edit", "Editar"), () => EditStep(macro, linha));
        menu.Items.Add(antes);
        menu.Items.Add(depois);
        menu.Items.Add(mouse);
        menu.Items.Add(editar);

        // O clique direito deve agir na linha apontada, mesmo com outra selecionada.
        linhas.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(linhas).Properties.IsRightButtonPressed) return;
            if (FindParent<ListBoxItem>(e.Source as Visual) is { } item)
                linhas.SelectedIndex = linhas.IndexFromContainer(item);
        }, RoutingStrategies.Tunnel);
        menu.Opening += (_, _) =>
        {
            StopPreview();
            linha = linhas.SelectedIndex;
            antes.IsEnabled = depois.IsEnabled = editar.IsEnabled = linha >= 0;
        };
        linhas.ContextMenu = menu;
    }
}

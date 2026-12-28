using Avalonia.Automation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Diagnostics;

namespace M999;
public partial class MainWindow
{
    int macroIndex = -1, rowIndex = -1;
    Sequence? CurrentMacro => P.Macros.ElementAtOrDefault(macroIndex);

    bool recording;
    CancellationTokenSource? preview;
    string[] StepsText => Data.Portuguese ? ["Pressionar", "Soltar", "Clique", "Mover à esquerda", "Mover à direita", "Mover para cima", "Mover para baixo", "Aguardar"] : ["Key Down", "Key Up", "Click", "Move to left", "Move to right", "Move to top", "Move to down", "Wait"];

    void AddMacro(Sequence m)
    {
        if (P.Macros.Count >= Store.MaxMacros)
            throw new InvalidDataException("Limite de 40 macros por perfil.");
        m.Name = Store.Title(m.Name, P.Macros.Select(x => x.Name));
        Store.Validate(m);
        P.Macros.Add(m);
        macroIndex = P.Macros.Count - 1;
        rowIndex = -1;
    }

    int Vinculos(Sequence macro) => Enumerable.Range(0, 5)
        .Where(i => P.Keys[i].Type == Mode.Macro && P.Keys[i].Value == macro.Name).Sum(i => 1 << i);

    void InserirPassos(Sequence macro, int posicao, List<Step> passos)
    {
        if (passos.Count == 0) return;
        if (macro.Steps.Count + passos.Count > Store.MaxSteps)
            throw new InvalidDataException("Limite de 300 ações por macro.");
        Store.Validate(new Sequence { Steps = passos });
        macro.Steps.InsertRange(posicao, passos);
        rowIndex = posicao + passos.Count - 1;
        Save(Parte.Botoes, Vinculos(macro));
        Draw();
    }

    void DrawMacros()
    {
        if (CurrentMacro == null)
            macroIndex = P.Macros.Count == 0 ? -1 : 0;
        var macro = CurrentMacro;
        var p = P;
        var panel = Pane();
        bool executar = Data.Real && macro?.Steps.Count > 0;
        var pageStatus = Put(panel, "", 210, 1, executar ? 310 : 454, 23, 12);
        pageStatus.Classes.Add("linux");
        if (executar)
            At(panel, Btn(T("Run on Linux", "Executar no Linux"), () => Guard(() => ReverMacro(macro!))),
                602, 1, 142, 22).Classes.Add("linux");
        pageStatus.Foreground = Brush.Parse("#DEDEDE");
        Put(panel, T("Macroname：", "Nome da macro"), 15, 26, 177, 30, 13, true);
        var names = At(panel, new ListBox { ItemsSource = p.Macros.Select(m => m.Name).ToList(), Background = Brushes.Transparent, Padding = new Thickness(0), SelectedIndex = macroIndex }, 15, 59, 177, 148);
        names.Classes.Add("macroNames");
        names.SelectionChanged += (_, _) =>
        {
            if (names.SelectedIndex < 0 || names.SelectedIndex == macroIndex)
                return;
            macroIndex = names.SelectedIndex;
            rowIndex = -1;
            Draw();
        };
        if (macroIndex >= 0)
            names.ScrollIntoView(macroIndex);
        var proposed = At(panel, Input(""), 15, 400, 177, 30);
        AutomationProperties.SetName(proposed, T("New macro name", "Nome para nova macro"));
        ToolTip.SetTip(proposed, T("Type a name and click +", "Digite o nome e clique em +"));
        void NewMacro()
        {
            string name = proposed.Text?.Trim() ?? "";
            if (name == "")
                Prompt(T("New macro", "Nova macro"), Store.Unique("Macro" + (p.Macros.Count + 1), p.Macros.Select(m => m.Name)), s => AddMacro(new Sequence { Name = s }));
            else
                Guard(() =>
                {
                    AddMacro(new Sequence { Name = name });
                    Draw();
                    Save();
                });
        }

        proposed.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                NewMacro();
            }
        };
        void Need(Action<Sequence> action)
        {
            StopPreview();
            if (macro != null)
                Guard(() => action(macro));
            else
                Toast(T("Click + to create a macro first.", "Clique em + para criar uma macro."));
        }

        Put(panel, T("Insert the mouse action", "Inserir movimento"), 15, 216, 178, 20)
            .Foreground = Brush.Parse("#DADADA");
        for (int i = 0; i < 4; i++)
        {
            int y = 236 + 33 * i;
            var kind = Stroke.MoveLeft + i;
            var distance = At(panel, Input("1", 3, true), 146, y, 46, 30);
            distance.Classes.Add("macroValue");
            AutomationProperties.SetName(distance, StepsText[(int)kind]);
            var move = Btn(StepsText[(int)kind], () => Need(m =>
            {
                if (!int.TryParse(distance.Text, out int d) || d is < 1 or > 255)
                    throw new InvalidDataException("Movimento permitido de 1 a 255.");
                InserirPassos(m, m.Steps.Count, [new(d.ToString(), kind, p.Fixed ? p.Interval : 0)]);
            }));
            At(panel, move, 15, y, 128, 30);
            move.IsEnabled = distance.IsEnabled = macro != null;
            move.Opacity = distance.Opacity = macro == null ? .78 : 1;
            move.Background = Brushes.Black;
        }

        At(panel, Rule(Brush.Parse("#242424")), 15, 440, 177, 30);
        void Tool(int n, string name, string title, Action click) =>
            At(panel, IconButton(title, "common/profile_" + name, click), 15 + n * 35, 440, 30, 30)
                .IsEnabled = n is 0 or 2 || macro != null;
        Tool(0, "import_normal", T("Import macro", "Importar macro"), () => _ = ImportarArquivo(perfil: false));
        Tool(1, "sub_normal", T("Delete macro", "Excluir macro"), () => Need(m => Prompt(T("Delete macro? ", "Excluir macro? ") + m.Name, null, _ =>
        {
            p.RemoveMacro(m);
            macroIndex = Math.Min(macroIndex, p.Macros.Count - 1);
            rowIndex = -1;
        }, Vinculos(m))));
        Tool(2, "add1_hot", T("Create macro", "Criar macro"), NewMacro);
        Tool(3, "editname1_normal", T("Rename macro", "Renomear macro"), () => Need(m => Prompt(T("Rename macro", "Renomear macro"), m.Name, s => p.RenameMacro(m, s))));
        Tool(4, "export_normal", T("Export macro", "Exportar macro"), () => EscolherExportacao(perfil: false));
        Grid Line(string a, string b, string c, bool head)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,*,*"),
                Background = head ? Brush.Parse("#848484") : Brushes.Transparent,
                Height = head ? 30 : 29
            };
            string[] columns = [a, b, c];
            for (int i = 0; i < 3; i++)
            {
                var cell = new Border
                {
                    Child = Label(columns[i], 13, true),
                    BorderThickness = new Thickness(i == 0 ? 0 : head ? 3 : 1, 0, 0, 0),
                    BorderBrush = Brush.Parse(head ? "#010101" : "#353535")
                };
                Grid.SetColumn(cell, i);
                grid.Children.Add(cell);
            }

            return grid;
        }

        At(panel, new Border { BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#333333") }, 205, 24, 542, 410);
        At(panel, Line(T("Keystroke", "Tecla"), T("Action", "Ação"), T("Delay(ms)", "Espera (ms)"), true), 206, 24, 540, 30);
        var rows = At(panel, new ListBox { Background = Brushes.Black, Padding = new Thickness(0) }, 206, 55, 540, 378);
        rows.Classes.Add("macroSteps");
        ScrollViewer.SetHorizontalScrollBarVisibility(rows, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        if (macro != null)
        {
            var eventsList = StepsText;
            foreach (var s in macro.Steps)
                rows.Items.Add(Line(s.Key, eventsList[(int)s.Event], s.Delay.ToString(), false));
            if (rowIndex >= macro.Steps.Count)
                rowIndex = -1;
            rows.SelectedIndex = rowIndex;
            if (rowIndex >= 0)
                Dispatcher.UIThread.Post(() =>
                {
                    if (rows.SelectedIndex >= 0)
                        rows.ScrollIntoView(rows.SelectedIndex);
                });
            rows.SelectionChanged += (_, _) =>
            {
                rowIndex = rows.SelectedIndex;
            };
            rows.DoubleTapped += (_, _) =>
            {
                if (rows.SelectedIndex >= 0)
                {
                    StopPreview();
                    EditStep(macro, rows.SelectedIndex);
                }
            };
            rows.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter && rows.SelectedIndex >= 0)
                {
                    StopPreview();
                    EditStep(macro, rows.SelectedIndex);
                    e.Handled = true;
                }
            };
            ConfigurarMenuMacro(rows, macro);
            pageStatus.Text = T("Right-click a row for more options.", "Clique com o botão direito em uma linha.");
        }

        At(panel, Rule(Brush.Parse("#242424")), 205, 444, 542, 30);
        At(panel, IconButton(T("Record in this window", "Gravar nesta janela"), "macro/rec_normal",
            () => Need(m => Record(m, m.Steps.Count, TempoGravacao.Perfil))), 205, 444, 50, 30)
            .IsEnabled = macro != null;
        var interval = At(panel, Input(p.Interval.ToString(), 5, true), 411, 445, 55, 28);
        AutomationProperties.SetName(interval, T("Fixed delay (ms)", "Tempo fixo (ms)"));
        interval.Classes.Add("macroValue");
        void IntervalCommit()
        {
            if (int.TryParse(interval.Text, out var v) && v is >= 0 and <= 60000)
            {
                if (p.Interval != v)
                {
                    p.Interval = v;
                    Save();
                }
            }
            else
            {
                interval.Text = p.Interval.ToString();
                Toast("0 – 60000 ms");
            }
        }

        interval.LostFocus += (_, _) => IntervalCommit();
        interval.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                IntervalCommit();
                e.Handled = true;
            }
        };
        interval.IsEnabled = macro != null && p.Fixed;
        var fixedZone = new Canvas
        {
            Width = 132,
            Height = 30,
            Background = Brushes.Transparent
        };
        var light = At(fixedZone, Circle(p.Fixed, Brushes.Red), 6, 9, 12, 12);
        Put(fixedZone, T("Fixed Time(ms)", "Tempo fixo"), 23, 0, 109, 30, 13);
        var fixedDelay = At(panel, Art(T("Fixed delay", "Tempo de espera fixo"), fixedZone, () =>
        {
            p.Fixed = !p.Fixed;
            interval.IsEnabled = p.Fixed;
            light.Fill = p.Fixed ? Brushes.Red : Brushes.Transparent;
            Save();
        }), 265, 444, 132, 30);
        fixedDelay.IsEnabled = macro != null;
        fixedDelay.Opacity = macro == null ? .82 : 1;
        Put(panel, "ms", 468, 444, 25, 30, 12);
        void MoveRow(int target)
        {
            Need(m =>
            {
                int old = rows.SelectedIndex;
                if (old < 0)
                {
                    Toast(T("Select a row.", "Selecione uma linha."));
                    return;
                }

                var step = m.Steps[old];
                m.Steps.RemoveAt(old);
                if (target >= 0)
                {
                    target = Math.Min(target, m.Steps.Count);
                    m.Steps.Insert(target, step);
                    rowIndex = target;
                }
                else
                    rowIndex = Math.Min(old, m.Steps.Count - 1);
                Draw();
                Save(Parte.Botoes, Vinculos(m));
            });
        }

        string[] icons = ["up_top", "up", "down", "down_bottom", "delete", "clear"];
        string[] actions = Data.Portuguese ? ["Início", "Subir", "Descer", "Fim", "Excluir ação", "Limpar ações"] : ["Top", "Up", "Down", "Bottom", "Delete action", "Clear"];
        for (int i = 0; i < 6; i++)
        {
            int n = i;
            var cmd = IconButton(actions[i], "macro/" + icons[i] + "_normal", () =>
            {
                if (n == 5)
                    Need(m => Prompt(T("Clear all actions?", "Apagar todas as ações?"), null, _ =>
                    {
                        m.Steps.Clear();
                        rowIndex = -1;
                    }, Vinculos(m)));
                else
                    MoveRow(n switch
                    {
                        0 => 0,
                        1 => Math.Max(0, rowIndex - 1),
                        2 => rowIndex + 1,
                        3 => int.MaxValue,
                        _ => -1
                    });
            }, "macro/" + icons[i] + "_over");
            At(panel, cmd, 520 + i * 35, 444, 30, 30);
            cmd.IsEnabled = macro?.Steps.Count > 0;
        }

        if (macro != null)
        {
            var add = At(panel, Btn("+", () =>
            {
                StopPreview();
                EditStep(macro, -1);
            }), 528, 1, 29, 22);
            add.Classes.Add("linux");
            ToolTip.SetTip(add, T("Insert a step", "Inserir ação"));
            var play = Btn("▶", () =>
            {
                if (preview != null)
                    StopPreview();
                else
                    _ = Preview(macro, pageStatus, rows);
            });
            play.Name = "Play";
            ToolTip.SetTip(play, T("Preview / stop", "Simular / parar"));
            At(panel, play, 564, 1, 30, 22).Classes.Add("linux");
            play.IsEnabled = macro.Steps.Count > 0;
        }
    }

    void ReverMacro(Sequence macro)
    {
        StopPreview();
        var acoes = MacroLinux.Preparar(macro);
        var painel = Dialog(T("Run on Linux", "Executar no Linux") + "  •  " + macro.Name, 580, 414);
        Put(painel, T("Review all actions. They will be sent once to the active window.",
            "Confira todas as ações. Elas serão enviadas uma vez à janela ativa."), 20, 50, 540, 30);
        At(painel, new ListBox
        {
            Background = Brushes.Black,
            ItemsSource = macro.Steps.Select((s, i) => $"{i + 1}.    {StepsText[(int)s.Event]}    {s.Key}    •    {s.Delay} ms").ToList()
        }, 20, 85, 536, 182);
        var estado = Put(painel, T("After starting, you have 3 seconds to switch windows.",
            "Ao iniciar, você terá 3 segundos para trocar de janela."), 20, 275, 536, 30);
        Put(painel, T("Return to M999 to stop. This macro stays on this computer.",
            "Volte ao M999 para parar. A macro fica neste computador."), 20, 304, 536, 26, 13);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 259, 356, 125, 34);
        Button? iniciar = null;
        iniciar = At(painel, Btn(T("Start once", "Iniciar uma vez"), async () =>
        {
            if (iniciar?.IsEnabled != true) return;
            iniciar.IsEnabled = false;
            using var parar = new CancellationTokenSource();
            void Voltou(object? sender, EventArgs e) => parar.Cancel();
            Activated += Voltou;
            modalCleanup = parar.Cancel;
            string mensagem;
            try
            {
                await MacroLinux.Reproduzir(acoes, parar.Token, segundos =>
                {
                    if (segundos == 0 && IsActive) parar.Cancel();
                    estado.Text = segundos > 0 ? T("Switch windows in ", "Troque de janela em ") + segundos + " s"
                        : T("Running…", "Executando…");
                });
                mensagem = T("Macro completed.", "Macro concluída.");
            }
            catch (OperationCanceledException) { mensagem = T("Macro stopped.", "Macro interrompida."); }
            catch (Exception e) { mensagem = e.Message; }
            finally { Activated -= Voltou; }
            if (painel.IsAttachedToVisualTree())
            {
                EndDialog();
                Toast(mensagem);
            }
        }), 399, 356, 158, 34);
    }

    void EditStep(Sequence macro, int at)
    {
        var panel = Dialog(at < 0 ? T("Add action", "Adicionar ação") : T("Edit action", "Editar ação"), 476, 249);
        var old = at >= 0 ? macro.Steps[at] : new Step("A", Stroke.Down, P.Fixed ? P.Interval : 0);
        var kind = old.Event;
        Put(panel, T("Action", "Ação"), 20, 56, 180);
        Put(panel, T("Key / distance", "Tecla / distância"), 212, 56, 123);
        Put(panel, T("Delay (ms)", "Espera (ms)"), 348, 56, 111);
        var name = At(panel, Input(old.Key, 32), 212, 83, 120, 30);
        var delay = At(panel, Input(old.Delay.ToString(), 5), 348, 83, 106, 30);
        name.IsEnabled = kind != Stroke.Wait;
        Drop(panel, StepsText[(int)kind], StepsText, i =>
        {
            kind = (Stroke)i;
            name.IsEnabled = kind != Stroke.Wait;
            if (kind == Stroke.Wait)
                name.Text = "-";
            else if (kind is >= Stroke.MoveLeft and <= Stroke.MoveDown && !int.TryParse(name.Text, out _))
                name.Text = "1";
            else if (name.Text == "-")
                name.Text = "A";
        }, 20, 83, 176);
        Put(panel, T("The delay is applied before the action. Maximum 60000 ms.", "A espera ocorre antes da ação. Máximo de 60000 ms."), 20, 124, 440, 24, 12);
        accept = () => Guard(() =>
        {
            if (!int.TryParse(delay.Text, out int ms) || ms is < 0 or > 60000)
                throw new InvalidDataException("0 – 60000 ms");
            var step = new Step(name.Text?.Trim() ?? "", kind, ms);
            if (at < 0)
                InserirPassos(macro, macro.Steps.Count, [step]);
            else
            {
                Store.Validate(new Sequence { Steps = [step] });
                macro.Steps[at] = step;
                rowIndex = at;
                Save(Parte.Botoes, Vinculos(macro));
                Draw();
            }
            EndDialog();
        });
        At(panel, Btn(T("Cancel", "Cancelar"), EndDialog), 215, 191, 110, 32);
        At(panel, Btn("OK", accept), 339, 191, 115, 32);
    }

    // Só esta caixa focada recebe teclas. Não há captura global.
    void Record(Sequence macro, int posicao, TempoGravacao tempo)
    {
        var panel = Dialog(T("Record macro", "Gravar macro"), 540, 270);
        Put(panel, T("Only keys typed in the field below will be captured.", "Apenas as teclas digitadas no campo abaixo serão gravadas."), 20, 58, 496, 26);
        var field = At(panel, Input("", 120, true), 20, 95, 497, 43);
        field.IsReadOnly = true;
        field.Watermark = T("Press a key • Esc cancels", "Pressione uma tecla • Esc cancela");
        var status = Put(panel, "", 20, 151, 496, 26);
        var pending = new List<Step>();
        HashSet<Key> pressed = [];
        var watch = Stopwatch.StartNew();
        void Capture(KeyEventArgs e, bool down)
        {
            if (e.Key is Key.Escape or Key.Tab || !recording)
                return;
            e.Handled = true;
            if (pending.Count + macro.Steps.Count >= Store.MaxSteps)
            {
                status.Text = "300 / 300";
                return;
            }

            if (down ? !pressed.Add(e.Key) : !pressed.Remove(e.Key))
                return;
            int delay = tempo switch
            {
                TempoGravacao.SemEspera => 0,
                TempoGravacao.Perfil when P.Fixed => P.Interval,
                _ => pending.Count == 0 ? 0 : (int)Math.Min(60000, watch.ElapsedMilliseconds)
            };
            watch.Restart();
            var step = new Step(e.Key.ToString(), down ? Stroke.Down : Stroke.Up, delay);
            pending.Add(step);
            field.Text = step.Key + "   •   " + StepsText[(int)step.Event];
            status.Text = T("Actions", "Ações") + "   " + pending.Count + "      " + delay + " ms";
        }

        field.AddHandler(KeyDownEvent, (_, e) => Capture(e, true), RoutingStrategies.Tunnel);
        field.AddHandler(KeyUpEvent, (_, e) => Capture(e, false), RoutingStrategies.Tunnel);
        field.LostFocus += (_, _) =>
        {
            pressed.Clear();
            watch.Restart();
        };
        recording = true;
        modalCleanup = () => recording = false;
        At(panel, Btn(T("Cancel", "Cancelar"), EndDialog), 214, 209, 118, 35);
        At(panel, Btn(T("Stop and add", "Parar e inserir"), () =>
        {
            EndDialog();
            Guard(() => InserirPassos(macro, posicao, pending));
        }), 344, 209, 173, 35);
        Dispatcher.UIThread.Post(() => field.Focus());
    }

    internal void StopPreview()
    {
        preview?.Cancel();
        preview = null;
        if (playButton != null)
            playButton.Content = Label("▶", 13, true);
        if (playStatus != null)
            playStatus.Text = T("Stopped.", "Simulação interrompida.");
        playButton = null;
        playStatus = null;
    }

    Button? playButton;
    TextBlock? playStatus;
    async Task Preview(Sequence macro, TextBlock status, ListBox? rows, int repeticoes = 1)
    {
        StopPreview();
        if (macro.Steps.Count == 0)
        {
            status.Text = T("Empty macro.", "Macro vazia.");
            return;
        }

        using var cancel = new CancellationTokenSource();
        preview = cancel;
        playStatus = status;
        if (rows?.Parent is Canvas panel)
        {
            playButton = panel.Children.OfType<Button>().FirstOrDefault(b => b.Name == "Play");
            if (playButton != null)
                playButton.Content = Label("■", 13, true);
        }

        var steps = macro.Steps.ToArray();
        try
        {
            for (int passo = 0; passo < steps.Length * repeticoes; passo++)
            {
                int i = passo % steps.Length;
                var s = steps[i];
                status.Text = $"{passo + 1} / {steps.Length * repeticoes}     {s.Key}   •   {StepsText[(int)s.Event]}   •   {s.Delay} ms";
                if (rows != null)
                {
                    rows.SelectedIndex = i;
                    rows.ScrollIntoView(i);
                }

                await Task.Delay(s.Delay, cancel.Token);
                if (s.Delay == 0 && passo % 30 == 29) await Task.Delay(1, cancel.Token);
            }

            status.Text = T("Preview complete. No input was sent.", "Simulação concluída. Nenhum comando foi enviado.");
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (preview == cancel)
            {
                if (playButton != null)
                    playButton.Content = Label("▶", 13, true);
                preview = null;
                playButton = null;
                playStatus = null;
            }
        }
    }
}

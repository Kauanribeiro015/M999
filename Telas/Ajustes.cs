using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace M999;
public partial class MainWindow
{
    void DrawDpi()
    {
        var p = P;
        var page = Pane();
        Put(page, T("Dpi Settings", "Ajustes de DPI"), 16, 10, 320, 22, 14);
        for (int i = 0; i < 5; i++)
            DpiRow(page, p, i, 34 + i * 45);
        At(page, Rule(Brush.Parse("#032D2B")), 23, 273, 720, 1);
        Put(page, T("Quick mouse setup", "Configuração rápida do mouse"), 29, 288, 400, 21, 14);
        var quick = new Canvas
        {
            Width = 440,
            Height = 42,
            Background = Brushes.Transparent
        };
        At(quick, Pair("common/window_mouse_normal", "common/window_mouse_down"), 0, 0, 43, 42);
        Put(quick, T("Set the window mouse property", "Opções do ponteiro"), 59, 0, 375, 42, 14);
        At(page, Art(Data.Real ? T("KDE mouse settings", "Configurações do mouse no KDE") :
            T("Local preview", "Prévia local"), quick, PointerOptions), 37, 330, 440, 42);
        Put(page, T("USB report rate", "Taxa de atualização USB"), 27, 400, 370, 22, 14);
        for (int i = 0; i < 4; i++)
        {
            int rate = Profile.Rates[i];
            string normal = rate switch
            {
                1000 => "1000HZ_normal",
                250 => "250HZ",
                _ => rate + "HZ1"
            };
            string hot = "common/" + rate + "HZ_hot";
            string down = "common/" + rate + "HZ_down";
            var btn = IconButton(rate + " Hz", p.Rate == rate ? down : "common/" + normal, () =>
            {
                p.Rate = rate;
                Save(Parte.Taxa);
                Draw();
            }, p.Rate == rate ? down : hot, down);
            At(page, btn, 27 + i * 115, 433, 94, 28);
        }
    }

    void DpiRow(Canvas page, Profile p, int index, int y)
    {
        bool enabled = p.Enabled[index], current = p.Active == index;
        string name = "Dpi" + (index + 1);
        var toggle = new Grid
        {
            Width = 24,
            Height = 24,
            Background = Brushes.Transparent
        };
        if (current)
            toggle.Children.Add(new Avalonia.Controls.Shapes.Ellipse { Width = 12, Height = 12, Fill = Brushes.Red });
        toggle.Children.Add(Marca(enabled));
        void SalvarDpi()
        {
            int valor = p.Dpi[index];
            bool selecionado = p.Active == index;
            Save(Parte.Dpi, ajuste: mouse =>
            {
                mouse.Dpi[index] = valor;
                if (!selecionado) return;
                mouse.Enabled[index] = true;
                mouse.Active = index;
            });
        }
        At(page, Art(T("Enable / disable ", "Ativar ou desativar ") + name, toggle, () => Guard(() =>
        {
            p.Enable(index);
            bool habilitar = p.Enabled[index];
            Save(Parte.Dpi, ajuste: mouse =>
            {
                if (mouse.Enabled[index] != habilitar) mouse.Enable(index);
            });
            Draw();
        })), 31, y + 5, 24, 24);
        void Choose()
        {
            p.Active = index;
            p.Enabled[index] = true;
            SalvarDpi();
            Draw();
        }

        var title = Label(name, 14);
        title.Width = 50;
        At(page, Art(name, title, Choose, false), 68, y, 50, 30).Opacity = enabled ? 1 : .52;
        At(page, Rule(Brush.Parse("#032D2B")), 128, y + 7, 1, 16);
        var checkbox = new Grid
        {
            Background = Brushes.Transparent,
            Width = 24,
            Height = 26
        };
        var check = Pic("Control/kogei" + (current ? "1" : ""));
        check.Width = check.Height = 14;
        checkbox.Children.Add(check);
        At(page, Art(T("Select ", "Selecionar ") + name, checkbox, Choose), 134, y + 1, 24, 26);
        var edit = At(page, Numero(p.Dpi[index].ToString(), 5), 521, y, 60, 30);
        edit.Foreground = Brush.Parse("#DADADA");
        edit.FontSize = 13;
        AutomationProperties.SetName(edit, name);
        var bar = At(page, new Canvas { Background = Brushes.Transparent, Focusable = true, Cursor = new Cursor(StandardCursorType.Hand) }, 163, y, 348, 30);
        AutomationProperties.SetName(bar, $"{name} • {Profile.MinDpi} – {Profile.MaxDpi}");
        string limite = T("Above 30000 DPI, odd values round up to the next even number.",
            "Acima de 30000 DPI, valores ímpares sobem para o próximo par.");
        string dica = T("Select the square next to the level to use it. Press Enter to confirm the value.",
            "Marque o quadrado ao lado do nível para usá-lo. Confirme o valor com Enter.");
        ToolTip.SetTip(edit, $"{Profile.MinDpi} – {Profile.MaxDpi} DPI\n{limite}\n{dica}");
        ToolTip.SetTip(bar, dica);
        At(bar, Pic("Control/SliderBar_BK"), 0, 8, 348, 14);
        var fill = At(bar, Pic("Control/SliderBar_BK1"), 0, 8, 1, 14);
        var thumb = At(bar, Pic("Control/SliderBar1_Thumb"), 0, 8, 7, 14);
        bar.IsEnabled = edit.IsEnabled = enabled;
        bar.Opacity = edit.Opacity = enabled ? 1 : .42;
        void Update(int value)
        {
            p.Dpi[index] = Profile.DpiEfetivo(Math.Clamp(value, Profile.MinDpi, Profile.MaxDpi));
            double x = 341d * (p.Dpi[index] - Profile.MinDpi) / (Profile.MaxDpi - Profile.MinDpi);
            Canvas.SetLeft(thumb, x);
            fill.Width = x + 3;
            if (edit.Text != p.Dpi[index].ToString())
                edit.Text = p.Dpi[index].ToString();
        }

        Update(p.Dpi[index]);
        void Commit(bool confirmar = false)
        {
            // Enter pode confirmar um valor local que ainda não está no mouse.
            if (!confirmar && edit.Text == p.Dpi[index].ToString())
                return;
            if (int.TryParse(edit.Text, out int val) && val is >= Profile.MinDpi and <= Profile.MaxDpi)
            {
                Update(val);
                SalvarDpi();
            }
            else
            {
                Update(p.Dpi[index]);
                Toast(T($"Enter {Profile.MinDpi}–{Profile.MaxDpi} DPI.",
                    $"Informe um valor de {Profile.MinDpi} a {Profile.MaxDpi} DPI."));
            }
        }

        edit.LostFocus += (_, _) => Commit();
        edit.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Commit(confirmar: true);
                bar.Focus();
                e.Handled = true;
            }
        };
        bool dragging = false;
        void Drag(PointerEventArgs e)
        {
            var pos = Math.Clamp((e.GetPosition(bar).X - 3.5) / 341, 0, 1);
            Update(Profile.MinDpi + (int)Math.Round(pos * (Profile.MaxDpi - Profile.MinDpi) / 50) * 50);
        }

        bar.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed)
                return;
            bar.Focus();
            dragging = true;
            e.Pointer.Capture(bar);
            Drag(e);
            e.Handled = true;
        };
        bar.PointerMoved += (_, e) =>
        {
            if (dragging)
                Drag(e);
        };
        bar.PointerReleased += (_, e) =>
        {
            if (dragging)
            {
                Drag(e);
                e.Pointer.Capture(null);
            }
        };
        bar.PointerCaptureLost += (_, _) =>
        {
            if (dragging)
            {
                dragging = false;
                SalvarDpi();
            }
        };
        bar.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Left or Key.Right or Key.Home or Key.End))
                return;
            Update(e.Key switch
            {
                Key.Home => Profile.MinDpi,
                Key.End => Profile.MaxDpi,
                Key.Left => p.Dpi[index] - 50,
                _ => p.Dpi[index] + 50
            });
            e.Handled = true;
            SalvarDpi();
        };
    }

    void PointerOptions()
    {
        if (Data.Real)
        {
            Guard(Desktop.AbrirPonteiro);
            return;
        }
        var p = P;
        var win = Dialog(T("Quick mouse setup • Simulation", "Ajustes do ponteiro • Simulação"), 530, 366);
        int[] values = [p.Pointer, p.Scroll, p.DoubleClick];
        void Row(int n, string label, int min, int max, int step)
        {
            int y = 57 + n * 55;
            Put(win, label, 20, y, 270, 22);
            var val = Put(win, values[n].ToString(), 429, y + 16, 65, 24, 14, true);
            var slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                TickFrequency = step,
                IsSnapToTickEnabled = true,
                Value = values[n]
            };
            slider.ValueChanged += (_, _) =>
            {
                values[n] = (int)slider.Value;
                val.Text = values[n].ToString();
            };
            At(win, slider, 18, y + 18, 407, 28);
        }

        Row(0, T("Adjust pointer speed", "Velocidade do ponteiro"), 1, 20, 1);
        Row(1, T("Rolling speed", "Velocidade de rolagem"), 1, 12, 1);
        Row(2, T("Double-click speed (ms)", "Clique duplo (ms)"), 100, 900, 10);
        bool precision = p.Precision, full = p.FullPage;
        At(win, Check(T("Provide pointer accuracy", "Precisão do ponteiro"), precision, b => precision = b), 20, 230, 250, 32);
        At(win, Check(T("Scrolling a page", "Rolar uma página"), full, b => full = b), 278, 230, 216, 32);
        Put(win, T("Saved in this profile only.", "Salvo apenas neste perfil."), 20, 284, 300);
        At(win, Btn("OK", () =>
        {
            p.Pointer = values[0];
            p.Scroll = values[1];
            p.DoubleClick = values[2];
            p.Precision = precision;
            p.FullPage = full;
            EndDialog();
            Save();
        }), 380, 307, 124, 33);
    }

    void DrawPerformance()
    {
        var page = Pane();
        var p = P;
        for (int i = 0; i < 4; i++)
        {
            int n = i, y = 20 + n * 75, level = i % 2 + 1;
            string type = i < 2 ? "Bluetooth" : "2.4G";
            Put(page, T($"{type} Level {level} sleep", $"{type} • Suspensão {level}"), 68, y, 208, 25);
            var options = Profile.SleepOptions.Take(level == 1 ? 6 : 7).Select(v => v + " min");
            Drop(page, p.Sleep[n] + " min", options, k =>
            {
                p.Sleep[n] = Profile.SleepOptions[k];
                Save(Parte.Desempenho, ajuste: mouse => mouse.Sleep[n] = Profile.SleepOptions[k]);
            }, 51, y + 25);
        }

        Put(page, T("Debounce", "Debounce do clique"), 298, 19, 210, 25);
        Drop(page, p.Debounce + " ms", Profile.DebounceOptions.Select(x => x + " ms"), i =>
        {
            p.Debounce = Profile.DebounceOptions[i];
            Save(Parte.Desempenho, ajuste: mouse => mouse.Debounce = Profile.DebounceOptions[i]);
        }, 281, 44);
        Put(page, T("Bottom LED Light", "Iluminação da base"), 298, 94, 211, 25);
        // A ordem do menu não é a dos códigos gravados pelo receptor.
        string[] luzes = ["Steady", "Breath", "Off"];
        string[] led = Data.Portuguese ? ["Fixa", "Respiração", "Desligada"] : ["Normal", "Breath", "Off"];
        Drop(page, led[Array.IndexOf(luzes, p.Led)], led, i =>
        {
            p.Led = luzes[i];
            Save(Parte.Desempenho, ajuste: mouse => mouse.Led = luzes[i]);
        }, 281, 119);
    }
}

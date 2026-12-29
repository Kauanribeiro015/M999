using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace M999;
// Medidas em pixels lógicos da janela original (1000 x 640).
public partial class MainWindow
{
    static readonly IBrush Red = Brush.Parse("#F21818"), Coal = Brush.Parse("#1D1D1D");
    static readonly Dictionary<string, Bitmap> Bitmaps = [];
    static Bitmap Source(string name)
    {
        if (!Bitmaps.TryGetValue(name, out var bitmap))
        {
            using var input = AssetLoader.Open(new Uri($"avares://M999/Assets/{name}.png"));
            Bitmaps[name] = bitmap = new Bitmap(input);
        }

        return bitmap;
    }

    static Image Pic(string name) => new()
    {
        Source = Source(name),
        Stretch = Stretch.Fill
    };
    static T At<T>(Canvas parent, T c, double x, double y, double w, double h)
        where T : Control
    {
        c.Width = w;
        c.Height = h;
        Canvas.SetLeft(c, x);
        Canvas.SetTop(c, y);
        parent.Children.Add(c);
        return c;
    }

    static TextBlock Label(string text, double size = 13, bool center = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = Brushes.White,
        TextTrimming = TextTrimming.CharacterEllipsis,
        TextAlignment = center ? TextAlignment.Center : TextAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center
    };
    static TextBlock Put(Canvas p, string text, double x, double y, double w, double h = 24, double size = 13, bool center = false)
    {
        var label = Label(text, size, center);
        At(p, new Border { Child = label }, x, y, w, h);
        return label;
    }

    static TextBox Input(string text, int limit = 24, bool center = false) => new()
    {
        Text = text,
        MaxLength = limit,
        TextAlignment = center ? TextAlignment.Center : TextAlignment.Left
    };

    static TextBox Numero(string text, int limit, bool center = true)
    {
        var field = Input(text, limit, center);
        // Recuse a entrada inteira, inclusive ao colar. "1,5" não pode virar 15 DPI.
        string anterior = text;
        field.TextChanging += (_, _) =>
        {
            string atual = field.Text ?? "";
            if (atual.Length <= limit && atual.All(char.IsAsciiDigit))
                anterior = atual;
            else
                field.Text = anterior;
        };
        return field;
    }
    static Button Btn(string text, Action click)
    {
        var b = new Button
        {
            Content = Label(text, 13, true),
            Padding = new Thickness(1, 0),
            BorderThickness = new Thickness(1),
            BorderBrush = Red,
            CornerRadius = new CornerRadius(0),
            MinWidth = 0,
            MinHeight = 0
        };
        b.Classes.Add("plain");
        AutomationProperties.SetName(b, text);
        b.Click += (_, _) => click();
        return b;
    }

    static Button Art(string title, Control content, Action click, bool tip = true)
    {
        var b = new Button
        {
            Content = content,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            MinHeight = 0,
            MinWidth = 0
        };
        b.Classes.Add("art");
        AutomationProperties.SetName(b, title);
        if (tip)
            ToolTip.SetTip(b, title);
        b.Click += (_, _) => click();
        return b;
    }

    static Grid Pair(string image, string? over = null)
    {
        Grid layer = new();
        layer.Children.Add(Pic(image));
        if (over != null)
        {
            var hover = Pic(over);
            hover.Classes.Add("hover");
            layer.Children.Add(hover);
        }

        return layer;
    }

    static Button IconButton(string title, string name, Action click, string? over = null,
        string? pressed = null, string? disabled = null)
    {
        var image = Pic(name);
        var button = Art(title, image, click);
        if (disabled != null) button.Classes.Add("disabledArt");
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property != IsPointerOverProperty && e.Property != Button.IsPressedProperty &&
                e.Property != IsEnabledProperty) return;
            image.Source = Source(!button.IsEnabled ? disabled ?? name :
                button.IsPressed ? pressed ?? over ?? name : button.IsPointerOver ? over ?? name : name);
        };
        return button;
    }

    static Button ProfileIcon(string title, string key, Action click)
    {
        string stem = "common/profile_" + key + "_";
        // O sinal + da barra de macros usa as duas imagens na ordem inversa.
        return IconButton(title, stem + (key == "add1" ? "hot" : "normal"), click,
            stem + (key == "add1" ? "normal" : "hot"), stem + "down", stem + "disable");
    }

    static Image Marca(bool selected, int size = 12)
    {
        var mark = Pic(selected ? "Control/checked" : "Control/unchecked");
        mark.Width = mark.Height = size;
        return mark;
    }
    static Border Rule(IBrush? brush = null) => new()
    {
        Background = brush ?? Brush.Parse("#444")
    };
    Canvas Pane()
    {
        var panel = new Canvas
        {
            Width = 764,
            Height = 486,
            RenderTransform = new TranslateTransform(-1, 0),
            Background = Brushes.Transparent
        };
        Host.Children.Add(new Border { Child = panel, Background = Brushes.Black, BorderBrush = Brushes.Red, BorderThickness = new Thickness(1) });
        return panel;
    }

    // O seletor usa o desenho da fabricante e aceita o teclado.
    Button Drop(Canvas parent, string current, IEnumerable<string> entries, Action<int> selected, double x, double y, double width = 155, bool white = false, int height = 30, bool compact = false, int classicCount = 0)
    {
        string[] items = entries.ToArray();
        Grid g = Pair("Control/" + (white ? "combox_normal" : width >= 200 ? "comboxred1_normal" : "comboxred_normal"));
        g.Background = Coal;
        g.Width = width;
        g.Height = height;
        var text = Label(current);
        text.Foreground = white || width is 300 or 350 ? Brushes.White : Brush.Parse("#DADADA");
        text.Margin = new Thickness(white ? 7 : 5, 0, 30, 0);
        g.Children.Add(text);
        Button b = null!;
        b = Art(current, g, () =>
        {
            var pt = parent.TranslatePoint(new Point(x, y), Root) ?? new Point(250, 200);
            var choices = !LinuxTools && classicCount > 0 && Array.IndexOf(items, text.Text) < classicCount
                ? items[..classicCount] : items;
            MenuAt(pt.X, pt.Y, width, height, choices, text.Text ?? "", i =>
            {
                text.Text = items[i];
                AutomationProperties.SetName(b, items[i]);
                selected(i);
            }, b, white, compact);
        }, false);
        b.IsEnabled = items.Length > 0;
        if (!b.IsEnabled) b.Opacity = 1;
        return At(parent, b, x, y, width, height);
    }

    Control? lastMenu;
    void MenuAt(double x, double y, double width, double height, string[] entries, string current, Action<int> choose, Control? source = null, bool white = false, bool compact = false)
    {
        lastMenu = source;
        source?.Classes.Add("opened");
        bool centered = width is 300 or 350;
        int limit = white ? 300 : width == 155 ? 135 : 240;
        double h = Math.Min(limit, entries.Length * (compact ? 30 : 35) + (compact ? 0 : 4));
        double top = y + height + h > 640 && y >= h ? y - h : y + height;
        Choices.Children.Clear();
        Choices.IsVisible = true;
        var list = new ListBox
        {
            ItemsSource = entries,
            SelectedIndex = Array.IndexOf(entries, current),
            Background = Brushes.Black,
            BorderThickness = new Thickness(1),
            BorderBrush = Brush.Parse("#666666"),
            Padding = new Thickness(0)
        };
        list.Classes.Add("options");
        if (centered) list.Classes.Add("centered");
        if (white) list.Classes.Add("profiles");
        if (compact) list.Classes.Add("compact");
        ScrollViewer.SetHorizontalScrollBarVisibility(list, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        At(Choices, list, Math.Min(995 - width, x), Math.Clamp(top, 0, 640 - h), width, h);
        void Pick()
        {
            int i = list.SelectedIndex;
            if (i < 0)
                return;
            CloseMenu();
            Guard(() => choose(i));
        }

        list.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left &&
                FindParent<ListBoxItem>(e.Source as Visual) is { } item && item.IsSelected)
            {
                e.Handled = true;
                Pick();
            }
        };
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Pick();
            }
        };
        Dispatcher.UIThread.Post(() =>
        {
            if (list.Parent == null)
                return;
            list.Focus();
            if (list.SelectedIndex >= 0)
                list.ScrollIntoView(list.SelectedIndex);
        });
    }

    static T? FindParent<T>(Visual? v)
        where T : Visual
    {
        while (v != null)
        {
            if (v is T item)
                return item;
            v = Avalonia.VisualTree.VisualExtensions.GetVisualParent(v);
        }

        return null;
    }

    void CloseMenu()
    {
        Choices.IsVisible = false;
        Choices.Children.Clear();
        lastMenu?.Classes.Remove("opened");
        lastMenu?.Focus();
        lastMenu = null;
    }

    readonly DispatcherTimer timer = new()
    {
        Interval = TimeSpan.FromSeconds(3.2)
    };
    void Toast(string message)
    {
        NoticeText.Text = message;
        Notice.IsVisible = true;
        timer.Stop();
        timer.Start();
    }

    void Guard(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception e)
        {
            Toast(e.Message);
        }
    }

    Action? modalCleanup;
    Action? accept;
    Canvas Dialog(string title, int w, int h)
    {
        CloseMenu();
        EndDialog();
        Notice.IsVisible = false;
        var panel = new Canvas
        {
            Background = Brush.Parse("#161616")
        };
        At(panel, new Border { Background = Brush.Parse("#292929") }, 0, 0, w - 2, 42);
        var label = Put(panel, title, 16, 0, w - 70, 42, 15);
        label.FontWeight = FontWeight.SemiBold;
        At(panel, IconButton(T("Close", "Fechar"), "sysbtn/btn_close_normal", EndDialog,
            "sysbtn/btn_close_hot", "sysbtn/btn_close_down"), w - 32, 12, 17, 17);
        AbrirModal(new Border { Width = w, Height = h, BorderThickness = new Thickness(1), BorderBrush = Red, Child = panel });
        return panel;
    }

    void AbrirModal(Control content)
    {
        Modal.Children.Add(content);
        Modal.IsVisible = true;
        Sidebar.IsEnabled = ProfileUsb.IsEnabled = Top.IsEnabled = Host.IsEnabled = Offline.IsEnabled = false;
    }

    void EndDialog()
    {
        if (gravandoMouse) return;
        var cleanup = modalCleanup;
        modalCleanup = accept = null;
        cleanup?.Invoke();
        Modal.Children.Clear();
        Modal.IsVisible = false;
        Sidebar.IsEnabled = ProfileUsb.IsEnabled = Top.IsEnabled = Host.IsEnabled = Offline.IsEnabled = true;
    }

    void Prompt(string title, string? initial, Action<string> commit, int botoes = 0)
    {
        bool edit = initial != null;
        int h = edit ? 175 : 134;
        var panel = Dialog(title, 484, h);
        var input = Input(initial ?? "");
        if (edit)
        {
            At(panel, input, 18, 64, 445, 33);
            Dispatcher.UIThread.Post(() =>
            {
                input.Focus();
                input.SelectAll();
            });
        }

        accept = () => Guard(() =>
        {
            commit(input.Text?.Trim() ?? "");
            EndDialog();
            Draw();
            Save(botoes == 0 ? Parte.Nenhuma : Parte.Botoes, botoes);
        });
        At(panel, Btn(T("Cancel", "Cancelar"), EndDialog), 241, h - 55, 104, 32);
        At(panel, Btn("OK", accept), 357, h - 55, 105, 32);
    }

    CheckBox Check(string text, bool value, Action<bool> set)
    {
        var check = new CheckBox
        {
            Content = text,
            IsChecked = value,
            FontSize = 13,
            MinHeight = 0,
            Padding = new Thickness(7, 0, 0, 0)
        };
        check.IsCheckedChanged += (_, _) => set(check.IsChecked == true);
        return check;
    }
}

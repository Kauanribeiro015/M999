using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace M999.Telas;
public partial class Botoes : UserControl
{
    // Cada contorno segue um botão na foto inclinada de 447 x 260 pixels.
    private record Parte(Image Imagem, string Acao, Geometry Contorno);
    private readonly Parte[] partes;
    private Parte? sobCursor;
    private readonly MainWindow? main;
    public Botoes(MainWindow parent) : this()
    {
        main = parent;
        if (main.SelectedKey is int key)
        {
            main.DrawKey(Detalhes, key);
            Detalhes.IsVisible = true;
            Destacar(null);
        }
    }
    public Botoes()
    {
        InitializeComponent();
        partes = [new(Roda, "MB", Geometry.Parse("M139 151 Q142 117 177 87 L198 94 Q170 112 155 156 Z")), new(Avancar, "Forward", Geometry.Parse("M270 149 L302 108 L307 120 L276 158 Z")), new(Voltar, "Backward", Geometry.Parse("M303 105 L330 71 L337 80 L309 117 Z")), new(Esquerdo, "LB", Geometry.Parse("M132 197 L155 157 Q169 118 201 93 L189 87 Q210 58 232 40 Q270 54 297 82 L215 210 Q160 208 132 197 Z")), new(Direito, "RB", Geometry.Parse("M60 151 Q100 88 155 51 Q186 29 229 40 L187 87 L176 85 Q143 118 103 189 Q74 174 60 151 Z"))];
    }

    private Parte? ParteEm(Point ponto)
    {
        foreach (Parte parte in partes)
            if (parte.Contorno.FillContains(ponto))
                return parte;
        return null;
    }

    private void Destacar(Parte? destaque)
    {
        if (destaque == null && main?.SelectedKey is int key)
            destaque = partes.FirstOrDefault(parte => parte.Acao == Profile.MouseKeys[key]);
        foreach (Parte parte in partes)
            parte.Imagem.IsVisible = parte == destaque;
    }

    private void PassarCursor(object? sender, PointerEventArgs e)
    {
        Parte? atual = ParteEm(e.GetPosition(Mouse));
        if (atual == sobCursor) return;
        sobCursor = atual;
        ToolTip.SetTip(Mouse, atual == null ? null : main?.DicaBotao(Array.IndexOf(Profile.MouseKeys, atual.Acao)));
        Mouse.Cursor = atual is null ? Cursor.Default : Mao;
        Destacar(atual);
    }

    private static readonly Cursor Mao = new(StandardCursorType.Hand);
    private void SairDoMouse(object? sender, PointerEventArgs e)
    {
        sobCursor = null;
        Mouse.Cursor = Cursor.Default;
        ToolTip.SetTip(Mouse, null);
        Destacar(null);
    }
    private void EscolherBotao(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        if (e.GetPosition(this).Y >= 306 || main == null)
            return;
        main.StopPreview();
        Parte? atual = ParteEm(e.GetPosition(Mouse));
        if (atual == null) return;
        int key = Array.IndexOf(Profile.MouseKeys, atual.Acao);
        main.SelectedKey = key;
        main.DrawKey(Detalhes, key);
        Detalhes.IsVisible = true;
        Destacar(atual);
    }
}

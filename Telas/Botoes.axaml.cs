using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.Runtime.InteropServices;

namespace M999.Telas;
public partial class Botoes : UserControl
{
    // As duas máscaras de região do M999 coincidem pixel a pixel com o
    // canal alfa dos destaques. A roda e os laterais usam retângulos.
    private static readonly bool[,] esquerda = Mascara("left");
    private static readonly bool[,] direita = Mascara("right");

    private static bool[,] Mascara(string botao)
    {
        using var arquivo = AssetLoader.Open(new Uri($"avares://M999/Assets/ms/key_{botao}_down.png"));
        using var imagem = WriteableBitmap.Decode(arquivo);
        using var pixels = imagem.Lock();
        if (pixels.Format != PixelFormat.Bgra8888 && pixels.Format != PixelFormat.Rgba8888)
            throw new InvalidDataException("O destaque do botão precisa de um canal alfa de 8 bits.");
        var area = new bool[pixels.Size.Width, pixels.Size.Height];
        for (int y = 0; y < pixels.Size.Height; y++)
            for (int x = 0; x < pixels.Size.Width; x++)
                area[x, y] = Marshal.ReadByte(pixels.Address, y * pixels.RowBytes + 4 * x + 3) != 0;
        return area;
    }

    private record Parte(Image Imagem, string Acao, bool[,]? Mascara = null)
    {
        public bool Contem(Point ponto)
        {
            var x = ponto.X - Canvas.GetLeft(Imagem);
            var y = ponto.Y - Canvas.GetTop(Imagem);
            if (x < 0 || y < 0) return false;
            if (Mascara == null) return x < Imagem.Source!.Size.Width && y < Imagem.Source.Size.Height;
            return x < Mascara.GetLength(0) && y < Mascara.GetLength(1) && Mascara[(int)x, (int)y];
        }
    }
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
        // Ordem da frente para trás em mousedevice.xml, inclusive nas sobreposições.
        partes = [new(Esquerdo, "LB", esquerda), new(Direito, "RB", direita),
            new(Voltar, "Backward"), new(Avancar, "Forward"), new(Roda, "MB")];
    }

    private Parte? ParteEm(Point ponto)
    {
        foreach (Parte parte in partes)
            if (parte.Contem(ponto))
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

namespace M999;

// Somente as funções conhecidas da tabela do M999, em blocos de três bytes.
internal static class ComandosMouse
{
    private static readonly Dictionary<Binding, int> Codigos = new()
    {
        [new(Mode.Mouse, "LB")] = 0x100100,
        [new(Mode.Mouse, "RB")] = 0x100200,
        [new(Mode.Mouse, "MB")] = 0x100400,
        [new(Mode.Mouse, "Backward")] = 0x100800,
        [new(Mode.Mouse, "Forward")] = 0x101000,
        [new(Mode.Mouse, "Double Click")] = 0x143202, // dois cliques, intervalo de 50 ms
        [new(Mode.Dpi, "DPI +")] = 0x130100,
        [new(Mode.Dpi, "DPI -")] = 0x130200,
        [new(Mode.Dpi, "DPI Cycle")] = 0x130300,
        [new(Mode.Media, "Volume +")] = 0x30e900,
        [new(Mode.Media, "Volume -")] = 0x30ea00,
        [new(Mode.Media, "Mute")] = 0x30e200,
        [new(Mode.Media, "Play / Pause")] = 0x30cd00,
        [new(Mode.Media, "Previous")] = 0x30b600,
        [new(Mode.Media, "Next")] = 0x30b500
    };

    private static readonly Dictionary<string, int> Teclas = new()
    {
        ["Return"] = 40, ["Escape"] = 41, ["Back"] = 42, ["Tab"] = 43, ["Space"] = 44,
        ["Insert"] = 73, ["Home"] = 74, ["PageUp"] = 75, ["Delete"] = 76,
        ["End"] = 77, ["PageDown"] = 78, ["Right"] = 79, ["Left"] = 80, ["Down"] = 81, ["Up"] = 82
    };

    static ComandosMouse()
    {
        for (int i = 0; i < 26; i++) Teclas[((char)('A' + i)).ToString()] = i + 4;
        for (int i = 0; i < 10; i++) Teclas["D" + ((i + 1) % 10)] = i + 30;
        for (int i = 0; i < 12; i++) Teclas["F" + (i + 1)] = i + 58;
    }

    internal static bool Suporta(Binding b)
    {
        try { _ = Codificar(b); return true; }
        catch (InvalidDataException) { return false; }
    }

    internal static byte[] Codificar(Binding b)
    {
        if (Codigos.TryGetValue(b, out var c))
            return [(byte)(c >> 16), (byte)(c >> 8), (byte)c];
        if (b.Type == Mode.Keyboard)
        {
            string[] partes = b.Value.Split(" + ");
            int mod = 0;
            foreach (var nome in partes[..^1])
                mod |= nome switch { "Control" => 1, "Shift" => 2, "Alt" => 4, "Meta" => 8, _ => 256 };
            var tecla = partes[^1] switch { "Enter" => "Return", "Prior" => "PageUp", "Next" => "PageDown", _ => partes[^1] };
            if (mod < 16 && Teclas.TryGetValue(tecla, out int codigo))
                return [0x20, (byte)mod, (byte)codigo];
        }
        throw new InvalidDataException("Essa função de botão só está disponível no perfil local.");
    }

    internal static Binding? Decodificar(ReadOnlySpan<byte> bytes)
    {
        int codigo = bytes[0] << 16 | bytes[1] << 8 | bytes[2];
        if (bytes[0] != 0x20 || bytes[1] >= 16)
            return Codigos.FirstOrDefault(par => par.Value == codigo).Key;
        int uso = bytes[2];
        string? tecla = Teclas.FirstOrDefault(par => par.Value == uso).Key;
        if (tecla == null) return null;
        List<string> partes = [];
        if ((bytes[1] & 4) != 0) partes.Add("Alt");
        if ((bytes[1] & 1) != 0) partes.Add("Control");
        if ((bytes[1] & 2) != 0) partes.Add("Shift");
        if ((bytes[1] & 8) != 0) partes.Add("Meta");
        partes.Add(tecla);
        return new(Mode.Keyboard, string.Join(" + ", partes));
    }
}

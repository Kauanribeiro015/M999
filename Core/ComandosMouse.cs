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
        [new(Mode.SystemKey, "Power")] = 0x400100,
        [new(Mode.SystemKey, "Sleep")] = 0x400200,
        [new(Mode.SystemKey, "Wake Up")] = 0x400400,
        // A página Consumer usa o identificador HID em ordem little-endian após 0x30.
        [new(Mode.Media, "Open Player")] = 0x308301,
        [new(Mode.Media, "Stop")] = 0x30b700,
        [new(Mode.Media, "WWW Home")] = 0x302302,
        [new(Mode.Media, "WWW Refresh")] = 0x302702,
        [new(Mode.Media, "WWW Stop")] = 0x302602,
        [new(Mode.Media, "WWW Back")] = 0x302402,
        [new(Mode.Media, "WWW Forward")] = 0x302502,
        [new(Mode.Media, "WWW Favorites")] = 0x302a02,
        [new(Mode.Media, "WWW Search")] = 0x302102,
        [new(Mode.Media, "My Computer")] = 0x309401,
        [new(Mode.Media, "Calculator")] = 0x309201,
        [new(Mode.Media, "Email")] = 0x308a01,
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
        ["OemMinus"] = 45, ["OemPlus"] = 46, ["OemOpenBrackets"] = 47, ["OemCloseBrackets"] = 48,
        ["OemPipe"] = 49, ["OemSemicolon"] = 51, ["OemQuotes"] = 52, ["OemTilde"] = 53,
        ["OemComma"] = 54, ["OemPeriod"] = 55, ["OemQuestion"] = 56, ["CapsLock"] = 57,
        ["PrintScreen"] = 70, ["Scroll"] = 71, ["Pause"] = 72,
        ["NumLock"] = 83, ["Divide"] = 84, ["Multiply"] = 85, ["Subtract"] = 86, ["Add"] = 87,
        ["NumEnter"] = 88, ["Decimal"] = 99, ["OemBackslash"] = 100, ["Apps"] = 101,
        ["Insert"] = 73, ["Home"] = 74, ["PageUp"] = 75, ["Delete"] = 76,
        ["End"] = 77, ["PageDown"] = 78, ["Right"] = 79, ["Left"] = 80, ["Down"] = 81, ["Up"] = 82
    };

    static ComandosMouse()
    {
        for (int i = 0; i < 26; i++) Teclas[((char)('A' + i)).ToString()] = i + 4;
        for (int i = 0; i < 10; i++) Teclas["D" + ((i + 1) % 10)] = i + 30;
        for (int i = 0; i < 12; i++) Teclas["F" + (i + 1)] = i + 58;
        for (int i = 0; i < 10; i++) Teclas["NumPad" + ((i + 1) % 10)] = i + 89;
        // O menu Office usa Ctrl direito. O teclado padrão continua aceitando Ctrl esquerdo.
        foreach (string nome in Profile.OfficeKeys)
            Codigos.Add(new(Mode.Office, nome), 0x201000 | Teclas[nome.Split(" + ")[1]]);
    }

    internal static bool Tecla(string nome, out int uso) => Teclas.TryGetValue(nome switch
    {
        "Enter" => "Return", "Prior" => "PageUp", "Next" => "PageDown", "Capital" => "CapsLock",
        "Snapshot" => "PrintScreen", "Oem1" => "OemSemicolon", "Oem2" => "OemQuestion",
        "Oem3" => "OemTilde", "Oem4" => "OemOpenBrackets", "Oem5" => "OemPipe",
        "Oem6" => "OemCloseBrackets", "Oem7" => "OemQuotes", "Oem102" => "OemBackslash",
        _ => nome
    }, out uso);

    internal static string? NomeTecla(int uso) => Teclas.FirstOrDefault(par => par.Value == uso).Key;

    internal static bool Suporta(Binding b)
    {
        try { _ = Codificar(b); return true; }
        catch (InvalidDataException) { return false; }
    }

    internal static byte[] Codificar(Binding b)
    {
        if (Codigos.TryGetValue(b, out var c))
            return [(byte)(c >> 16), (byte)(c >> 8), (byte)c];
        if (b.Type == Mode.Fire && b.Value == "Fire" && b.Release == ReleaseMode.Regular &&
            b.Interval is >= 10 and <= 255 && b.Count is >= 1 and <= 255)
            return [0x14, (byte)b.Interval, (byte)b.Count];
        if (b.Type == Mode.Keyboard && b.Release == ReleaseMode.Regular && b.Interval == 0 && b.Count == 0)
        {
            string[] partes = b.Value.Split(" + ");
            int mod = 0;
            foreach (var nome in partes[..^1])
                mod |= nome switch { "Control" => 1, "Shift" => 2, "Alt" => 4, "Meta" => 8, _ => 256 };
            if (mod < 16 && Tecla(partes[^1], out int codigo))
                return [0x20, (byte)mod, (byte)codigo];
        }
        throw new InvalidDataException("Essa função de botão só está disponível no perfil local.");
    }

    internal static Binding? Decodificar(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != 3) return null;
        if (bytes[0] == 0x14 && bytes[1] >= 10 && bytes[2] > 0)
            return Binding.Fire(bytes[1], bytes[2]);
        int codigo = bytes[0] << 16 | bytes[1] << 8 | bytes[2];
        if (bytes[0] != 0x20 || bytes[1] >= 16)
            return Codigos.FirstOrDefault(par => par.Value == codigo).Key;
        int uso = bytes[2];
        string? tecla = NomeTecla(uso);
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

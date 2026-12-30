using System.Text.Json;
using System.Text.Json.Serialization;

namespace M999;
// Um único arquivo preserva juntos o perfil, as macros e suas referências.
public sealed class Store
{
    public const int MaxProfiles = 32, MaxMacros = 40, MaxSteps = 300;
    const int Limit = 2 * 1024 * 1024;
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        MaxDepth = 16,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters =
        {
            new JsonStringEnumConverter(allowIntegerValues: false)
        }
    };
    public Settings Data { get; private set; } = new();
    public string DirectoryPath { get; }
    public string FilePath => Path.Combine(DirectoryPath, "settings.json");
    public string? Warning { get; private set; }

    public static string ConfigHome
    {
        get
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            return Path.IsPathFullyQualified(xdg ?? "") ? xdg! : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        }
    }

    public Store(string? path = null)
    {
        DirectoryPath = path ?? Path.Combine(ConfigHome, "M999-Preview3");
        if (!File.Exists(FilePath))
            return;
        try
        {
            using var input = File.OpenRead(FilePath);
            var loaded = Read<Settings>(input, 64 * Limit);
            Valid(loaded.Version == 23 && loaded.Profiles is { Count: > 0 and <= MaxProfiles } && loaded.Current >= 0 && loaded.Current < loaded.Profiles.Count && loaded.Battery is >= 0 and <= 100 && Enum.IsDefined(loaded.Connection));
            var used = new List<string>();
            foreach (var p in loaded.Profiles!)
            {
                Validate(p);
                used.Add(Title(p.Name, used));
            }

            if (!loaded.RestoreProfile)
                loaded.Current = 0;
            loaded.ReligarBiblioteca();
            Data = loaded;
        }
        catch (Exception e)
        {
            try
            {
                var backup = "settings-" + Guid.NewGuid().ToString("N")[..8] + ".bak";
                File.Move(FilePath, Path.Combine(DirectoryPath, backup));
                Warning = "Configuração inválida. Original preservado em " + backup;
            }
            catch (Exception)
            {
                blocked = true;
                Warning = "Falha ao ler a configuração. Gravação bloqueada. " + e.Message;
            }
        }
    }

    readonly bool blocked;
    public void Save()
    {
        if (blocked)
            throw new IOException("A configuração original não pôde ser lida. Verifique as permissões.");
        AtomicText(FilePath, JsonSerializer.Serialize(Data, Options));
    }

    public static void AtomicText(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                if (OperatingSystem.IsLinux())
                    File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                fs.Write(System.Text.Encoding.UTF8.GetBytes(text));
                fs.Flush(true);
            }

            File.Move(tmp, path, true);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }

    public static string Title(string? title, IEnumerable<string> others)
    {
        var s = title?.Trim();
        if (string.IsNullOrEmpty(s) || s.Length > 24 || s.Any(char.IsControl) || s.IndexOfAny(['/', '\\']) != -1)
            throw new InvalidDataException("Use de 1 a 24 caracteres, sem barras.");
        if (others.Contains(s, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Esse nome já existe. Escolha outro.");
        return s;
    }

    public static string Unique(string name, IEnumerable<string> others)
    {
        var taken = new HashSet<string>(others, StringComparer.OrdinalIgnoreCase);
        string candidate = name;
        for (int i = 2; taken.Contains(candidate); i++)
        {
            var suffix = " (" + i + ")";
            candidate = name[..Math.Min(24 - suffix.Length, name.Length)] + suffix;
        }

        return candidate;
    }

    public void Add(Profile p, string name, bool selecionar = true)
    {
        if (Data.Profiles.Count >= MaxProfiles)
            throw new InvalidDataException("Limite de 32 perfis.");
        p.Name = Title(name, Data.Profiles.Select(q => q.Name));
        Data.IncluirBiblioteca(p);
        Validate(p);
        Data.Profiles.Add(p);
        if (selecionar) Data.Current = Data.Profiles.Count - 1;
    }

    public void Delete()
    {
        if (Data.Profiles.Count == 1)
            throw new InvalidDataException("Mantenha pelo menos um perfil.");
        Data.Profiles.RemoveAt(Data.Current);
        Data.Current = Math.Max(0, Data.Current - 1);
    }

    public static Profile Copy(Profile p) => JsonSerializer.Deserialize<Profile>(JsonSerializer.Serialize(p, Options), Options)!;
    record Package<T>(string Format, T Data);
    const string FormatoBanco = "M999-bank-0104-post-delay-1";

    public static byte[] Export<T>(T item)
        where T : class => Empacotar(item, item is Profile ? "M999-profile-2.3" : "M999-macro-2.3");

    internal static byte[] ExportarBanco(Profile perfil) => Empacotar(perfil, FormatoBanco);

    static byte[] Empacotar<T>(T item, string fmt)
        where T : class
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new Package<T>(fmt, item), Options);
        Valid(bytes.Length <= Limit);
        return bytes;
    }

    public static T Import<T>(Stream input)
        where T : class
    {
        return ImportarPacote<T>(Read<Package<T>>(input, Limit));
    }

    internal static Profile ImportarBanco(Stream input, out bool formatoAtual)
    {
        var pacote = Read<Package<Profile>>(input, Limit);
        formatoAtual = pacote.Format == FormatoBanco;
        return ImportarPacote(pacote);
    }

    // Apenas o seletor de arquivos aceita formatos externos. Cópias automáticas
    // e configurações continuam aceitando somente o pacote validado do projeto.
    internal static T ImportarArquivo<T>(Stream input, string nome) where T : class
    {
        using var documento = Read<JsonDocument>(input, Limit);
        var raiz = documento.RootElement;
        if (raiz.ValueKind != JsonValueKind.Object) throw new InvalidDataException("O arquivo não contém um objeto JSON.");
        if (raiz.TryGetProperty("Format", out _))
            return ImportarPacote(raiz.Deserialize<Package<T>>(Options) ?? throw new InvalidDataException("Pacote vazio."));
        if (typeof(T) == typeof(Profile)) return (T)(object)ArquivosWindows.Perfil(raiz);
        if (typeof(T) == typeof(Sequence)) return (T)(object)ArquivosWindows.Macro(raiz, nome);
        throw new InvalidDataException("Tipo de arquivo incompatível.");
    }

    static T ImportarPacote<T>(Package<T> pkg) where T : class
    {
        if (pkg.Data is Profile profile && pkg.Format is "M999-profile-2.3" or FormatoBanco)
            Validate(profile);
        else if (pkg.Data is Sequence macro && pkg.Format == "M999-macro-2.3")
            Validate(macro);
        else
            throw new InvalidDataException("Selecione um JSON exportado pelo M999 para este tipo de item.");
        return pkg.Data;
    }

    static T Read<T>(Stream input, int limit)
        where T : class
    {
        var buf = new byte[8192];
        using var temp = new MemoryStream();
        int n;
        while ((n = input.Read(buf)) > 0)
        {
            if (temp.Length + n > limit)
                throw new InvalidDataException("Arquivo muito grande.");
            temp.Write(buf, 0, n);
        }

        try
        {
            ReadOnlySpan<byte> json = temp.GetBuffer().AsSpan(0, (int)temp.Length);
            if (json.StartsWith(new byte[] { 0xef, 0xbb, 0xbf })) json = json[3..];
            return JsonSerializer.Deserialize<T>(json, Options) ?? throw new InvalidDataException("Arquivo vazio.");
        }
        catch (JsonException)
        {
            throw new InvalidDataException("JSON inválido ou incompatível com o M999.");
        }
    }

    static void Valid(bool ok)
    {
        if (!ok)
            throw new InvalidDataException("Dados inválidos ou incompatíveis com o M999.");
    }

    static bool TextOk(string? s, int max) => !string.IsNullOrWhiteSpace(s) && s.Length <= max && !s.Any(char.IsControl);
    public static void Validate(Sequence m)
    {
        ArgumentNullException.ThrowIfNull(m);
        Valid(Title(m.Name, []) == m.Name && m.Steps is { Count: <= MaxSteps });
        foreach (var step in m.Steps!)
        {
            Valid(step != null && Enum.IsDefined(step.Event) && step.Delay is >= 0 and <= 60000 && TextOk(step.Key, 32));
            if (step!.Event is >= Stroke.MoveLeft and <= Stroke.MoveDown)
                Valid(int.TryParse(step.Key, out int d) && d is >= 1 and <= 255);
        }
    }

    public static void Validate(Profile p)
    {
        ArgumentNullException.ThrowIfNull(p);
        Valid(Title(p.Name, []) == p.Name && p.Dpi is { Length: 5 } && p.Dpi.All(v => v is >= Profile.MinDpi and <= Profile.MaxDpi) && p.Enabled is { Length: 5 } && p.Active is >= 0 and < 5 && p.Enabled[p.Active] && Profile.Rates.Contains(p.Rate) && p.Sleep is { Length: 4 } && p.Sleep.All(Profile.SleepOptions.Contains) && Profile.DebounceOptions.Contains(p.Debounce) && Profile.Lights.Contains(p.Led) && p.Interval is >= 0 and <= 60000 && p.Pointer is >= 1 and <= 20 && p.Scroll is >= 1 and <= 12 && p.DoubleClick is >= 100 and <= 900 && p.Keys is { Length: 5 } && p.Macros is { Count: <= MaxMacros });
        List<string> names = [];
        foreach (var macro in p.Macros!)
        {
            Validate(macro);
            names.Add(Title(macro.Name, names));
        }

        foreach (var b in p.Keys!)
            Valid(b != null && b.Value != null &&
                (b.Type == Mode.Macro || b.Release == ReleaseMode.Regular) &&
                (b.Type == Mode.Fire || b.Interval == 0) &&
                (b.Type == Mode.Fire || b.Release == ReleaseMode.Counted ? b.Count is >= 1 and <= 255 : b.Count == 0) &&
                b.Type switch
            {
                Mode.Mouse => Profile.MouseKeys.Contains(b.Value),
                Mode.Media => Profile.MediaMenu.Contains(b.Value),
                Mode.SystemKey => Profile.SystemKeys.Contains(b.Value),
                Mode.Office => Profile.OfficeKeys.Contains(b.Value),
                // Este texto identifica um campo lido. Nunca é convertido em comando USB.
                Mode.Preserved => b.Value.Length == 6 && b.Value.All(char.IsAsciiHexDigit),
                Mode.Fire => b.Value == "Fire" && b.Interval is >= 1 and <= 255,
                Mode.Dpi => Profile.DpiKeys.Contains(b.Value),
                Mode.Macro => names.Contains(b.Value) && Enum.IsDefined(b.Release),
                Mode.Keyboard => TextOk(b.Value, Profile.MaxShortcut),
                Mode.Disabled => b.Value == "-",
                _ => false
            });
    }
}

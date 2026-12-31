namespace M999;
// As opções abaixo descrevem a simulação e os perfis locais. O USB tem um estado separado.
public enum Link
{
    Wireless,
    Usb,
    Bluetooth,
    Disconnected
}

public enum Mode
{
    Mouse,
    Keyboard,
    Media,
    Dpi,
    Macro,
    Disabled,
    Fire,
    SystemKey,
    Office,
    Preserved
}

public enum ReleaseMode { Regular, ReleaseStop, PressDown, ReleaseImmediately, Counted }

public enum Stroke
{
    Down,
    Up,
    Click,
    MoveLeft,
    MoveRight,
    MoveUp,
    MoveDown,
    Wait
}

public record Step(string Key, Stroke Event, int Delay);
public record Binding(Mode Type, string Value)
{
    // Omitir campos vazios mantém o JSON anterior para os atalhos comuns.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public ReleaseMode Release { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Count { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Interval { get; init; }

    public static Binding Fire(int interval, int count) => (interval, count) == (50, 2)
        ? new(Mode.Mouse, "Double Click")
        : new(Mode.Fire, "Fire") { Interval = interval, Count = count };
}
public sealed class Sequence
{
    public string Name { get; set; } = "Macro1";
    public List<Step> Steps { get; set; } = [];
    // As prévias guardavam o intervalo antes da ação. O gravador original
    // apresenta e grava a espera depois dela. Não reinterpretar perfis antigos.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool DelayAfter { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Shared { get; set; }
    internal bool MesmosEventos(Sequence outra) =>
        DelayAfter == outra.DelayAfter && Steps.SequenceEqual(outra.Steps);
}

public sealed class Profile
{
    public static readonly string[] MouseKeys = ["LB", "RB", "MB", "Forward", "Backward", "Double Click", "Scroll Up", "Scroll Down"];
    public static readonly string[] Media = ["Volume +", "Volume -", "Mute", "Play / Pause", "Previous", "Next"];
    // A lista visual segue a ordem do Windows. Os três bytes de cada opção ficam em ComandosMouse.
    public static readonly string[] MediaMenu = ["Open Player", "Play / Pause", "Stop", "Previous", "Next",
        "Volume -", "Volume +", "Mute", "WWW Home", "WWW Refresh", "WWW Stop", "WWW Back", "WWW Forward",
        "WWW Favorites", "WWW Search", "My Computer", "Calculator", "Email"];
    public static readonly string[] OfficeKeys = ["Control + O", "Control + N", "Control + Z", "Control + S",
        "Control + C", "Control + X", "Control + V", "Control + F", "Control + A",
        "Control + OemMinus", "Control + OemPlus"];
    public static readonly string[] SystemKeys = ["Power", "Sleep", "Wake Up"];
    public static readonly string[] DpiKeys = ["DPI Cycle", "DPI +", "DPI -"];
    public static readonly int[] Rates = [1000, 500, 250, 125];
    public static readonly int[] SleepOptions = [1, 2, 3, 5, 10, 15, 30];
    public static readonly string[] Lights = ["Breath", "Steady", "Off"];
    public static readonly int[] DebounceOptions = [6, 8, 12];
    public const int MinDpi = 100, MaxDpi = 45000, MaxShortcut = 64;
    public static int DpiEfetivo(int valor) => valor > 30000 && (valor & 1) != 0 ? valor + 1 : valor;
    public string Name { get; set; } = "Profile1";
    public int[] Dpi { get; set; } = [400, 800, 1600, 2400, 3200];
    public bool[] Enabled { get; set; } = [true, true, true, true, true ];
    public int Active { get; set; } = 1;
    public int Rate { get; set; } = 1000;
    public int[] Sleep { get; set; } = [3, 10, 3, 10];
    public int Debounce { get; set; } = 8;
    public string Led { get; set; } = "Breath";
    public Binding[] Keys { get; set; } = MouseKeys.Take(5).Select(k => new Binding(Mode.Mouse, k)).ToArray();
    public List<Sequence> Macros { get; set; } = [];
    public bool Fixed { get; set; }
    public int Interval { get; set; } = 50;
    public int Pointer { get; set; } = 10;
    public int Scroll { get; set; } = 3;
    public int DoubleClick { get; set; } = 500;
    public bool Precision { get; set; }
    public bool FullPage { get; set; }

    public void Enable(int index)
    {
        if (Enabled[index] && Enabled.Count(x => x) == 1)
            throw new InvalidDataException("Mantenha pelo menos um nível de DPI ativo.");
        Enabled[index] = !Enabled[index];
        if (!Enabled[Active])
            Active = Array.FindIndex(Enabled, b => b);
    }

    public void Cycle(int direction)
    {
        for (int i = 1; i <= 5; i++)
        {
            int next = (Active + 5 + direction * i) % 5;
            if (Enabled[next])
            {
                Active = next;
                break;
            }
        }
    }

    public void RenameMacro(Sequence item, string name)
    {
        string next = Store.Title(name, Macros.Where(m => m != item).Select(m => m.Name));
        for (int i = 0; i < Keys.Length; i++)
            if (Keys[i].Type == Mode.Macro && Keys[i].Value == item.Name)
                Keys[i] = Keys[i] with { Value = next };
        item.Name = next;
    }

    public void RemoveMacro(Sequence item)
    {
        for (int i = 0; i < Keys.Length; i++)
            if (Keys[i].Type == Mode.Macro && Keys[i].Value == item.Name)
                Keys[i] = new Binding(Mode.Mouse, MouseKeys[i]);
        Macros.Remove(item);
    }
}

public sealed partial class Settings
{
    public int Version { get; set; } = 23;
    public List<Profile> Profiles { get; set; } = [new()];
    public int Current { get; set; }
    public Link Connection { get; set; }
    public int Battery { get; set; } = 97;
    public bool Charging { get; set; }
    public bool Tray { get; set; } = true;
    public bool StartHidden { get; set; }
    // A autorização para enviar macros nunca é persistida com esta preferência.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AutoConnect { get; set; }
    // Apenas consultas no receptor da porta vinculada, sem ler ou aplicar perfis.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AutoBattery { get; set; }
    public bool RestoreProfile { get; set; } = true;
    public bool NotifyLow { get; set; } = true;
    public bool Portuguese { get; set; }
    public bool Real { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore]
    public Profile Selected => Profiles[Current];
}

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
    Disabled
}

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
public record Binding(Mode Type, string Value);
public sealed class Sequence
{
    public string Name { get; set; } = "Macro1";
    public List<Step> Steps { get; set; } = [];
}

public sealed class Profile
{
    public static readonly string[] MouseKeys = ["LB", "RB", "MB", "Forward", "Backward", "Double Click", "Scroll Up", "Scroll Down"];
    public static readonly string[] Media = ["Volume +", "Volume -", "Mute", "Play / Pause", "Previous", "Next"];
    public static readonly string[] DpiKeys = ["DPI Cycle", "DPI +", "DPI -"];
    public static readonly int[] Rates = [1000, 500, 250, 125];
    public static readonly int[] SleepOptions = [1, 2, 3, 5, 10, 15, 30];
    public static readonly string[] Lights = ["Breath", "Steady", "Off"];
    public static readonly int[] DebounceOptions = [6, 8, 12];
    public const int MinDpi = 100, MaxDpi = 45000;
    public const int MaxDpiGravavel = 42000; // Limite anterior do protocolo experimental.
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
    public bool Fixed { get; set; } = true;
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
            if (Keys[i] == new Binding(Mode.Macro, item.Name))
                Keys[i] = new Binding(Mode.Macro, next);
        item.Name = next;
    }

    public void RemoveMacro(Sequence item)
    {
        for (int i = 0; i < Keys.Length; i++)
            if (Keys[i] == new Binding(Mode.Macro, item.Name))
                Keys[i] = new Binding(Mode.Mouse, MouseKeys[i]);
        Macros.Remove(item);
    }
}

public sealed class Settings
{
    public int Version { get; set; } = 23;
    public List<Profile> Profiles { get; set; } = [new()];
    public int Current { get; set; }
    public Link Connection { get; set; }
    public int Battery { get; set; } = 97;
    public bool Charging { get; set; }
    public bool Tray { get; set; } = true;
    public bool StartHidden { get; set; }
    public bool RestoreProfile { get; set; } = true;
    public bool NotifyLow { get; set; } = true;
    public bool Portuguese { get; set; } = true;
    public bool Real { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore]
    public Profile Selected => Profiles[Current];
}

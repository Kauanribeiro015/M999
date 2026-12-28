using System.Globalization;
using System.Text.Json;

namespace M999;

internal static partial class ArquivosWindows
{
    const string Chip = "VS11M17A";
    static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true };
    // No arquivo, o código 0 corresponde a 125 Hz e o código 3 a 1000 Hz.
    static readonly int[] Taxas = [125, 250, 500, 1000];
    // A ordem da tabela do arquivo é a da tela, diferente da ordem no HID.
    static readonly int[] Padroes =
    [
        0x100100, 0x100200, 0x100400, 0x101000, 0x100800,
        0x130100, 0x130200, 0x130300, 0xa01b00, 0x169001, 0x147802
    ];

    static int Padrao(int i) => i < Padroes.Length ? Padroes[i] : 0xa00000;

    internal static int[] BotoesSemEquivalente(Profile p) =>
        Enumerable.Range(0, p.Keys.Length).Where(i => !ComandosMouse.Suporta(p.Keys[i])).ToArray();

    // Uma macro no perfil pode ser apenas um índice do banco de outro mouse.
    // Nunca reutilizar um índice nem copiar comandos desconhecidos para o Windows.
    static int Atribuicao(Profile p, int i, bool permitirPadroes)
    {
        if (i >= p.Keys.Length) return Padrao(i);
        if (permitirPadroes && !ComandosMouse.Suporta(p.Keys[i])) return Padrao(i);
        var bytes = ComandosMouse.Codificar(p.Keys[i]);
        return bytes[0] << 16 | bytes[1] << 8 | bytes[2];
    }

    internal static byte[] ExportarPerfil(Profile p, bool permitirPadroes = false)
    {
        Store.Validate(p);
        if (p.Sleep[0] > 15 || p.Sleep[2] > 15)
            throw new InvalidDataException("O primeiro tempo de suspensão vai até 15 minutos.");

        // O formato da Redragon tem seis posições, mas só as cinco primeiras
        // são editáveis. Com StageXY = 0, o sensor lê X e ignora o Y legado.
        int[] cores = [0xff0000, 0x0000ff, 0x00ff00, 0x00ffff, 0xff00cb, 0xff4000];
        int[] eixoY = [400, 800, 1600, 3200, 6400, 6400];
        var niveis = cores.Select((rgb, i) => new
        {
            StageActive = i == 5 || p.Enabled[i] ? 1 : 0,
            StageColorB = rgb & 255, StageColorG = (rgb >> 8) & 255, StageColorR = rgb >> 16,
            StageDPIX = i == 5 ? 519 : Profile.DpiEfetivo(p.Dpi[i]) - 10,
            StageDPIY = eixoY[i], StageIndex = 2, StageXY = 0
        });
        var teclas = Enumerable.Range(0, 57).Select(i => new
        {
            Assignment = Atribuicao(p, i, permitirPadroes), DefaultAssignment = Padrao(i)
        });

        // Estes campos e grafias vêm do formato de Mouse.json, inclusive os
        // identificadores legados. Eles não identificam a conexão USB do usuário.
        var mouse = new
        {
            AudioLightInfo = new Dictionary<string, int>
            {
                ["7ColorFlags"] = 1, ["AudioMode"] = 0, ["BkColorB"] = 0, ["BkColorG"] = 0,
                ["BkColorR"] = 0, ["ColorTypeFlags"] = 0, ["FgColorB"] = 255, ["FgColorG"] = 255, ["FgColorR"] = 255
            },
            CorrectInfo = (object?)null,
            DPIStages = new { StageActive = p.Active, StageCount = 0, StageDPIs = niveis },
            DeviceBasicInfo = new
            {
                DevciesChipmodel = Chip, DeviceNUMInfo = "eevision_A_ms_001_20180108_ak60",
                DeviceName = "mouse", DeviceType = "mouse", PID = 4103, SensorModel = 0, VID = 3141
            },
            KeyList = teclas,
            LightInfo = new
            {
                Blue = 0, CustomGroup = 0, Fx = 0, Green = 255, Light = 4, MultiColor = 255,
                OldLedmode = 0, Red = 0, SelectItem = 2, Speed = 2, ZZCCLedMode = 0
            },
            LightList = (object?)null,
            MacroInfo = (object?)null,
            ReportStages = new
            {
                Linear_Calibration = 0, Ripple = 0, SilentAltitude = 0,
                StageActive = Array.IndexOf(Taxas, p.Rate),
                ble_sleep1 = p.Sleep[0], ble_sleep2 = p.Sleep[1],
                device_sleep1 = p.Sleep[2], device_sleep2 = p.Sleep[3],
                key_debounce_time = Array.IndexOf(Profile.DebounceOptions, p.Debounce)
            },
            SystemStages = new
            {
                DoubleClickTime = 5, MouseSpeed = 6, PointerPrecision = 6, ScorllPage = 0, WheelScorlllinse = 6,
                Logoledmode = p.Led switch { "Steady" => 0, "Breath" => 1, "Off" => 2, _ => throw Erro() }
            }
        };
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            AppLink = false, AppName = "", AppPath = "", Device = new[] { mouse }, GameImagePath = "",
            SynchroLight = new
            {
                LightInfo = new { Blue = 0, Green = 0, Light = 3, MultiColor = false, Red = 255, SelectItem = 0, Speed = 2 },
                deviceinfo = Enumerable.Repeat(new { SynchroFlags = false }, 6)
            },
            game_mode = "", game_uuid = "",
            profileUUID = DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss_fff", CultureInfo.InvariantCulture),
            profilename = p.Name
        }, Opcoes);
    }
}

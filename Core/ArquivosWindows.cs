using System.Globalization;
using System.Text.Json;

namespace M999;

// Arquivos JSON em texto do aplicativo M999. Não seguimos caminhos, vínculos
// com programas ou referências a outros arquivos presentes no perfil.
internal static partial class ArquivosWindows
{
    static InvalidDataException Erro() => new("Formato de perfil ou macro do M999 incompatível.");

    static string Nome(JsonElement valor) =>
        valor.ValueKind == JsonValueKind.String ? Store.Title(valor.GetString(), []) : throw Erro();

    static JsonElement Campo(JsonElement objeto, string campo) =>
        objeto.ValueKind == JsonValueKind.Object && objeto.TryGetProperty(campo, out var valor) ? valor : throw Erro();

    static int Numero(JsonElement objeto, string campo, int max)
    {
        var valor = Campo(objeto, campo);
        if (valor.ValueKind is not (JsonValueKind.String or JsonValueKind.Number) ||
            !int.TryParse(valor.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n < 0 || n > max)
            throw Erro();
        return n;
    }

    internal static Profile Perfil(JsonElement raiz)
    {
        var devices = Campo(raiz, "Device");
        if (devices.ValueKind != JsonValueKind.Array || devices.GetArrayLength() != 1) throw Erro();
        var d = devices[0];
        var info = Campo(d, "DeviceBasicInfo");
        if (Campo(info, "DeviceType").ToString() != "mouse" || Campo(info, "DevciesChipmodel").ToString() != Chip)
            throw Erro();
        var dpi = Campo(d, "DPIStages");
        var niveis = Campo(dpi, "StageDPIs");
        var teclas = Campo(d, "KeyList");
        var taxa = Campo(d, "ReportStages");
        if (niveis.ValueKind != JsonValueKind.Array || niveis.GetArrayLength() < 5 ||
            teclas.ValueKind != JsonValueKind.Array || teclas.GetArrayLength() < 5) throw Erro();
        var p = new Profile
        {
            Name = Nome(Campo(raiz, "profilename")),
            Active = Numero(dpi, "StageActive", 4),
            Rate = Taxas[Numero(taxa, "StageActive", Taxas.Length - 1)],
            Debounce = Profile.DebounceOptions[Numero(taxa, "key_debounce_time", 2)],
            Sleep = [Numero(taxa, "ble_sleep1", 15), Numero(taxa, "ble_sleep2", 30),
                Numero(taxa, "device_sleep1", 15), Numero(taxa, "device_sleep2", 30)],
            Led = Numero(Campo(d, "SystemStages"), "Logoledmode", 4) switch
            {
                0 => "Steady", 1 => "Breath", 2 or 4 => "Off", _ => throw Erro()
            }
        };
        for (int i = 0; i < 5; i++)
        {
            if (Numero(niveis[i], "StageXY", 1) != 0 || Numero(teclas[i], "DefaultAssignment", 0xffffff) != Padroes[i])
                throw Erro();
            p.Enabled[i] = Numero(niveis[i], "StageActive", 1) == 1;
            p.Dpi[i] = Profile.DpiEfetivo(Numero(niveis[i], "StageDPIX", Profile.MaxDpi - 10) + 10);
            int codigo = Numero(teclas[i], "Assignment", 0xffffff);
            byte[] dados = [(byte)(codigo >> 16), (byte)(codigo >> 8), (byte)codigo];
            // Um índice do Windows não contém os eventos da macro correspondente.
            p.Keys[i] = ComandosMouse.Decodificar(dados) ?? new Binding(Mode.Preserved, Convert.ToHexString(dados));
        }
        Store.Validate(p);
        return p;
    }

    const string IdOriginal = "yyyy_MM_dd_HH_mm_ss_fff";

    internal static Sequence Macro(JsonElement raiz, string arquivo)
    {
        var lista = Campo(raiz, "Events");
        if (lista.ValueKind != JsonValueKind.Array || lista.GetArrayLength() is < 1 or > Store.MaxSteps) throw Erro();
        var nome = raiz.TryGetProperty("MacroName", out var n) ? Nome(n) : Store.Title(Path.GetFileNameWithoutExtension(arquivo), []);
        // O M999 original grava o horário como identificador. A Preview 6
        // usava UUID e esperas anteriores, inclusive nos .mac já distribuídos.
        bool depois = raiz.TryGetProperty("Guid", out var id) && id.ValueKind == JsonValueKind.String &&
            DateTime.TryParseExact(id.GetString(), IdOriginal, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        var m = new Sequence { Name = nome, DelayAfter = depois };
        foreach (var item in lista.EnumerateArray())
        {
            int tipo = Numero(item, "Type", 127), valor = Numero(item, "Button", 255);
            int espera = Numero(item, "Delay", 65535);
            bool down = Campo(item, "Action").ToString() switch { "down" => true, "up" => false, _ => throw Erro() };
            if (!depois && espera > 60000)
            {
                m.Steps.Add(new Step("Wait", Stroke.Wait, 60000));
                espera -= 60000;
            }
            int restante = depois ? Math.Max(0, espera - 60000) : 0;
            espera -= restante;
            if (tipo is 4 or 5)
            {
                var caminho = tipo == 4 ? down ? Stroke.MoveLeft : Stroke.MoveRight
                    : down ? Stroke.MoveUp : Stroke.MoveDown;
                m.Steps.Add(new Step(valor.ToString(CultureInfo.InvariantCulture), caminho, espera));
            }
            else
                m.Steps.Add(new Step(MacrosMouse.NomeBotao(tipo, valor), down ? Stroke.Down : Stroke.Up, espera));
            if (restante > 0) m.Steps.Add(new Step("Wait", Stroke.Wait, restante));
        }
        Store.Validate(m);
        return m;
    }

    internal static byte[] ExportarMacro(Sequence macro)
    {
        var bytes = MacrosMouse.CodificarEventos(macro);
        var eventos = new List<object>();
        for (int pos = 0; pos < bytes.Length; pos += 4)
            eventos.Add(new
            {
                Action = (bytes[pos + 2] & 0x80) != 0 ? "down" : "up",
                Button = (int)bytes[pos + 3],
                Delay = (bytes[pos] + 256 * bytes[pos + 1]).ToString(CultureInfo.InvariantCulture),
                Type = bytes[pos + 2] & 0x7f
            });
        string id = macro.DelayAfter ? DateTime.Now.ToString(IdOriginal, CultureInfo.InvariantCulture) : Guid.NewGuid().ToString("D");
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            Events = eventos, Guid = id, MacroName = macro.Name, Version = 64
        }, Opcoes);
    }
}

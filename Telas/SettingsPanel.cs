using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace M999;
public partial class MainWindow
{
    void DrawOffline()
    {
        var stack = new StackPanel
        {
            Spacing = 23,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        string titulo = T("Device not detected", "Dispositivo não detectado");
        string ajuda = T("Simulation • Select a connection to continue.", "Simulação • Selecione uma conexão para continuar.");
        string acao = T("Connect", "Conectar");
        Action executar = ShowSettings;
        if (Data.Real)
        {
            bool confirmar = Usb.Estado is EstadoUsb.AConfirmar or EstadoUsb.Varios;
            titulo = Usb.Estado switch
            {
                EstadoUsb.Indisponivel => T("USB unavailable", "USB indisponível"),
                EstadoUsb.Buscando => T("Looking for the King Ultra M999", "Procurando o King Ultra M999"),
                EstadoUsb.AConfirmar or EstadoUsb.Varios => T("Confirm the M999 Ultra", "Confirme o M999 Ultra"),
                _ => T("King Ultra M999 not detected", "King Ultra M999 não detectado")};
            ajuda = confirmar ? T("Press F8 to identify the receiver.", "Pressione F8 para identificar o receptor.") : T("Connect the USB receiver or the mouse with a data cable.", "Conecte o receptor USB ou o mouse com um cabo de dados.");
            acao = confirmar ? T("USB diagnostics", "Diagnóstico USB") : T("Simulate M999", "Simular M999");
            executar = confirmar ? AbrirDiagnostico : SimularAgora;
        }

        stack.Children.Add(Label(titulo, 30, true));
        stack.Children.Add(Label(ajuda, 18, true));
        var connect = Btn(acao, executar);
        connect.Classes.Add("linux");
        connect.Width = 150;
        connect.Height = 34;
        connect.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(connect);
        Offline.Children.Add(stack);
    }

    internal void ShowAbout()
    {
        if (ocupadoPerfil || Modal.IsVisible || Choices.IsVisible) return;
        StopInteractions();
        Notice.IsVisible = false;
        var content = new Canvas { Background = Brushes.Black };
        AbrirModal(new Border
        {
            Width = 472, Height = 292, BorderThickness = new Thickness(1), BorderBrush = Brushes.Red,
            Child = content
        });
        At(content, new Border { BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#3A3A3A") },
            0, 0, 470, 290);
        var cor = Brush.Parse("#BBBBBB");
        Put(content, T("About", "Sobre"), 12, 14, 400, 30, 15).Foreground = cor;
        At(content, IconButton(T("Close", "Fechar"), "sysbtn/btn_close_normal", EndDialog,
            "sysbtn/btn_close_hot", "sysbtn/btn_close_down"), 434, 14, 20, 20);
        At(content, Pic("main/logo"), 101, 65, 268, 80);
        Put(content, "M999 Ultra   •   " + Program.Edicao, 1, 167, 468, 24, 14, true).Foreground = cor;
        Put(content, T("Independent application for Linux", "Aplicativo independente para Linux"),
            1, 208, 468, 24, 13, true).Foreground = cor;
        Put(content, "Redragon King Ultra M999", 1, 238, 468, 24, 13, true).Foreground = cor;
    }

    // A engrenagem do M999 mostra as versões. A revisão USB não é uma
    // consulta de firmware e não informa se há atualizações disponíveis.
    void ShowVersions()
    {
        if (ocupadoPerfil || Modal.IsVisible || Choices.IsVisible) return;
        StopInteractions();
        Notice.IsVisible = false;
        var content = new Canvas { Background = Brushes.Black };
        var frame = new Border
        {
            Width = 630, Height = 500, BorderThickness = new Thickness(2),
            BorderBrush = Brushes.Red, Background = Brushes.Black, Child = content,
            Margin = new Thickness(340, 60, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };
        var fundo = Modal.Background;
        Root.Classes.Add("versions");
        Modal.Background = Brushes.Transparent;
        AbrirModal(frame);
        At(content, IconButton(T("Close", "Fechar"), "sysbtn/btn_close_normal", EndDialog,
            "sysbtn/btn_close_hot", "sysbtn/btn_close_down"), 594, 14, 20, 20);
        Put(content, T("Settings", "Configurações"), 21, 12, 460, 30, 16);
        Put(content, "Software/Hardware", 21, 42, 420, 23, 14);
        At(content, new Border { BorderBrush = Brushes.Red, BorderThickness = new Thickness(1) }, 21, 65, 570, 40);
        Put(content, T("Name", "Nome"), 46, 65, 140, 40, 14);
        Put(content, T("Version Information", "Versão"), 217, 65, 215, 40, 14);
        Put(content, T("Update Status", "Atualizações"), 432, 65, 158, 40, 14);
        TextBlock Cell(string text, int x, int y, int w)
        {
            var cell = Put(content, text, x, y, w, 50, 14);
            cell.Foreground = Brush.Parse("#B8B8B8");
            return cell;
        }
        Cell(LinuxTools ? T("USB revision", "Revisão USB") : "M999 Ultra", 51, 105, 165);
        var revision = Cell("", 256, 105, 153);
        Cell(LinuxTools ? "M999 Linux" : "Software", 51, 155, 165);
        Cell(Program.Edicao, 237, 155, 190);
        foreach (int y in new[] { 105, 155 })
        {
            Cell(LinuxTools ? T("Not checked", "Sem consulta") : "—", 432, y, 154);
            At(content, Rule(Brushes.Red), 21, y + 49, 570, 1);
        }
        void Refresh()
        {
            var version = Data.Real ? Usb.Ativo?.RevisaoUsb : null;
            revision.Text = string.IsNullOrWhiteSpace(version) ? "—" : LinuxTools ? version : $"USB {version}";
        }
        Refresh();
        atualizarPreferencias = Refresh;
        modalCleanup = () =>
        {
            Root.Classes.Remove("versions");
            Modal.Background = fundo;
            atualizarPreferencias = null;
        };
        if (!LinuxTools)
        {
            // Trocar o idioma não exige abrir as opções de USB ou do sistema.
            Put(content, T("Language", "Idioma"), 21, 442, 105, 30);
            Drop(content, Data.Portuguese ? "Português (Brasil)" : "English", Idiomas, i =>
            {
                if (Data.Portuguese == (i == 1)) return;
                Data.Portuguese = i == 1;
                EndDialog();
                Draw();
                Save();
                ShowVersions();
            }, 132, 442, 200);
            At(content, Btn("OK", EndDialog), 471, 440, 120, 34);
            return;
        }
        At(content, Btn(T("USB diagnostics", "Diagnóstico USB"), () =>
        {
            EndDialog();
            AbrirDiagnostico();
        }), 21, 440, 280, 34);
        At(content, Btn(T("Language and connection", "Idioma e conexão"), () =>
        {
            EndDialog();
            ShowSettings();
        }), 321, 440, 270, 34);
    }

    static readonly string[] Idiomas = ["English", "Português (Brasil)"];

    internal void ShowSettings()
    {
        if (!LinuxTools)
        {
            ShowVersions();
            return;
        }
        if (ocupadoPerfil) return;
        if (Modal.IsVisible || Choices.IsVisible)
            return;
        StopInteractions();
        var dialog = Dialog(T("Settings", "Configurações") + "   •   M999   " + Program.Edicao, 630, 506);
        var d = Data;
        int lang = d.Portuguese ? 1 : 0;
        Put(dialog, T("Language", "Idioma"), 25, 61, 224, 30, 14);
        Drop(dialog, Idiomas[lang], Idiomas, n => lang = n, 265, 61, 334);
        At(dialog, Rule(), 24, 109, 576, 1);
        var title = Put(dialog, T("Connection mode", "Modo de conexão"), 25, 119, 390, 28, 15);
        title.FontWeight = FontWeight.SemiBold;
        var link = d.Connection;
        bool real = d.Real;
        string sim = T("Simulation", "Simulação") + " • ";
        string[] labels = [sim + "2.4 GHz", sim + "USB", sim + "Bluetooth", sim + T("Disconnected", "Desconectado"), "Real • M999 Ultra (USB)"];
        Put(dialog, T("Connection", "Conexão"), 25, 158, 220, 30);
        bool charging = d.Charging;
        Put(dialog, T("Battery (%)", "Bateria (%)"), 25, 202, 210, 30);
        var battery = At(dialog, Input(d.Battery.ToString(), 3, true), 265, 202, 86, 30);
        var chargeBox = At(dialog, Check(T("Charging", "Carregando"), charging, v => charging = v), 375, 201, 222, 32);
        var valorReal = Put(dialog, "", 265, 202, 330, 30, 13.5);
        var tip = Put(dialog, "", 25, 240, 570, 28, 12.5);
        tip.Foreground = Brush.Parse("#BDBDBD");
        void AtualizarModo()
        {
            battery.IsEnabled = battery.IsVisible = chargeBox.IsEnabled = chargeBox.IsVisible = !real;
            valorReal.IsVisible = real;
            var alvo = Usb.Ativo;
            valorReal.Text = alvo != null ? MonitorUsb.Carga(alvo, d.Portuguese)
                : !d.Real ? T("Available after confirming", "Consulta após clicar em OK") : T("Not reported", "Não informada");
            tip.Text = real ? T("Click the battery for F7. Review changes before applying them.", "F7 consulta a bateria. Confira as alterações antes de aplicar.") : T("Simulation only. No commands are sent to the device.", "Apenas simulação. Nenhum comando é enviado ao mouse.");
        }

        Drop(dialog, labels[real ? 4 : (int)link], labels, n =>
        {
            real = n == 4;
            if (!real)
                link = (Link)n;
            AtualizarModo();
        }, 265, 158, 334);
        atualizarPreferencias = AtualizarModo;
        modalCleanup = () => atualizarPreferencias = null;
        AtualizarModo();
        At(dialog, Rule(), 24, 276, 576, 1);
        bool auto = File.Exists(Desktop.AutoPath), start = d.StartHidden, tray = d.Tray, alerts = d.NotifyLow, restore = d.RestoreProfile;
        bool vincular = d.AutoConnect;
        Put(dialog, "Linux", 25, 284, 275, 24, 14).FontWeight = FontWeight.SemiBold;
        At(dialog, Check(T("Start at login", "Iniciar com o sistema"), auto, b => auto = b), 24, 310, 275, 32);
        At(dialog, Check(T("Start minimized", "Iniciar minimizado"), start, b => start = b), 329, 310, 267, 32);
        At(dialog, Check(T("Minimize to system tray", "Minimizar para a bandeja"), tray, b => tray = b), 24, 348, 297, 32);
        At(dialog, Check(T("Restore last profile", "Restaurar último perfil"), restore, b => restore = b), 329, 348, 268, 32);
        At(dialog, Check(T("Low battery alerts (15%)", "Avisar com bateria baixa (15%)"), alerts, b => alerts = b), 24, 386, 326, 32);
        var iniciar = Check(T("Auto-save on connection", "Ativar gravação ao conectar"),
            vincular, valor => vincular = valor);
        iniciar.Name = "AutoConnect";
        iniciar.IsEnabled = vincular || Usb.Visiveis.Any(sessao.Reconhece);
        ToolTip.SetTip(iniciar, T("Requires the M999 udev rule for this port. Reads the mouse first. No macro transfers.",
            "Requer a regra do M999 para esta porta. Lê o mouse primeiro e mantém o envio de macros desligado."));
        At(dialog, iniciar, 329, 386, 267, 32);
        At(dialog, Rule(), 24, 429, 576, 1);
        accept = () => Guard(() =>
        {
            int percent = d.Battery;
            if (!real && (!int.TryParse(battery.Text, out percent) || percent is < 0 or > 100))
                throw new InvalidDataException(T("Enter a percentage between 0 and 100.", "Informe uma porcentagem de 0 a 100."));
            if (auto || File.Exists(Desktop.AutoPath))
                Desktop.Autostart(auto, Desktop.AutoPath, Desktop.AppPath);
            d.Portuguese = lang == 1;
            d.Real = real;
            if (!real)
            {
                d.Battery = percent;
                d.Connection = link;
                d.Charging = charging;
            }

            d.Tray = tray;
            d.StartHidden = start;
            d.NotifyLow = alerts;
            d.RestoreProfile = restore;
            if (vincular != d.AutoConnect)
            {
                d.AutoConnect = vincular;
                if (!vincular && iniciouPelaPorta) PararAutomatico();
                conexaoAtendida = null;
            }
            EndDialog();
            SincronizarModo();
            Draw();
            Save();
            if (!real && alerts && percent <= 15 && !charging && !fullscreenStatus)
            {
                Toast(T("Low battery • Simulation", "Bateria baixa • Simulação") + "   " + percent + "%");
                Desktop.NotifyBattery(percent);
            }
        });
        At(dialog, Btn(T("USB diagnostics", "Diagnóstico USB"), AbrirDiagnostico), 25, 449, 195, 33);
        At(dialog, Btn(T("Cancel", "Cancelar"), EndDialog), 346, 449, 117, 33);
        At(dialog, Btn("OK", accept), 481, 449, 117, 33);
    }
}

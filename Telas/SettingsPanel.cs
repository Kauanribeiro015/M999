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
            ajuda = confirmar ? T("Check the USB port before confirming your device.", "Confira a porta USB no diagnóstico antes de confirmar o dispositivo.") : T("Connect the USB receiver or the mouse with a data cable.", "Conecte o receptor USB ou o mouse com um cabo de dados.");
            acao = confirmar ? T("USB diagnostics", "Diagnóstico USB") : T("Simulate M999", "Simular M999");
            executar = confirmar ? AbrirDiagnostico : SimularAgora;
        }

        stack.Children.Add(Label(titulo, 30, true));
        stack.Children.Add(Label(ajuda, 18, true));
        var connect = Btn(acao, executar);
        connect.Width = 150;
        connect.Height = 34;
        connect.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(connect);
        Offline.Children.Add(stack);
    }

    internal void ShowSettings()
    {
        if (ocupadoPerfil) return;
        if (Modal.IsVisible || Choices.IsVisible)
            return;
        StopInteractions();
        var dialog = Dialog(T("Settings", "Configurações") + "   •   M999   3.0 Preview 3", 630, 506);
        var d = Data;
        int lang = d.Portuguese ? 1 : 0;
        string[] languages = ["English", "Português (Brasil)"];
        Put(dialog, T("Language", "Idioma"), 25, 61, 224, 30, 14);
        Drop(dialog, languages[lang], languages, n => lang = n, 265, 61, 334);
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
        Put(dialog, "Linux", 25, 284, 275, 24, 14).FontWeight = FontWeight.SemiBold;
        At(dialog, Check(T("Start at login", "Iniciar com o sistema"), auto, b => auto = b), 24, 310, 275, 32);
        At(dialog, Check(T("Start minimized", "Iniciar minimizado"), start, b => start = b), 329, 310, 267, 32);
        At(dialog, Check(T("Minimize to system tray", "Minimizar para a bandeja"), tray, b => tray = b), 24, 348, 297, 32);
        At(dialog, Check(T("Restore last profile", "Restaurar último perfil"), restore, b => restore = b), 329, 348, 268, 32);
        At(dialog, Check(T("Low battery alerts (15%)", "Avisar com bateria baixa (15%)"), alerts, b => alerts = b), 24, 386, 326, 32);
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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace M999;
// A bateria e os ajustes são operações independentes, sempre iniciadas pelo usuário.
public partial class MainWindow
{
    private readonly SessaoUsb sessao;
    private bool observando;
    private UsbWindow? diagnostico;
    private Action? atualizarPreferencias;
    private string? ultimaLeitura;
    private string? avisoCarga;
    private MonitorUsb Usb => sessao.Monitor;
    // O perfil pode ser editado antes da confirmação. A bateria continua sem valor.
    private DispositivoUsb? ReceptorPendente => Usb.Visiveis is [var d] && HidLinux.ReceptorApto(d)
        && !Usb.Marcado(d) ? d : null;
    private bool SemConexao => Data.Real ? Usb.Ativo == null && ReceptorPendente == null
        : Data.Connection == Link.Disconnected;
    private DispositivoUsb? confirmandoReceptor;
    private bool consultandoBateria, f7Pressionado;

    public string EstadoBandeja
    {
        get
        {
            if (!Data.Real)
                return T("Simulation", "Simulação") + " • " + (Data.Connection == Link.Disconnected ? T("Disconnected", "Desconectado") : Data.Battery + "%");
            if (Usb.Ativo is { } d)
            {
                var origem = Identificacao.Receptor(d) ? T("USB receiver", "Receptor USB") : "USB";
                string carga = d.Percentual.HasValue ? MonitorUsb.Carga(d, Data.Portuguese)
                    : T("Battery unknown", "Carga indisponível");
                return $"{origem} • {carga}";
            }

            return Usb.Estado switch
            {
                EstadoUsb.Indisponivel => T("USB unavailable", "USB indisponível"),
                EstadoUsb.Buscando => T("Checking USB", "Consultando USB"),
                EstadoUsb.AConfirmar or EstadoUsb.Varios => T("Confirm USB", "Confirmar USB"),
                _ => T("Not detected", "Não detectado")};
        }
    }

    internal void AbrirDiagnostico()
    {
        if (ocupadoPerfil) return;
        if (diagnostico != null)
        {
            diagnostico.Activate();
            return;
        }

        diagnostico = new UsbWindow(sessao);
        diagnostico.Closed += (_, _) => diagnostico = null;
        _ = diagnostico.ShowDialog(this);
    }

    private void SincronizarModo()
    {
        if (Data.Real == observando)
            return;
        observando = Data.Real;
        ultimaLeitura = null;
        perfilLido = null;
        avisoCarga = null;
        if (observando)
            sessao.Acompanhar(AtualizarUsb);
        else
            sessao.Sair(AtualizarUsb);
    }

    private void SimularAgora()
    {
        Data.Real = false;
        if (Data.Connection == Link.Disconnected)
            Data.Connection = Link.Wireless;
        SincronizarModo();
        Draw();
        Save();
        Toast(T("Simulation • Local profiles only", "Simulação • Ajustes salvos apenas no computador"));
    }

    // Atualizar só a faixa superior preserva uma edição em andamento nas quatro abas.
    private void AtualizarUsb()
    {
        if (!Data.Real)
            return;
        if (perfilLido != null && (!Usb.Marcado(perfilLido.Alvo) || !HidLinux.MesmoReceptor(perfilLido.Alvo, Usb.Visiveis)))
            perfilLido = null;
        if (confirmandoReceptor is { } anterior && !HidLinux.MesmoReceptor(anterior, Usb.Visiveis))
        {
            EndDialog();
            Toast(T("USB connection changed. Please confirm again.", "A conexão USB mudou. Confirme o receptor novamente."));
        }
        var d = Usb.Ativo;
        var estado = Usb.Estado;
        string chave = (d ?? ReceptorPendente) is { } alvo ? MonitorUsb.Chave(alvo) : "";
        string marca = $"{estado}/{chave}/{d?.Percentual}/{d?.Carregando}/{d?.BateriaReceptor?.Hora:O}/{Data.NotifyLow}/{Usb.Visiveis.Count}";
        if (ultimaLeitura == marca)
            return;
        bool antes = fullscreenStatus;
        ultimaLeitura = marca;
        fullscreenStatus = SemConexao;
        if (fullscreenStatus && !antes && !Modal.IsVisible)
        {
            CloseMenu();
            StopInteractions();
        }

        Top.Children.Clear();
        DrawTop();
        Sidebar.IsVisible = Host.IsVisible = !fullscreenStatus;
        Offline.IsVisible = fullscreenStatus;
        Offline.Children.Clear();
        if (fullscreenStatus)
            DrawOffline();
        atualizarPreferencias?.Invoke();
        StateSaved?.Invoke();
        if (d?.Percentual is int n && n <= 15 && d.Carregando != true && Data.NotifyLow)
        {
            if (avisoCarga == chave)
                return;
            avisoCarga = chave;
            Toast(T("Low battery • USB", "Bateria baixa • USB") + "   " + n + "%");
            Desktop.NotifyBattery(n, true);
        }
        else
            avisoCarga = null;
    }

    private void AcionarBateria()
    {
        if (!Data.Real || !observando || consultandoBateria || diagnostico != null ||
            Modal.IsVisible || Choices.IsVisible || recording)
            return;
        if (ReceptorPendente is { } candidato)
        {
            ConfirmarReceptor(candidato);
            return;
        }
        if (Usb.Ativo is { } ativo && HidLinux.ReceptorApto(ativo) && Usb.Marcado(ativo))
            _ = ConsultarPeloTopoAsync(ativo);
        else
            AbrirDiagnostico();
    }

    private void ConfirmarReceptor(DispositivoUsb alvo, bool? comparar = null)
    {
        var painel = Dialog(comparar == null ? T("M999 Ultra battery", "Bateria do M999 Ultra")
            : T("M999 Ultra settings", "Ajustes do M999 Ultra"), 480, 202);
        confirmandoReceptor = alvo;
        modalCleanup = () => confirmandoReceptor = null;
        Put(painel, $"Telink 2,4 GHz    •    {alvo.VidPid}    •    USB {alvo.Porta}", 20, 52, 440, 24, 14);
        Put(painel, comparar != null ? T("Read settings without changing the mouse.",
            "Esta consulta só lê os ajustes do mouse.") : T("Confirm this receiver to request one battery reading.",
            "Confirme o receptor para consultar a bateria uma vez."), 20, 77, 440, 23, 13);
        var consultar = Btn(comparar != null ? T("Read mouse", "Ler do mouse") : T("Check battery", "Consultar"), () =>
        {
            EndDialog();
            // O mouse pode ter sido desconectado com a confirmação ainda aberta.
            if (!HidLinux.MesmoReceptor(alvo, Usb.Visiveis))
            {
                Toast(T("USB connection changed.", "A conexão USB mudou. Confirme novamente."));
                return;
            }
            sessao.Confirmar(MonitorUsb.Chave(alvo), true);
            if (!Usb.Marcado(alvo)) return;
            if (comparar is bool revisar) _ = LerAjustesAsync(alvo, revisar);
            else _ = ConsultarPeloTopoAsync(alvo);
        });
        consultar.IsEnabled = false;
        At(painel, Check(T("This USB receiver belongs to my M999 Ultra", "Este USB é do meu M999 Ultra"),
            false, marcado => consultar.IsEnabled = marcado), 20, 106, 438, 30);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 209, 151, 114, 32);
        At(painel, consultar, 335, 151, 123, 32);
    }

    private async Task ConsultarPeloTopoAsync(DispositivoUsb alvo)
    {
        consultandoBateria = true;
        try
        {
            string resultado = await sessao.ConsultarBateriaAsync(alvo, CancellationToken.None);
            if (observando && Usb.Marcado(alvo) && Usb.Ativo?.BateriaReceptor == null)
                Toast(resultado);
        }
        finally
        {
            consultandoBateria = false;
        }
    }

    private void IndicadorReal()
    {
        var ativo = Usb.Ativo;
        if ((ativo ?? ReceptorPendente) is not { } d)
            return;
        bool receptor = Identificacao.Receptor(d);
        var tela = new Canvas
        {
            Width = 162,
            Height = 30,
            Background = Brushes.Transparent
        };
        if (receptor)
            At(tela, Pic("power/wuxian_logo"), 5, 3, 33, 24);
        else
            Put(tela, "USB", 1, 2, 40, 27, 13, true);
        int? n = ativo?.Percentual;
        bool baixo = n is <= 15 && d.Carregando != true;
        if (n.HasValue)
        {
            double largura = Math.Round(52 * n.Value / 100d);
            At(tela, Rule(baixo ? Red : Brushes.White), 99 - largura, 7, largura, 16);
        }
        else
            Put(tela, "?", 45, 0, 54, 30, 13, true);
        At(tela, Pic(ativo?.Carregando == true ? "power/powering" : "power/powered"), 41, 3, 62, 24);
        var texto = Put(tela, n.HasValue ? n + "%" : "—", 108, 0, 53, 30, 13.5);
        texto.FontWeight = FontWeight.SemiBold;
        if (baixo)
            texto.Foreground = Brush.Parse("#FF6565");
        string prefixo = ativo == null ? T("Confirm receiver", "Confirmar receptor")
            : receptor ? T("M999 receiver", "Receptor M999") : "King Ultra M999";
        string dica = prefixo + "  •  " + d.VidPid + "  •  " + d.Porta;
        if (receptor)
            dica += "\n" + T("Pairing status unknown.", "O receptor não confirma que o mouse esteja ligado.");
        if (ativo?.BateriaReceptor is { } amostra)
            dica += $"\n{amostra.Resumo(Data.Portuguese)} • {amostra.Hora:HH:mm:ss}";
        bool compativel = HidLinux.ReceptorApto(d);
        if (compativel && HidLinux.MesmoReceptor(d, Usb.Visiveis)) ControlesDoMouse(d);
        if (compativel)
            dica += "\n" + T("Click or press F7 to check the battery.", "Clique ou aperte F7 para consultar a bateria.");
        At(Top, Art(dica, tela, AcionarBateria), 524, 72, 162, 30);
        if (compativel && n == null)
        {
            string ajuda = T("Check battery • F7", "Consultar bateria • F7");
            At(Top, Art(ajuda, Label(ajuda, 12, true), AcionarBateria, false), 522, 102, 166, 21);
        }
        else if (!compativel)
            Put(Top, prefixo + "  •  " + T("Local profiles", "Perfis locais"), 402, 101, 400, 21, 12, true)
                .Foreground = Brush.Parse("#D5D5D5");
    }
}

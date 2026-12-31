using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace M999;
// A consulta de bateria é independente da sessão de gravação de ajustes.
public partial class MainWindow
{
    private readonly SessaoUsb sessao;
    private bool observando;
    private UsbWindow? diagnostico;
    private Action? atualizarPreferencias;
    private string? ultimaLeitura;
    private DateTimeOffset? horaLeitura;
    internal event Action? HoraBateriaAtualizada;
    private string? avisoCarga;
    private MonitorUsb Usb => sessao.Monitor;
    // O perfil pode ser editado antes da confirmação. A bateria continua sem valor.
    private DispositivoUsb? UsbPendente => Usb.Visiveis is [var d] && HidLinux.MouseApto(d)
        && !Usb.Marcado(d) ? d : null;
    private bool SemConexao => Data.Real ? Usb.Ativo == null && UsbPendente == null
        : Data.Connection == Link.Disconnected;
    private DispositivoUsb? confirmandoUsb;
    private bool consultandoBateria, f7Pressionado;

    private string OrigemBandeja(DispositivoUsb d) =>
        Identificacao.Receptor(d) ? T("USB receiver", "Receptor USB") : "USB";

    // É a hora da resposta HID. O histórico já tem horário próprio.
    internal string DicaBandeja
    {
        get
        {
            string hora = Data.Real && Usb.Ativo is { NivelPendente: false, BateriaHid: { } carga }
                ? $" • {carga.Hora.ToLocalTime():HH:mm:ss}" : "";
            string pendentes = !LinuxTools || BotoesPendentes == 0 ? "" :
                T(" • Unchanged buttons • ", " • Botões preservados • ") + NomesPendentes;
            return $"M999 • {EstadoBandeja}{hora} • {Data.Selected.Name}{pendentes}";
        }
    }

    public string EstadoBandeja
    {
        get
        {
            if (!Data.Real)
                return T("Simulation", "Simulação") + " • " + (Data.Connection == Link.Disconnected ? T("Disconnected", "Desconectado") : Data.Battery + "%");
            if (Usb.Ativo is { } d)
            {
                var origem = OrigemBandeja(d);
                if (d.Percentual.HasValue || d.NivelPendente)
                    return $"{origem} • {MonitorUsb.Carga(d, Data.Portuguese)}";
                if (AtualizarCarga && Usb.UltimaCargaReceptor is { } ultima)
                    return $"{origem} • {T("Last reading", "Última leitura")} • {ultima.Percentual}% • {ultima.Hora.ToLocalTime():HH:mm}";
                if (ocupadoPerfil && perfilLido == null)
                    return $"{origem} • {T("Reading settings…", "Lendo ajustes…")}";
                if (consultandoBateria || (AtualizarCarga && proximaCarga == null))
                    return $"{origem} • {T("Reading battery…", "Lendo bateria…")}";
                if (AtualizarCarga && proximaCarga is { } prazo && RecuperandoCarga(Usb.Agora(), prazo))
                    return $"{origem} • {T("Waiting for battery…", "Aguardando bateria…")}";
                return $"{origem} • {T("Battery unknown", "Carga indisponível")}";
            }

            // Após uma falha de leitura a confirmação temporária é desfeita.
            // O vínculo da porta continua válido enquanto o mouse dorme.
            if ((Data.AutoConnect || Data.AutoBattery) && Usb.Visiveis is [var alvo])
            {
                var porta = sessao.VerificarPorta(alvo);
                if (porta == EstadoPorta.SemAcesso)
                    return T("Waiting for USB access", "Aguardando acesso USB");
                if (porta == EstadoPorta.Pronta && conexaoAtendida == MonitorUsb.Chave(alvo) && proximaLeitura != null)
                    return $"{OrigemBandeja(alvo)} • {T("Waiting for mouse", "Aguardando o mouse")}";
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
        PararAutomatico();
        observando = Data.Real;
        ultimaLeitura = null;
        perfilLido = null;
        avisoCarga = null;
        if (observando)
        {
            conexaoAtendida = null;
            proximaLeitura = default;
            sessao.Acompanhar(AtualizarUsb);
        }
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
        if (alvoCarga is { } monitorado && (!Usb.Marcado(monitorado) ||
            !sessao.PodeAtivar(monitorado, bateriaPelaPorta)))
        {
            bool perdeuPorta = bateriaPelaPorta && !iniciouPelaPorta && Usb.Marcado(monitorado);
            ConfigurarBateria(null);
            if (perdeuPorta)
            {
                // Uma permissão atrasada pode voltar. A revogação explícita
                // pelo usuário, por sua vez, vale até a próxima conexão.
                sessao.Confirmar(MonitorUsb.Chave(monitorado), false);
                conexaoAtendida = null;
            }
        }
        if (perfilLido != null && (!Usb.Marcado(perfilLido.Alvo) || !HidLinux.MesmoMouse(perfilLido.Alvo, Usb.Visiveis)
            || (iniciouPelaPorta && !sessao.Reconhece(perfilLido.Alvo))))
        {
            perfilLido = null;
            PararAutomatico();
        }
        if (confirmandoUsb is { } anterior && !HidLinux.MesmoMouse(anterior, Usb.Visiveis))
        {
            EndDialog();
            Toast(T("USB connection changed. Please confirm again.", "A conexão USB mudou. Confirme novamente."));
        }
        // A regra de acesso pode ficar pronta depois da enumeração USB.
        // Confira também quando nada mudou visualmente desde o último ciclo.
        VerificarInicioAutomatico();
        _ = CargaAutomaticaAsync();
        var d = Usb.Ativo;
        var estado = Usb.Estado;
        string chave = (d ?? UsbPendente) is { } alvo ? MonitorUsb.Chave(alvo) : "";
        var historico = AtualizarCarga ? Usb.UltimaCargaReceptor : null;
        string marca = $"{estado}/{chave}/{d?.Percentual}/{d?.Carregando}/{historico?.Hora:O}/{Data.NotifyLow}/{Usb.Visiveis.Count}/{EstadoBandeja}";
        bool mesmoEstado = ultimaLeitura == marca;
        if (mesmoEstado && horaLeitura == d?.BateriaHid?.Hora)
            return;
        bool antes = fullscreenStatus;
        ultimaLeitura = marca;
        horaLeitura = d?.BateriaHid?.Hora;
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
        // Não recrie o menu que o usuário pode estar usando só para trocar o horário.
        if (mesmoEstado) HoraBateriaAtualizada?.Invoke();
        else StateSaved?.Invoke();
        if (d?.Percentual is int n && n <= 15 && d.Carregando != true && Data.NotifyLow)
        {
            if (avisoCarga == chave)
                return;
            avisoCarga = chave;
            Toast(T("Low battery • USB", "Bateria baixa • USB") + "   " + n + "%");
            Desktop.NotifyBattery(n, true);
        }
        else if (historico == null || avisoCarga != chave || d?.Percentual != null)
            avisoCarga = null;
    }

    private void AcionarBateria()
    {
        if (!Data.Real || !observando || consultandoBateria || ocupadoPerfil || diagnostico != null ||
            Modal.IsVisible || Choices.IsVisible || recording)
            return;
        if (UsbPendente is { } candidato)
        {
            ConfirmarUsb(candidato);
            return;
        }
        if (Usb.Ativo is { } ativo && HidLinux.MouseApto(ativo) && Usb.Marcado(ativo))
        {
            // Confirmar um perfil ou o diagnóstico não autoriza consultas periódicas.
            if (HidLinux.ReceptorApto(ativo) && automatico == null && !AtualizarCarga)
                ConfirmarUsb(ativo);
            else _ = ConsultarPeloTopoAsync(ativo);
        }
        else if (LinuxTools)
            AbrirDiagnostico();
    }

    private void ConfirmarUsb(DispositivoUsb alvo, bool? comparar = null)
    {
        bool cabo = HidLinux.CaboApto(alvo);
        var painel = Dialog(comparar == null ? T("M999 Ultra battery", "Bateria do M999 Ultra")
            : T("M999 Ultra settings", "Ajustes do M999 Ultra"), 480, 202);
        confirmandoUsb = alvo;
        modalCleanup = () => confirmandoUsb = null;
        string tipo = cabo ? T("EVISION USB cable", "EVISION por cabo") : "Telink 2,4 GHz";
        Put(painel, $"{tipo}    •    {alvo.VidPid}    •    USB {alvo.Porta}", 20, 52, 440, 24, 14);
        bool monitorar = comparar == null && !cabo;
        string detalhe = comparar != null ? T("Read settings without changing the mouse.",
            "Esta consulta só lê os ajustes do mouse.") : monitorar
            ? T("Refresh battery during use and charging without saving settings.",
                "Atualizar a bateria em uso e na base sem gravar ajustes.")
            : T("Confirm this USB connection for one battery reading.",
                "Confirme a conexão para consultar a bateria uma vez.");
        Put(painel, detalhe, 20, 77, 440, 23, 13);
        string acao = comparar != null ? T("Read mouse", "Ler do mouse") :
            monitorar ? T("Monitor", "Monitorar") : T("Check battery", "Consultar");
        var consultar = Btn(acao, () =>
        {
            EndDialog();
            // O mouse pode ter sido desconectado com a confirmação ainda aberta.
            if (!HidLinux.MesmoMouse(alvo, Usb.Visiveis))
            {
                Toast(T("USB connection changed.", "A conexão USB mudou. Confirme novamente."));
                return;
            }
            sessao.Confirmar(MonitorUsb.Chave(alvo), true);
            if (!Usb.Marcado(alvo)) return;
            if (comparar is bool revisar) _ = LerAjustesAsync(alvo, revisar);
            else
            {
                if (monitorar && sessao.PodeAtivar(alvo, exigirVinculo: false))
                    ConfigurarBateria(alvo);
                _ = ConsultarPeloTopoAsync(alvo);
            }
        });
        consultar.IsEnabled = false;
        string confirmar = cabo ? T("This is my M999 Ultra connected by cable", "Este é meu M999 Ultra ligado pelo cabo")
            : T("This USB receiver belongs to my M999 Ultra", "Este USB é do meu M999 Ultra");
        At(painel, Check(confirmar,
            false, marcado => consultar.IsEnabled = marcado), 20, 106, 438, 30);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 209, 151, 114, 32);
        At(painel, consultar, 335, 151, 123, 32);
    }

    private async Task ConsultarPeloTopoAsync(DispositivoUsb alvo)
    {
        consultandoBateria = true;
        var inicio = Usb.Agora();
        bool recargaAnterior = RecargaSemNivel;
        try
        {
            string resultado = await sessao.ConsultarBateriaAsync(alvo, CancellationToken.None, bateriaPelaPorta);
            if (AtualizarCarga && Usb.Marcado(alvo))
            {
                inicioUltimaConsulta = inicio;
                falhasCarga = 0;
                AgendarProximaCarga(alvo, inicio, recargaAnterior);
            }
            if (observando && Usb.Marcado(alvo) && Usb.Ativo?.BateriaHid == null)
                Toast(resultado);
        }
        finally { TerminarConsultaBateria(); }
    }

    private void IndicadorReal()
    {
        var ativo = Usb.Ativo;
        if ((ativo ?? UsbPendente) is not { } d)
            return;
        bool receptor = Identificacao.Receptor(d);
        int? n = ativo?.Percentual;
        bool cabo = HidLinux.CaboApto(d);
        string prefixo = cabo ? T("M999 • USB cable", "M999 • Cabo USB")
            : ativo == null ? T("Confirm receiver", "Confirmar receptor")
            : receptor ? T("M999 receiver", "Receptor M999") : "King Ultra M999";
        string dica = prefixo;
        if (ativo?.BateriaHid is { } amostra)
            dica += $"\n{MonitorUsb.Carga(ativo, Data.Portuguese)} • {amostra.Hora:HH:mm:ss}";
        bool compativel = HidLinux.MouseApto(d);
        if (HidLinux.MesmoMouse(d, Usb.Visiveis))
        {
            ControlesDoMouse(d);
            MostrarAutomatico(d);
        }
        if (compativel)
            dica += "\n" + T("Click or press F7 to check the battery.", "Clique ou aperte F7 para consultar a bateria.");
        DesenharBateria(receptor ? Link.Wireless : Link.Usb, n, ativo?.Carregando == true, dica, AcionarBateria);
        if (compativel && n == null)
        {
            string ajuda = T("Check battery • F7", "Consultar bateria • F7");
            At(Top, Art(ajuda, Label(ajuda, 12, true), AcionarBateria, false), 522, 102, 166, 21).Classes.Add("linux");
        }
        else if (!compativel)
        {
            var local = Put(Top, prefixo + "  •  " + T("Local profiles", "Perfis locais"), 402, 101, 400, 21, 12, true);
            local.Foreground = Brush.Parse("#D5D5D5");
            local.Classes.Add("linux");
        }
    }
}

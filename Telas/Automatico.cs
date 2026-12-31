using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace M999;

public partial class MainWindow
{
    // A autorização de macros e a escolha da bateria valem só nesta sessão.
    readonly record struct AutorizacaoAutomatica(bool Macros, bool Bateria, bool PelaPorta);

    EdicoesMouse? automatico;
    Profile? proximoPerfil;
    Button? chaveAutomatica;
    TextBlock? statusAutomatico;
    readonly DispatcherTimer pausaEnvio = new() { Interval = TimeSpan.FromMilliseconds(650) };
    const int IntervaloBateriaSegundos = 5;
    DateTimeOffset? proximaCarga;
    DateTimeOffset inicioUltimaConsulta;
    int falhasCarga;
    bool conferiuPausaSemNivel;
    bool viuRecargaSemNivel;
    bool ecoAposRecarga;
    bool enviandoAuto;
    bool saidaPendente;
    // O monitor pode ser autorizado pelo F7 mesmo sem perfil lido ou fila de gravação.
    DispositivoUsb? alvoCarga;
    bool AtualizarCarga => alvoCarga != null;
    bool bateriaPelaPorta;
    bool iniciouPelaPorta;
    string? conexaoAtendida;
    DateTimeOffset? proximaLeitura;

    void VerificarInicioAutomatico()
    {
        if (!observando || !(Data.AutoConnect || Data.AutoBattery) || !Usb.Iniciou) return;
        if (conexaoAtendida != null && !Usb.Visiveis.Any(d => MonitorUsb.Chave(d) == conexaoAtendida))
        {
            conexaoAtendida = null;
            proximaLeitura = default;
        }
        if (Usb.Visiveis is not [var alvo] || ocupadoPerfil || consultandoBateria ||
            Modal.IsVisible || Choices.IsVisible || diagnostico != null || recording || automatico != null) return;

        // Pausar ou revogar a confirmação vale para toda esta conexão.
        var chave = MonitorUsb.Chave(alvo);
        if (chave == conexaoAtendida && (proximaLeitura == null || Usb.Agora() < proximaLeitura ||
            !sessao.PodeConsultarNovamente(alvo))) return;
        if (!Data.AutoConnect && (!HidLinux.ReceptorApto(alvo) || AtualizarCarga)) return;
        if (!sessao.Reconhece(alvo)) return;
        conexaoAtendida = chave;
        proximaLeitura = null;
        // A preferência de bateria não cria uma sessão de edição. Marque a
        // conexão antes de notificar a janela para não iniciar duas consultas.
        if (!Data.AutoConnect)
        {
            ConfigurarBateria(alvo, pelaPorta: true);
            if (!Usb.Marcado(alvo)) sessao.Confirmar(chave, true);
            return;
        }
        if (!Usb.Marcado(alvo)) _ = IniciarPelaPortaAsync(alvo);
    }

    async Task IniciarPelaPortaAsync(DispositivoUsb alvo)
    {
        ocupadoPerfil = true;
        var chave = MonitorUsb.Chave(alvo);
        var anterior = P;
        try
        {
            var local = Store.Export(anterior);
            sessao.Confirmar(chave, true);
            var dados = await sessao.PerfilAsync(alvo, CancellationToken.None, exigirVinculo: true);
            if (!observando || !Data.AutoConnect || !Usb.Marcado(alvo) || !sessao.Reconhece(alvo) ||
                P != anterior || !local.AsSpan().SequenceEqual(Store.Export(P)) ||
                Modal.IsVisible || Choices.IsVisible || recording) return;

            perfilLido = new(alvo, dados, DateTime.Now);
            // O consentimento salvo cobre somente ajustes. Macros exigem a caixa separada.
            IniciarComLeitura(alvo, dados, new AutorizacaoAutomatica(Macros: false, Bateria: true, PelaPorta: true));
            if (automatico != null)
                Console.WriteLine($"M999 • Perfil lido na porta vinculada ({alvo.VidPid}). Gravação automática ativa sem envio de macros.");
        }
        catch (IOException) when (perfilLido == null && Usb.Marcado(alvo))
        {
            // O receptor já pode estar disponível enquanto o mouse ainda dorme.
            // Repetir somente a leitura inicial. Nunca repetir uma gravação.
            proximaLeitura = Usb.Agora().AddSeconds(10);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            PararAutomatico();
            Toast(T("Auto-save not started. ", "Gravação automática não iniciada. ") + ex.Message);
        }
        finally
        {
            if (automatico == null)
            {
                iniciouPelaPorta = false;
                ConfigurarBateria(null);
                perfilLido = null;
                if (Usb.Marcado(alvo)) sessao.Confirmar(chave, false);
            }
            ocupadoPerfil = false;
        }
    }

    bool RecargaSemNivel => Usb.Ativo is { BateriaReceptor.Carregando: true, NivelPendente: true };

    bool RecuperandoCarga(DateTimeOffset agora, DateTimeOffset prazo)
    {
        // Em 2,4 GHz o primeiro nível chegou depois de 75 s na base.
        // Um eco isolado entre sinais de recarga não encerra a espera
        // nem reinicia a contagem. Ecos consecutivos voltam ao limite curto.
        int limite = RecargaSemNivel || ecoAposRecarga ? 8 : 3;
        return falhasCarga >= 1 && falhasCarga <= limite && agora - prazo < TimeSpan.FromSeconds(5);
    }

    async Task CargaAutomaticaAsync()
    {
        if (alvoCarga is not { } alvo || !observando || sessao.Ocupada || automatico?.Pendente == true ||
            ocupadoPerfil || consultandoBateria || Modal.IsVisible || diagnostico != null || recording ||
            !Usb.Marcado(alvo) || !HidLinux.MesmoMouse(alvo, Usb.Visiveis)) return;
        // A primeira leitura e a recuperação curta independem da janela.
        var agora = Usb.Agora();
        bool conferirBase = false;
        DateTimeOffset? manterPrazo = null;
        if (proximaCarga is { } prazo)
        {
            // A base não tem endereço USB separado. Após a pausa, confira
            // uma vez o encaixe. Só o sinal de carga vigente permite manter
            // as consultas periódicas do receptor parado.
            var carga = Usb.Ativo?.BateriaReceptor;
            // Depois das três tentativas curtas, o receptor pode ficar sem
            // nível por um minuto. Confira uma pausa nova nesse intervalo,
            // sem encadear consultas se o receptor continuar devolvendo ecos.
            bool leituraNormal = falhasCarga == 0 && carga != null;
            bool tentarNaPausa = falhasCarga > 3 && !conferiuPausaSemNivel;
            conferirBase = (leituraNormal || tentarNaPausa) &&
                sessao.PodeConsultarNovamente(alvo, AtividadeUsb.AposPausa);
            // Não retomar tentativas antigas após suspensão do PC ou um diálogo longo.
            bool recuperando = RecuperandoCarga(agora, prazo);
            if (agora < prazo && !conferirBase)
            {
                // Entre as tentativas de 10 e 20 s, aproveite o sinal de
                // recarga do 0104 para procurar o primeiro percentual. Um
                // eco suspende essas consultas extras até novo sinal.
                if (!recuperando || !RecargaSemNivel ||
                    agora < inicioUltimaConsulta.AddSeconds(IntervaloBateriaSegundos) ||
                    prazo - agora < TimeSpan.FromSeconds(IntervaloBateriaSegundos - 1)) return;
                manterPrazo = prazo;
            }
            bool naBase = carga is { Carregando: true } && !Usb.FaltaNivelUsb;
            var uso = leituraNormal ? AtividadeUsb.EmMovimento : AtividadeUsb.Recente;
            if (!recuperando && !naBase && !conferirBase && !sessao.PodeConsultarNovamente(alvo, uso)) return;
        }
        bool recargaAnterior = RecargaSemNivel;
        consultandoBateria = true;
        inicioUltimaConsulta = agora;
        proximaCarga = agora.AddMinutes(1);
        try
        {
            await sessao.ConsultarBateriaAsync(alvo, CancellationToken.None, bateriaPelaPorta,
                aposPausa: conferirBase);
            if (ReferenceEquals(alvoCarga, alvo) && Usb.Marcado(alvo))
                AgendarProximaCarga(alvo, agora, recargaAnterior, conferirBase, manterPrazo);
        }
        catch (Exception e) { Toast(e.Message); }
        finally { TerminarConsultaBateria(); }
    }

    // O mesmo intervalo e os mesmos limites valem após F7 e após uma leitura periódica.
    void AgendarProximaCarga(DispositivoUsb alvo, DateTimeOffset agora, bool recargaAnterior,
        bool conferirBase = false, DateTimeOffset? manterPrazo = null)
    {
        // Um eco isolado não cancela a recuperação na base. Reinicie a espera
        // pelo nível só no primeiro sinal de carga, mesmo se chegarem mais zeros.
        ecoAposRecarga = recargaAnterior && Usb.Ativo?.BateriaReceptor == null;
        if (manterPrazo != null && Usb.FaltaNivelUsb)
        {
            // Não consumir nem reiniciar as oito tentativas principais.
            proximaCarga = manterPrazo;
            return;
        }
        if (!Usb.FaltaNivelUsb) viuRecargaSemNivel = false;
        else if (RecargaSemNivel && !viuRecargaSemNivel)
        {
            viuRecargaSemNivel = true;
            falhasCarga = 0;
        }
        // Fora da base, após as três tentativas iniciais, exija atividade.
        // Dê até 15 oportunidades a cada 20 s de uso, sem prolongar o
        // intervalo reduzido se o receptor continuar sem informar o nível.
        const int limiteRecuperacao = 3 + 15;
        conferiuPausaSemNivel = conferirBase && Usb.FaltaNivelUsb;
        falhasCarga = Usb.FaltaNivelUsb ? Math.Min(falhasCarga + 1, limiteRecuperacao + 1) : 0;
        // O eco já pode ter custado um segundo. Na recuperação do
        // receptor, conte o intervalo a partir do envio da consulta.
        var referencia = falhasCarga > 0 && HidLinux.ReceptorApto(alvo) ? agora : Usb.Agora();
        proximaCarga = referencia.AddSeconds(falhasCarga switch
        {
            0 => IntervaloBateriaSegundos,
            1 => 5, 2 => 10, 3 => 20,
            >= 4 and <= limiteRecuperacao when HidLinux.ReceptorApto(alvo) => 20,
            _ => 60
        });
    }

    void MostrarAutomatico(DispositivoUsb alvo)
    {
        var botao = Btn("", () =>
        {
            if (ocupadoPerfil || diagnostico != null || Modal.IsVisible || recording) return;
            // Pausar só descarta a fila local. A leitura de bateria em curso pode
            // terminar, mas não deve bloquear a pausa nem iniciar outra sessão.
            if (automatico != null)
            {
                PararAutomatico();
            }
            else if (!consultandoBateria) PermitirAutomatico(alvo);
        });
        botao.Name = "AutoMouse";
        botao.Classes.Add("linux");
        chaveAutomatica = At(Top, botao, 222, 73, 251, 29);
        statusAutomatico = Put(Top, "", 219, 103, 257, 20, 12, true);
        statusAutomatico.Classes.Add("linux");
        AtualizarAutomatico();
    }

    void AtualizarAutomatico()
    {
        AtualizarRevisaoBotoes();
        if (chaveAutomatica == null || statusAutomatico == null) return;
        bool ativo = automatico != null;
        string titulo = ativo ? T("Auto-save on  •  Pause", "Gravação automática  •  Pausar")
            : T("Auto-save to mouse", "Gravar no mouse automaticamente");
        ((TextBlock)chaveAutomatica.Content!).Text = titulo;
        AutomationProperties.SetName(chaveAutomatica, titulo);
        chaveAutomatica.BorderBrush = ativo ? Red : Brush.Parse("#777777");
        chaveAutomatica.IsEnabled = !enviandoAuto;
        statusAutomatico.Text = automatico switch
        {
            null => "",
            _ when enviandoAuto => T("Saving and checking…", "Gravando e conferindo…"),
            { Pendente: true } => T("Saving changes…", "Preparando gravação…"),
            { Locais: not 0 } => T("Some buttons unchanged", "Há botões sem alteração"),
            { Macros: true, Banco: null, Leitura.TemMacros: true } => T("Existing macros protected", "Macros anteriores protegidas"),
            { Macros: true } => T("Settings and macros", "Ajustes e macros"),
            _ => T("Settings • No macro transfers", "Ajustes • Sem envio de macros")
        };
        statusAutomatico.Foreground = automatico is { Locais: not 0 } ? Brush.Parse("#FFB39D") : Brush.Parse("#D5D5D5");
    }

    void PermitirAutomatico(DispositivoUsb alvo)
    {
        var painel = Dialog(T("Auto-save to mouse", "Gravação automática no mouse"), 640, 370);
        confirmandoUsb = alvo;
        modalCleanup = () => confirmandoUsb = null;
        bool receptor = HidLinux.ReceptorApto(alvo);
        string modo = receptor ? "2.4 GHz" : T("USB cable", "Cabo USB");
        Put(painel, $"M999 Ultra    •    {modo}    •    {alvo.VidPid}    •    USB {alvo.Porta}", 24, 55, 595, 24);
        Put(painel, T("Confirm this is your M999. The app will read its settings first.",
            "Confirme que este é seu M999. O aplicativo vai ler os ajustes primeiro."), 24, 86, 593, 24);
        Put(painel, T("After that, edits and profile changes are saved to the mouse.",
            "Depois, o mouse receberá suas edições e trocas de perfil."), 24, 110, 593, 24);
        bool vinculada = sessao.Reconhece(alvo);
        bool pelaPorta = vinculada && Data.AutoConnect;
        var lembrar = Check(vinculada
            ? T("Auto-save settings on future connections to linked ports.",
                "Ativar ao conectar em portas vinculadas (somente ajustes).")
            : T("Auto-save on reconnection (link this USB port first).",
                "Ativar ao reconectar (vincule esta porta USB primeiro)."),
            pelaPorta, valor => pelaPorta = valor);
        lembrar.Name = "RememberAuto";
        lembrar.IsEnabled = vinculada && !Data.AutoConnect;
        At(painel, lembrar, 24, 145, 597, 30);
        bool incluir = false, carga = true;
        var ativar = Btn(T("Confirm and enable", "Confirmar e ativar"), () =>
        {
            // Não aceitar um clique de um diálogo já descartado ou de outra conexão.
            if (confirmandoUsb != alvo || !observando || ocupadoPerfil || sessao.Ocupada) return;
            EndDialog();
            if (!sessao.PodeAtivar(alvo, pelaPorta))
            {
                Toast(T("Check the USB port and read/write access to interface 01.",
                    "Confira a porta USB e o acesso de leitura e escrita à interface 01."));
                return;
            }
            if (!Usb.Marcado(alvo)) sessao.Confirmar(MonitorUsb.Chave(alvo), true);
            if (Usb.Marcado(alvo))
                _ = LerAjustesAsync(alvo, false, new AutorizacaoAutomatica(incluir, carga, pelaPorta));
        });
        ativar.Name = "StartAuto";
        var macros = Check(T("Also save assigned macros and their edits until I pause or disconnect.",
            "Gravar também macros atribuídas e suas edições até pausar ou desconectar."), false, valor => incluir = valor);
        macros.Name = "AutoMacros";
        At(painel, macros, 24, 182, 597, 30);
        Put(painel, T("This can replace inactive macros. Previous events cannot be read from the mouse.",
            "Isso pode substituir macros inativas. O app não consegue ler os eventos antigos do mouse."),
            24, 216, 595, 24, 12).Foreground = Brush.Parse("#FFB39D");
        var bateria = Check(T($"Refresh battery every {IntervaloBateriaSegundos} seconds during use or charging.",
            $"Atualizar bateria a cada {IntervaloBateriaSegundos} segundos em uso ou em recarga."), true, valor => carga = valor);
        bateria.Name = "AutoBattery";
        At(painel, bateria, 24, 247, 597, 30);
        At(painel, Rule(), 24, 294, 590, 1);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 320, 314, 132, 34);
        At(painel, ativar, 466, 314, 148, 34);
    }

    void ConfirmarPrimeiraMacro(int key, Binding value, Action<bool> gravar)
    {
        if (automatico is not { Pendente: false } fila || perfilLido is not { } leitura ||
            fila.Perfil != P || ocupadoPerfil || enviandoAuto)
        {
            Toast(T("Wait for the current save, then try again.", "Aguarde a gravação atual e tente novamente."));
            return;
        }
        string? erro = null;
        try
        {
            var proposta = Store.Copy(P);
            proposta.Keys[key] = value;
            fila.Leitura.Planejar(proposta, Parte.Botoes, 1 << key);
        }
        catch (InvalidDataException ex) { erro = ex.Message; }

        var painel = Dialog(T("Save macro", "Salvar macro"), 606, 270);
        var alvo = leitura.Alvo;
        confirmandoUsb = alvo;
        modalCleanup = () => confirmandoUsb = null;
        string conexao = HidLinux.ReceptorApto(alvo) ? "2.4 GHz" : "USB";
        Put(painel, $"M999 Ultra   •   {conexao}   •   {NomeBotao(key)}   →   {value.Value}", 20, 53, 562, 26, 15);
        var aviso = Put(painel, erro ?? T(
            "This can replace inactive macros. The mouse cannot return their previous events.",
            "O envio pode substituir macros inativas. O mouse não permite recuperar os eventos antigos."),
            20, 84, 562, 42, 12);
        aviso.Foreground = Brush.Parse("#FFB39D");
        aviso.TextWrapping = TextWrapping.Wrap;
        var cancelar = Btn(T("Cancel", "Cancelar"), EndDialog);
        cancelar.Name = "CancelMacro";
        At(painel, cancelar, 20, 218, 121, 32);
        var local = Btn(T("Profile only", "Somente no perfil"), () =>
        {
            EndDialog();
            if (P == fila.Perfil) gravar(true);
        });
        local.Name = "LocalMacro";
        At(painel, local, 253, 218, 158, 32);
        if (erro != null) return;

        var enviar = Btn(T("Save to mouse", "Salvar no mouse"), () =>
        {
            EndDialog();
            if (!observando || !Data.Real || automatico != fila || P != fila.Perfil || perfilLido != leitura ||
                ocupadoPerfil || enviandoAuto || !Usb.Marcado(alvo) || !HidLinux.MesmoMouse(alvo, Usb.Visiveis) ||
                (iniciouPelaPorta && (!Data.AutoConnect || !sessao.Reconhece(alvo))) ||
                !fila.AutorizarPrimeiraMacro())
            {
                Toast(T("Check the profile and connection.", "Confira o perfil e a conexão."));
                return;
            }
            gravar(false);
        });
        enviar.IsEnabled = false;
        enviar.Name = "SendMacro";
        At(painel, enviar, 426, 218, 158, 32);
        var permitir = Check(T("Send this macro and future edits to assigned macros.",
            "Enviar esta macro e as próximas edições de macros atribuídas."), false,
            valor => enviar.IsEnabled = valor);
        permitir.Name = "AllowMacro";
        At(painel, permitir, 20, 134, 562, 30);
        Put(painel, T("Reuse on profile switch until you pause or disconnect.",
            "Reaplicar ao voltar ao perfil até pausar ou desconectar."), 26, 166, 552, 26);
    }

    void IniciarComLeitura(DispositivoUsb alvo, PerfilMouse dados, AutorizacaoAutomatica? autorizacao)
    {
        var copia = autorizacao is { Macros: true } ? BancoEnviado.Buscar(store.DirectoryPath, dados) : null;
        void Usar(BancoEnviado? fonte)
        {
            if (!observando || !Usb.Marcado(alvo) || !HidLinux.MesmoMouse(alvo, Usb.Visiveis)) return;
            // A porta pode mudar durante a leitura ou enquanto a cópia das macros está em revisão.
            if (autorizacao is { } pedido && !sessao.PodeAtivar(alvo, pedido.PelaPorta))
            {
                Toast(T("USB access changed. Confirm again.", "O acesso USB mudou. Confirme novamente."));
                return;
            }
            var lido = fonte?.Associar(P) ?? dados.Carregar(P);
            if (!Store.Export(P).AsSpan().SequenceEqual(Store.Export(lido)))
            {
                // Uma leitura nunca substitui um perfil local com edições pendentes.
                var igual = Data.Profiles.FirstOrDefault(p => p.Name.StartsWith("M999 Ultra", StringComparison.Ordinal)
                    && Store.Export(p).AsSpan().SequenceEqual(ExportarComNome(lido, p.Name)));
                if (igual == null)
                    store.Add(lido, Store.Unique("M999 Ultra", Data.Profiles.Select(p => p.Name)));
                else Data.Current = Data.Profiles.IndexOf(igual);
                macroIndex = rowIndex = -1;
                SelectedKey = null;
            }
            if (autorizacao is { } permitir)
            {
                automatico = new(P, dados, permitir.Macros, fonte);
                iniciouPelaPorta = permitir.PelaPorta;
                ConfigurarBateria(permitir.Bateria ? alvo : null, permitir.PelaPorta);
            }
            Draw();
            if (fonte != null) Toast(T("Macro events from the local copy.", "Eventos das macros carregados da cópia local."));
            else if (!iniciouPelaPorta && !dados.BotoesConhecidos) Toast(T("Settings loaded. Device-only assignments preserved.",
                "Ajustes carregados. Funções exclusivas do mouse foram preservadas."));
            // Só lembrar depois de conferir o perfil. Cancelar ou falhar não autoriza reconexões.
            bool lembrar = autorizacao is { PelaPorta: true } && !Data.AutoConnect;
            if (lembrar) Data.AutoConnect = true;
            if (!Save())
            {
                if (lembrar) Data.AutoConnect = false;
                return;
            }
            if (iniciouPelaPorta) conexaoAtendida = MonitorUsb.Chave(alvo);
            if (automatico != null && AtualizarCarga)
                Dispatcher.UIThread.Post(() => _ = CargaAutomaticaAsync());
        }
        if (copia == null)
        {
            Usar(null);
            return;
        }

        var painel = Dialog(T("Linked macros", "Macros vinculadas"), 626, 247);
        confirmandoUsb = alvo;
        modalCleanup = () => confirmandoUsb = null;
        Put(painel, T("The links match this computer's last transfer.",
            "Os vínculos coincidem com o último envio deste computador."), 22, 57, 577, 24);
        ToolTip.SetTip(Put(painel, copia.Nomes, 22, 88, 577, 25, 14), copia.Nomes);
        Put(painel, T("Events cannot be checked. Only use the copy if you recognize it.",
            "Os eventos não podem ser conferidos. Só use a cópia se a reconhecer."), 22, 123, 577, 25)
            .Foreground = Brush.Parse("#FFB39D");
        void Escolher(BancoEnviado? fonte)
        {
            EndDialog();
            Guard(() => Usar(fonte));
        }
        At(painel, Btn(T("Keep protected", "Manter protegidas"), () => Escolher(null)), 231, 190, 174, 34);
        var usar = Btn(T("Use local copy", "Usar cópia local"), () => Escolher(copia));
        usar.Name = "UseLocalBank";
        At(painel, usar, 417, 190, 182, 34);
    }

    void ConfigurarBateria(DispositivoUsb? alvo, bool pelaPorta = false)
    {
        alvoCarga = alvo;
        bateriaPelaPorta = alvo != null && pelaPorta;
        proximaCarga = null;
        falhasCarga = 0;
        conferiuPausaSemNivel = false;
        viuRecargaSemNivel = false;
        ecoAposRecarga = false;
    }

    void PararAutomatico()
    {
        if (saidaPendente)
        {
            CancelarSaida();
            Toast(T("Transfer interrupted. Check the mouse settings.",
                "Envio interrompido. Confira os ajustes do mouse."));
        }
        pausaEnvio.Stop();
        ConfigurarBateria(null);
        iniciouPelaPorta = false;
        proximoPerfil = null;
        automatico = null;
        AtualizarAutomatico();
        AtualizarEstadoPerfil();
    }

    void Agendar(Parte partes, int botoes, Action<Profile>? ajuste, bool selecionarPerfil)
    {
        if (automatico == null) return;
        if (!Data.Real || !observando)
        {
            PararAutomatico();
            return;
        }
        if (P != automatico.Perfil)
        {
            if (enviandoAuto || perfilLido is not { } leitura || !Usb.Marcado(leitura.Alvo) ||
                !HidLinux.MesmoMouse(leitura.Alvo, Usb.Visiveis) ||
                (iniciouPelaPorta && (!Data.AutoConnect || !sessao.Reconhece(leitura.Alvo))))
            {
                PararAutomatico();
                return;
            }
            // Descarte a fila anterior. A nova começa sem permissão para gravar.
            pausaEnvio.Stop();
            automatico = automatico.TrocarPerfil(P);
            AtualizarAutomatico();
            if (!selecionarPerfil) return;
        }
        // A seleção explícita e a restauração ou exclusão confirmada aplicam
        // o perfil resultante. Criar, copiar, importar e iniciar não o enviam.
        if (selecionarPerfil) automatico.SelecionarPerfil();
        else automatico.Editar(partes, botoes, ajuste);
        if (!automatico.Pendente) return;
        pausaEnvio.Stop();
        pausaEnvio.Start();
        AtualizarAutomatico();
    }

    void TerminarConsultaBateria()
    {
        consultandoBateria = false;
        FecharAposEnvio();
    }

    // Sair pela bandeja também precisa deixar o erro visível na janela.
    void CancelarSaida()
    {
        if (!saidaPendente) return;
        saidaPendente = false;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    // Uma consulta ou escrita em curso chama este método ao terminar.
    // Uma falha cancela a saída antes de limpar a fila. Nunca repetir a escrita.
    void FecharAposEnvio()
    {
        if (!saidaPendente || ocupadoPerfil || consultandoBateria) return;
        if (Modal.IsVisible || recording || diagnostico != null)
        {
            CancelarSaida();
            return;
        }
        if (automatico?.Pendente == true)
        {
            _ = EnviarEdicoesAsync();
            return;
        }
        saidaPendente = false;
        Close();
    }

    async Task EnviarEdicoesAsync(RevisaoMacros? revisao = null)
    {
        if (ocupadoPerfil || consultandoBateria || Modal.IsVisible || diagnostico != null || recording) return;
        pausaEnvio.Stop();
        var fila = automatico;
        if (fila == null || (revisao == null && !fila.Pendente)) return;
        if (!observando || !Data.Real || fila.Perfil != P || perfilLido is not { } leitura ||
            !Usb.Marcado(leitura.Alvo) || !HidLinux.MesmoMouse(leitura.Alvo, Usb.Visiveis) ||
            (iniciouPelaPorta && !sessao.Reconhece(leitura.Alvo)))
        {
            PararAutomatico();
            return;
        }
        bool iniciou = false;
        async Task Aplicar(Aplicacao pedido, bool soConferir)
        {
            iniciou = enviandoAuto = ocupadoPerfil = true;
            AtualizarAutomatico();
            var conferido = await sessao.PerfilAsync(leitura.Alvo, CancellationToken.None,
                soConferir ? null : pedido, iniciouPelaPorta);
            if (automatico != fila || !observando) return;
            if (soConferir && !conferido.Igual(pedido.Anterior))
                throw new IOException(T("Settings changed. Read the mouse again.", "Os ajustes mudaram. Leia o mouse de novo."));
            if (soConferir && pedido.RevalidarCopia is { } copia && !copia.ContinuaSalvo(pedido.Pasta))
                throw new IOException(T("Macro copy changed. Review again.", "A cópia das macros mudou. Confira de novo."));
            perfilLido = new(leitura.Alvo, conferido, DateTime.Now);
            fila.Concluir(pedido, conferido);
        }
        try
        {
            if (revisao == null)
            {
                bool troca = fila.PerfilCompleto;
                if (fila.Preparar(store.DirectoryPath) is { } ajustes)
                    await Aplicar(ajustes, false);

                // Só uma seleção explícita pode retomar o banco autorizado.
                // Se outra escolha chegou durante a escrita, vale a mais recente.
                if (!troca || proximoPerfil != null || automatico != fila || fila.Perfil != P || !observando) return;
                revisao = fila.RetomarMacros(store.DirectoryPath);
            }
            // Se a cópia for idêntica, releia os vínculos sem regravar o banco.
            if (revisao != null)
                await Aplicar(revisao.Pedido with { ConfirmarBanco = revisao.ComMacros }, !revisao.Gravar);
        }
        catch (InvalidDataException e) when (!iniciou)
        {
            CancelarSaida();
            Toast(e.Message);
        }
        catch (Exception e)
        {
            perfilLido = null;
            CancelarSaida();
            PararAutomatico();
            Toast(T("Auto-save stopped. ", "Envio automático interrompido. ") + e.Message);
        }
        finally
        {
            enviandoAuto = ocupadoPerfil = false;
            AtualizarAutomatico();
            AtualizarEstadoPerfil();
            var proximo = proximoPerfil;
            proximoPerfil = null;
            if (proximo != null && automatico == fila)
                ProfileAt(Data.Profiles.IndexOf(proximo));
            FecharAposEnvio();
        }
    }
}

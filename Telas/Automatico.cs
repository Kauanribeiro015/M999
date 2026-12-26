using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace M999;

public partial class MainWindow
{
    EdicoesMouse? automatico;
    Button? chaveAutomatica;
    TextBlock? statusAutomatico;
    readonly DispatcherTimer pausaEnvio = new() { Interval = TimeSpan.FromMilliseconds(650) };
    readonly DispatcherTimer bateriaAuto = new() { Interval = TimeSpan.FromMinutes(1) };
    int falhasCarga;
    bool enviandoAuto;
    bool atualizarCarga;
    bool iniciouPelaPorta;
    string? conexaoAtendida;
    DateTimeOffset? proximaLeitura;

    void VerificarInicioAutomatico()
    {
        if (!observando || !Data.AutoConnect || !Usb.Iniciou) return;
        if (conexaoAtendida != null && !Usb.Visiveis.Any(d => MonitorUsb.Chave(d) == conexaoAtendida))
        {
            conexaoAtendida = null;
            proximaLeitura = default;
        }
        if (Usb.Visiveis is not [var alvo] || ocupadoPerfil || consultandoBateria ||
            Modal.IsVisible || Choices.IsVisible || diagnostico != null || recording || automatico != null) return;

        // Pausar ou revogar a confirmação vale para toda esta conexão.
        var chave = MonitorUsb.Chave(alvo);
        if (chave == conexaoAtendida && (proximaLeitura == null || Usb.Agora() < proximaLeitura)) return;
        if (!sessao.Reconhece(alvo)) return;
        conexaoAtendida = chave;
        proximaLeitura = null;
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
            iniciouPelaPorta = true;
            atualizarCarga = HidLinux.ReceptorApto(alvo);
            // O consentimento salvo cobre somente ajustes. Macros exigem a caixa separada.
            IniciarComLeitura(alvo, dados, false);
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
                iniciouPelaPorta = atualizarCarga = false;
                perfilLido = null;
                if (Usb.Marcado(alvo)) sessao.Confirmar(chave, false);
            }
            ocupadoPerfil = false;
        }
    }

    async Task CargaAutomaticaAsync()
    {
        if (!atualizarCarga || !observando || !IsVisible || automatico is not { Pendente: false } ||
            perfilLido is not { } leitura || ocupadoPerfil || consultandoBateria || Modal.IsVisible ||
            diagnostico != null || recording || !Usb.Marcado(leitura.Alvo) ||
            !HidLinux.MesmoReceptor(leitura.Alvo, Usb.Visiveis)) return;
        consultandoBateria = true;
        try
        {
            await sessao.ConsultarBateriaAsync(leitura.Alvo, CancellationToken.None);
            if (!atualizarCarga || perfilLido != leitura || !Usb.Marcado(leitura.Alvo)) return;

            // Só o monitor automático repete a consulta. Uma leitura manual
            // continua fazendo um único pedido. Nunca repetir um envio de perfil.
            falhasCarga = Usb.FaltaNivelDoReceptor ? Math.Min(falhasCarga + 1, 4) : 0;
            bateriaAuto.Interval = TimeSpan.FromSeconds(falhasCarga switch
            {
                1 => 5, 2 => 10, 3 => 20, _ => 60
            });
        }
        catch (Exception e) { Toast(e.Message); }
        finally { consultandoBateria = false; }
    }

    void MostrarAutomatico(DispositivoUsb alvo)
    {
        var botao = Btn("", () =>
        {
            if (ocupadoPerfil || consultandoBateria || diagnostico != null || Modal.IsVisible || recording) return;
            if (automatico != null)
            {
                PararAutomatico();
            }
            else PermitirAutomatico(alvo);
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
            { Locais: not 0 } => T("Some bindings are local • F8", "Há botões apenas no perfil • F8"),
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
        Put(painel, T("First we read the mouse. Only subsequent edits to this profile are sent.",
            "Primeiro vamos ler o mouse. Só as próximas edições deste perfil serão enviadas."), 24, 86, 593, 24);
        Put(painel, T("Switching profiles or unplugging the device stops this session.",
            "Trocar o perfil ou desconectar o USB interrompe esta sessão."), 24, 110, 593, 24);
        bool incluir = false, carga = receptor;
        var ativar = Btn(T("Read and enable", "Ler e ativar"), () =>
        {
            EndDialog();
            if (!observando || !HidLinux.MesmoMouse(alvo, Usb.Visiveis)) return;
            if (!Usb.Marcado(alvo)) sessao.Confirmar(MonitorUsb.Chave(alvo), true);
            atualizarCarga = carga;
            if (Usb.Marcado(alvo)) _ = LerAjustesAsync(alvo, false, incluir);
        });
        ativar.Name = "StartAuto";
        ativar.IsEnabled = false;
        var confirmar = Check(T("This is my M999. Save edits to it automatically.",
            "Este é meu M999. Gravar automaticamente as edições nele."), false, valor => ativar.IsEnabled = valor);
        confirmar.Name = "ConfirmAuto";
        At(painel, confirmar, 24, 145, 597, 30);
        var macros = Check(T("Also update the macro bank when I save or edit an assigned macro.",
            "Atualizar também o banco ao salvar ou editar uma macro atribuída."), false, valor => incluir = valor);
        macros.Name = "AutoMacros";
        At(painel, macros, 24, 182, 597, 30);
        Put(painel, T("This can replace inactive macros. Previous events cannot be read from the mouse.",
            "Isso pode substituir macros inativas. O app não consegue ler os eventos antigos do mouse."),
            24, 216, 595, 24, 12).Foreground = Brush.Parse("#FFB39D");
        if (receptor)
        {
            var bateria = Check(T("Refresh battery once a minute while the window is open.",
                "Atualizar a bateria a cada minuto com a janela aberta."), true, valor => carga = valor);
            bateria.Name = "AutoBattery";
            At(painel, bateria, 24, 247, 597, 30);
        }
        else
            Put(painel, T("Battery checks require the 2.4 GHz receiver.",
                "A consulta de bateria exige o receptor de 2,4 GHz."), 24, 247, 597, 30, 13);
        At(painel, Rule(), 24, 294, 590, 1);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 320, 314, 132, 34);
        At(painel, ativar, 466, 314, 148, 34);
    }

    void IniciarComLeitura(DispositivoUsb alvo, PerfilMouse dados, bool? incluir)
    {
        var copia = incluir == true ? BancoEnviado.Buscar(store.DirectoryPath, dados) : null;
        void Usar(BancoEnviado? fonte)
        {
            if (!observando || !Usb.Marcado(alvo) || !HidLinux.MesmoMouse(alvo, Usb.Visiveis)) return;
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
            if (incluir.HasValue)
                automatico = new(P, dados, incluir.Value, fonte);
            Draw();
            if (fonte != null) Toast(T("Macro events from the local copy.", "Eventos das macros carregados da cópia local."));
            else if (!iniciouPelaPorta && !dados.BotoesConhecidos) Toast(T("Settings loaded. Device-only assignments preserved.",
                "Ajustes carregados. Funções exclusivas do mouse foram preservadas."));
            Save();
            if (automatico != null && atualizarCarga)
            {
                bateriaAuto.Start();
                Dispatcher.UIThread.Post(() => _ = CargaAutomaticaAsync());
            }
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

    void PararAutomatico()
    {
        pausaEnvio.Stop();
        bateriaAuto.Stop();
        falhasCarga = 0;
        bateriaAuto.Interval = TimeSpan.FromMinutes(1);
        iniciouPelaPorta = false;
        atualizarCarga = false;
        automatico = null;
        AtualizarAutomatico();
        AtualizarEstadoPerfil();
    }

    void Agendar(Parte partes, int botoes, Action<Profile>? ajuste)
    {
        if (automatico == null) return;
        if (!Data.Real || !observando)
        {
            PararAutomatico();
            return;
        }
        if (P != automatico.Perfil)
        {
            // A autorização permanente pertence à conexão vinculada. A sessão manual
            // e a permissão de macros continuam limitadas ao perfil original.
            if (!iniciouPelaPorta || !Data.AutoConnect || enviandoAuto ||
                perfilLido is not { } leitura || !Usb.Marcado(leitura.Alvo) || !sessao.Reconhece(leitura.Alvo))
            {
                PararAutomatico();
                return;
            }
            // Trocar, excluir ou importar um perfil não aplica seus valores.
            // Descartar também a fila anterior para não misturar duas edições.
            pausaEnvio.Stop();
            automatico = new(P, leitura.Perfil, false, null);
            AtualizarAutomatico();
            return;
        }
        automatico.Editar(partes, botoes, ajuste);
        if (!automatico.Pendente) return;
        pausaEnvio.Stop();
        pausaEnvio.Start();
        AtualizarAutomatico();
    }

    async Task FecharAposEnvio()
    {
        await Task.Yield();
        await EnviarEdicoesAsync();
        if (automatico?.Pendente != true && !enviandoAuto && !Modal.IsVisible) Close();
    }

    async Task EnviarEdicoesAsync()
    {
        if (ocupadoPerfil || consultandoBateria || Modal.IsVisible || diagnostico != null || recording) return;
        pausaEnvio.Stop();
        var fila = automatico;
        if (fila == null || !fila.Pendente) return;
        if (!observando || !Data.Real || fila.Perfil != P || perfilLido is not { } leitura ||
            !Usb.Marcado(leitura.Alvo) || !HidLinux.MesmoMouse(leitura.Alvo, Usb.Visiveis) ||
            (iniciouPelaPorta && !sessao.Reconhece(leitura.Alvo)))
        {
            PararAutomatico();
            return;
        }
        bool iniciou = false;
        try
        {
            var pedido = fila.Preparar(store.DirectoryPath);
            if (pedido == null) return;
            iniciou = enviandoAuto = ocupadoPerfil = true;
            AtualizarAutomatico();
            var conferido = await sessao.PerfilAsync(leitura.Alvo, CancellationToken.None, pedido, iniciouPelaPorta);
            if (automatico != fila || !observando) return;
            perfilLido = new(leitura.Alvo, conferido, DateTime.Now);
            fila.Concluir(pedido, conferido);
        }
        catch (InvalidDataException e) when (!iniciou)
        {
            Toast(e.Message);
        }
        catch (Exception e)
        {
            perfilLido = null;
            PararAutomatico();
            Toast(T("Auto-save stopped. ", "Envio automático interrompido. ") + e.Message);
        }
        finally
        {
            enviandoAuto = ocupadoPerfil = false;
            AtualizarAutomatico();
            AtualizarEstadoPerfil();
        }
    }
}

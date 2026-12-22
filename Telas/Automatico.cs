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
    bool enviandoAuto;
    bool atualizarCarga;

    async Task CargaAutomaticaAsync()
    {
        if (!atualizarCarga || !observando || !IsVisible || automatico is not { Pendente: false } ||
            perfilLido is not { } leitura || ocupadoPerfil || consultandoBateria || Modal.IsVisible ||
            diagnostico != null || recording || !Usb.Marcado(leitura.Alvo) ||
            !HidLinux.MesmoReceptor(leitura.Alvo, Usb.Visiveis)) return;
        consultandoBateria = true;
        try { await sessao.ConsultarBateriaAsync(leitura.Alvo, CancellationToken.None); }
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
                Toast(T("Auto-save off. Pending edits stay on this computer.",
                    "Gravação automática desativada. Edições pendentes ficam no computador."));
            }
            else PermitirAutomatico(alvo);
        });
        botao.Name = "AutoMouse";
        chaveAutomatica = At(Top, botao, 222, 73, 251, 29);
        statusAutomatico = Put(Top, "", 219, 103, 257, 20, 12, true);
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
            { Macros: true } => T("Settings and macros • 2.4 GHz", "Ajustes e macros • 2,4 GHz"),
            _ => T("Settings • No macro transfers", "Ajustes • Sem envio de macros")
        };
        statusAutomatico.Foreground = automatico is { Locais: not 0 } ? Brush.Parse("#FFB39D") : Brush.Parse("#D5D5D5");
    }

    void PermitirAutomatico(DispositivoUsb alvo)
    {
        var painel = Dialog(T("Auto-save to mouse", "Gravação automática no mouse"), 640, 370);
        confirmandoReceptor = alvo;
        modalCleanup = () => confirmandoReceptor = null;
        Put(painel, $"M999 Ultra    •    2.4 GHz    •    {alvo.VidPid}    •    USB {alvo.Porta}", 24, 55, 595, 24);
        Put(painel, T("First we read the mouse. Only subsequent edits to this profile are sent.",
            "Primeiro vamos ler o mouse. Só as próximas edições deste perfil serão enviadas."), 24, 86, 593, 24);
        Put(painel, T("Switching profiles or disconnecting the receiver stops auto-save.",
            "Trocar o perfil ou desconectar o receptor interrompe o envio automático."), 24, 110, 593, 24);
        bool incluir = false, carga = true;
        var ativar = Btn(T("Read and enable", "Ler e ativar"), () =>
        {
            EndDialog();
            if (!observando || !HidLinux.MesmoReceptor(alvo, Usb.Visiveis)) return;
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
        var bateria = Check(T("Refresh battery once a minute while the window is open.",
            "Atualizar a bateria a cada minuto com a janela aberta."), true, valor => carga = valor);
        bateria.Name = "AutoBattery";
        At(painel, bateria, 24, 247, 597, 30);
        At(painel, Rule(), 24, 294, 590, 1);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 320, 314, 132, 34);
        At(painel, ativar, 466, 314, 148, 34);
    }

    void IniciarComLeitura(DispositivoUsb alvo, PerfilMouse dados, bool? incluir)
    {
        var copia = incluir == true ? BancoEnviado.Buscar(store.DirectoryPath, dados) : null;
        void Usar(BancoEnviado? fonte)
        {
            if (!observando || !Usb.Marcado(alvo) || !HidLinux.MesmoReceptor(alvo, Usb.Visiveis)) return;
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
            else if (!dados.BotoesConhecidos) Toast(T("Settings loaded. Device-only assignments preserved.",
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
        confirmandoReceptor = alvo;
        modalCleanup = () => confirmandoReceptor = null;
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
        atualizarCarga = false;
        automatico = null;
        AtualizarAutomatico();
        AtualizarEstadoPerfil();
    }

    void Agendar(Parte partes, int botoes)
    {
        if (automatico == null) return;
        if (P != automatico.Perfil || !Data.Real || !observando)
        {
            PararAutomatico();
            return;
        }
        automatico.Editar(partes, botoes);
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
            !Usb.Marcado(leitura.Alvo) || !HidLinux.MesmoReceptor(leitura.Alvo, Usb.Visiveis))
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
            var conferido = await sessao.PerfilAsync(leitura.Alvo, CancellationToken.None, pedido);
            if (automatico != fila || !observando) return;
            perfilLido = new(leitura.Alvo, conferido, DateTime.Now);
            fila.Concluir(pedido, conferido);
            Toast(pedido.ConfirmarBanco && conferido.TemMacros
                ? T("Macro transfer accepted. Button links verified.", "Envio de macros aceito. Vínculos conferidos no mouse.")
                : T("Saved and verified on the mouse.", "Gravado e conferido no mouse."));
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

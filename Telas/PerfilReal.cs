using Avalonia.Controls;
using Avalonia.Media;

namespace M999;

public partial class MainWindow
{
    private sealed record UltimoPerfil(DispositivoUsb Alvo, PerfilMouse Perfil, DateTime Hora);
    private UltimoPerfil? perfilLido;
    private TextBlock? estadoPerfil;
    private bool ocupadoPerfil, gravandoMouse;

    private void ControlesDoMouse(DispositivoUsb d)
    {
        void Abrir(bool comparar)
        {
            if (consultandoBateria || ocupadoPerfil || Modal.IsVisible || recording || diagnostico != null) return;
            if (automatico?.Pendente == true) return;
            PararAutomatico();
            if (Usb.Marcado(d)) _ = LerAjustesAsync(d, comparar);
            else ConfirmarUsb(d, comparar);
        }
        // Separado de Sidebar para que uma leitura de bateria não recrie o campo de nome.
        var ler = Btn(T("Read mouse", "Ler do mouse"), () => Abrir(false));
        ler.Name = "ReadMouse";
        ler.BorderBrush = Brush.Parse("#777777");
        At(ProfileUsb, ler, 0, 4, 185, 30);
        if (HidLinux.ReceptorApto(d))
        {
            var aplicar = Btn(T("Apply to mouse", "Aplicar no mouse"), () => Abrir(true));
            aplicar.Name = "ApplyMouse";
            aplicar.BorderBrush = ler.BorderBrush;
            At(ProfileUsb, aplicar, 0, 40, 185, 30);
        }
        else
            Put(ProfileUsb, T("USB • Read only", "USB • Somente leitura"), 0, 40, 185, 30, 13, true);
        estadoPerfil = Label("", 12, true);
        estadoPerfil.Name = "ConfirmedProfile";
        At(ProfileUsb, new Border { Child = estadoPerfil }, 0, 73, 185, 48);
        estadoPerfil.Foreground = Brush.Parse("#D5D5D5");
        AtualizarEstadoPerfil();
    }

    private void AtualizarEstadoPerfil()
    {
        if (!Data.Real || estadoPerfil == null) return;
        // Mostrar apenas a última resposta conferida, inclusive se o perfil local divergir.
        if (perfilLido is { } confirmado)
        {
            var gravado = confirmado.Perfil.Carregar(new Profile());
            var resumo = T("Last read at ", "Última leitura às ") + confirmado.Hora.ToString("HH:mm:ss") +
                $"   •   Dpi{gravado.Active + 1}   •   {gravado.Dpi[gravado.Active]} DPI   •   {gravado.Rate} Hz";
            ToolTip.SetTip(estadoPerfil, string.Join("\n", resumo, LinhaPerfil(gravado, Parte.Desempenho),
                T("Forward", "Avançar") + " → " + NomeAtribuicao(gravado.Keys[3]),
                T("Back", "Voltar") + " → " + NomeAtribuicao(gravado.Keys[4])));
            if (automatico != null)
            {
                estadoPerfil.Text = T("On the mouse", "No mouse") +
                    $"\n{gravado.Dpi[gravado.Active]} DPI  •  {gravado.Rate} Hz";
                return;
            }
        }
        else ToolTip.SetTip(estadoPerfil, null);
        estadoPerfil.Text = perfilLido switch
        {
            null => T("Local profile", "Perfil local"),
            var leitura when leitura.Perfil.Diferencas(P) != Parte.Nenhuma => T("Local changes", "Alterações locais"),
            var leitura when !leitura.Perfil.BotoesConhecidos => T("Device bindings preserved", "Vínculos preservados"),
            var leitura => T("Read at ", "Leitura às ") + leitura.Hora.ToString("HH:mm:ss")
                + $"\n{P.Dpi[P.Active]} DPI  •  {P.Rate} Hz"
        };
    }

    private async Task LerAjustesAsync(DispositivoUsb alvo, bool comparar, bool? incluirMacros = null)
    {
        if (ocupadoPerfil || !Usb.Marcado(alvo) ||
            ((comparar || incluirMacros.HasValue) && !HidLinux.ReceptorApto(alvo))) return;
        ocupadoPerfil = true;
        using var janela = new CancellationTokenSource();
        var tela = Dialog(T("M999 Ultra settings", "Ajustes do M999 Ultra"), 442, 112);
        Put(tela, T("Reading the mouse…", "Lendo o mouse…"), 20, 52, 400, 38);
        modalCleanup = janela.Cancel;
        try
        {
            var dados = await sessao.PerfilAsync(alvo, janela.Token);
            if (janela.IsCancellationRequested || !observando) return;
            modalCleanup = null;
            EndDialog();
            perfilLido = new(alvo, dados, DateTime.Now);
            AtualizarEstadoPerfil();
            if (comparar)
            {
                RevisarAjustes(alvo, dados);
                return;
            }

            IniciarComLeitura(alvo, dados, incluirMacros);
        }
        catch (OperationCanceledException)
        {
            if (!janela.IsCancellationRequested) FalhaDePerfil("Consulta interrompida. Confira a conexão USB.");
        }
        catch (Exception e)
        {
            if (!janela.IsCancellationRequested) FalhaDePerfil(e.Message);
        }
        finally { ocupadoPerfil = false; }
    }

    private static byte[] ExportarComNome(Profile p, string nome)
    {
        var copia = Store.Copy(p);
        copia.Name = nome;
        return Store.Export(copia);
    }

    private void FalhaDePerfil(string mensagem)
    {
        perfilLido = null;
        AtualizarEstadoPerfil();
        EndDialog();
        Toast(mensagem);
    }

    private string LinhaPerfil(Profile p, Parte parte)
    {
        string Luz() => !Data.Portuguese ? p.Led : p.Led switch
        {
            "Breath" => "Respiração", "Steady" => "Fixa", _ => "Desligada"
        };
        return parte switch
        {
            Parte.Dpi => string.Join("  /  ", p.Dpi.Select((valor, i) =>
                (i == p.Active ? "● " : "") + Profile.DpiEfetivo(valor) + (p.Enabled[i] ? "" : " ×"))),
            Parte.Taxa => p.Rate + " Hz",
            Parte.Desempenho => $"BT {p.Sleep[0]}/{p.Sleep[1]} min   •   2.4G {p.Sleep[2]}/{p.Sleep[3]} min   •   {p.Debounce} ms   •   {Luz()}",
            _ => string.Join("  /  ", p.Keys.Select(NomeAtribuicao))
        };
    }

    private string NomeAtribuicao(Binding b) => b.Type switch
    {
        Mode.Fire => $"{b.Count} × {b.Interval} ms",
        Mode.Mouse => NomeBotao(Array.IndexOf(Profile.MouseKeys, b.Value)),
        Mode.Macro => b.Release == ReleaseMode.Counted ? $"{b.Value} × {b.Count}" : $"{b.Value} ({NomesModos[(int)b.Release]})",
        Mode.Preserved when b.Value.StartsWith("70") || b.Value.StartsWith("71") =>
            T("Onboard macro", "Macro do mouse") + " " + (Convert.ToInt32(b.Value.Substring(2, 2), 16) + 1),
        Mode.Preserved => T("Unknown", "Desconhecida") + " " + b.Value,
        Mode.SystemKey => T("System", "Sistema") + " • " + NomesSistema[Array.IndexOf(Profile.SystemKeys, b.Value)],
        Mode.Media => NomesMidia[Array.IndexOf(Profile.MediaMenu, b.Value)],
        Mode.Office => NomesEscritorio[Array.IndexOf(Profile.OfficeKeys, b.Value)],
        Mode.Disabled => T("Disabled", "Desativado"),
        _ => b.Value
    };

    private void RevisarAjustes(DispositivoUsb alvo, PerfilMouse antes)
    {
        var proposto = Store.Copy(P);
        var atual = antes.Carregar(proposto);
        var diferencas = antes.Diferencas(proposto);
        if (diferencas == Parte.Nenhuma)
        {
            Toast(!antes.BotoesConhecidos ? T("Settings match. Device-only assignments preserved.",
                "Ajustes iguais. Funções exclusivas do mouse preservadas.") :
                T("The mouse already has these settings.", "O mouse já está com esses ajustes."));
            return;
        }

        int[] alterados = Enumerable.Range(0, 5).Where(i => antes.Diferente(i, proposto.Keys[i])).ToArray();
        bool temMacro = alterados.Any(i => proposto.Keys[i].Type == Mode.Macro);
        int altura = 202 + 72 * System.Numerics.BitOperations.PopCount((uint)(diferencas & ~Parte.Botoes))
            + 31 * alterados.Length + (temMacro ? 45 : 0);
        var painel = Dialog(T("Apply to mouse", "Aplicar no mouse") + "   •   " + proposto.Name, 744, altura);
        confirmandoUsb = alvo;
        modalCleanup = () => confirmandoUsb = null;
        Put(painel, T("Select what you want to write. All other settings will be kept.",
            "Marque o que quer gravar no mouse. Os outros ajustes serão mantidos."), 22, 52, 700, 26, 14);
        Parte marcadas = Parte.Nenhuma;
        int selecao = 0;
        bool bancoAceito = false;
        bool EnviaMacro() => alterados.Any(i => (selecao & (1 << i)) != 0 && proposto.Keys[i].Type == Mode.Macro);
        var gravar = Btn(T("Confirm and write", "Confirmar e gravar"), () =>
        {
            if (marcadas != Parte.Nenhuma && !ocupadoPerfil && (!EnviaMacro() || bancoAceito))
                _ = GravarAjustesAsync(alvo, new(antes, proposto, marcadas, store.DirectoryPath, selecao, bancoAceito));
        });
        gravar.IsEnabled = false;
        TextBlock? aviso = null;
        void Conferir()
        {
            gravar.IsEnabled = false;
            if (aviso == null) return;
            try
            {
                if (marcadas != Parte.Nenhuma) antes.Planejar(proposto, marcadas, selecao);
                bool pendente = EnviaMacro() && !bancoAceito;
                bool energia = alterados.Any(i => (selecao & (1 << i)) != 0 && proposto.Keys[i].Type == Mode.SystemKey);
                bool remover = alterados.Any(i => (selecao & (1 << i)) != 0 && antes.VinculoMacro(i));
                aviso.Text = pendente ? T("Confirm the macro bank replacement above.", "Confirme a substituição do banco de macros acima.")
                    : energia ? T("The selected button can control system power. Avoid pressing it while testing.",
                        "O botão selecionado controla a energia do computador. Evite pressioná-lo no teste.")
                    : remover ? T("Removing a macro binding cannot be undone by importing the backup.",
                        "Importar a cópia não restaura o vínculo da macro que você vai remover.")
                    : T("Experimental write. Keep the mouse awake and connected.",
                        "Gravação experimental. Mantenha o mouse acordado e conectado.");
                gravar.IsEnabled = marcadas != Parte.Nenhuma && !pendente;
            }
            catch (InvalidDataException e) { aviso.Text = e.Message; }
            ToolTip.SetTip(aviso, aviso.Text);
        }
        int y = 86;
        void Grupo(Parte parte, string titulo)
        {
            if (!diferencas.HasFlag(parte)) return;
            At(painel, Rule(Brush.Parse("#383838")), 22, y, 698, 1);
            var marcar = Check(titulo, false, ativo =>
            {
                if (ativo) marcadas |= parte;
                else marcadas &= ~parte;
                Conferir();
            });
            At(painel, marcar, 22, y + 17, 158, 36);
            void Linha(string texto, int altura, bool destaque)
            {
                var linha = Put(painel, texto, 182, y + altura, 536, 25, 13);
                linha.Foreground = destaque ? Brushes.White : Brush.Parse("#B9B9B9");
                ToolTip.SetTip(linha, texto);
            }
            Linha(T("Mouse    ", "Mouse    ") + LinhaPerfil(atual, parte), 9, false);
            try
            {
                _ = antes.Alterar(proposto, parte);
                Linha(T("Profile    ", "Perfil      ") + LinhaPerfil(proposto, parte), 35, true);
            }
            catch (InvalidDataException e)
            {
                marcar.IsEnabled = false;
                Linha(e.Message, 35, true);
            }
            y += 72;
        }
        Grupo(Parte.Dpi, "DPI");
        Grupo(Parte.Taxa, T("USB rate", "Taxa USB"));
        Grupo(Parte.Desempenho, T("Performance", "Desempenho"));
        foreach (int i in alterados)
        {
            int bit = 1 << i;
            var b = proposto.Keys[i];
            var botao = Check(NomeBotao(i), false, marcado =>
            {
                if (marcado) selecao |= bit;
                else selecao &= ~bit;
                if (selecao != 0) marcadas |= Parte.Botoes;
                else marcadas &= ~Parte.Botoes;
                Conferir();
            });
            botao.Name = "WriteButton" + i;
            At(painel, botao, 22, y, 156, 30);
            string resumo = NomeAtribuicao(atual.Keys[i]) + "  →  " + NomeAtribuicao(b);
            try
            {
                if (atual.Keys[i].Type == Mode.Preserved && !antes.VinculoMacro(i))
                    throw new InvalidDataException(T("Unknown assignment protected", "Função desconhecida protegida"));
                if (b.Type == Mode.Macro)
                {
                    if (antes.TemMacros)
                        throw new InvalidDataException(T("Remove the previous macro bindings first", "Remova os vínculos de macro anteriores primeiro"));
                    if (!antes.BotoesConhecidos)
                        throw new InvalidDataException(T("Unknown assignment protected", "Função desconhecida protegida"));
                    _ = new MacrosMouse().Vincular(proposto, b);
                }
                else if (!ComandosMouse.Suporta(b))
                    throw new InvalidDataException(T("Local only", "Apenas local"));
            }
            catch (InvalidDataException e)
            {
                botao.IsEnabled = false;
                resumo += " • " + e.Message;
            }
            var linha = Put(painel, resumo, 182, y, 536, 30);
            if (!botao.IsEnabled || b.Type == Mode.SystemKey || antes.VinculoMacro(i))
                linha.Foreground = Brush.Parse("#FFB39D");
            ToolTip.SetTip(linha, resumo);
            y += 31;
        }
        if (temMacro)
        {
            var aceitar = Check(T("Replace inactive macros. Previous events cannot be read or backed up.",
                "Substituir macros inativas. Não é possível ler nem copiar os eventos anteriores."), false,
                ativo => { bancoAceito = ativo; Conferir(); });
            aceitar.Name = "ConfirmMacroBank";
            aceitar.IsEnabled = !antes.TemMacros && antes.BotoesConhecidos;
            At(painel, aceitar, 22, y + 6, 698, 34);
            y += 45;
        }
        Put(painel, T("The app backs up the profile and bindings before writing and reads them back afterwards.",
            "O app fará uma cópia do perfil e dos botões antes de gravar e vai relê-los depois."), 22, y + 5, 696, 24, 13);
        aviso = Put(painel, "", 22, y + 29, 696, 25, 13);
        aviso.Foreground = Brush.Parse("#FFB39D");
        Conferir();
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 426, altura - 50, 120, 32);
        At(painel, gravar, 559, altura - 50, 160, 32);
    }

    private async Task GravarAjustesAsync(DispositivoUsb alvo, Aplicacao pedido)
    {
        if (ocupadoPerfil || !Usb.Marcado(alvo) || !observando || !HidLinux.MesmoReceptor(alvo, Usb.Visiveis))
        {
            FalhaDePerfil("A conexão mudou. Consulte o mouse novamente.");
            return;
        }
        var tela = Dialog(T("Applying settings", "Aplicando ajustes"), 470, 116);
        tela.IsEnabled = false;
        Put(tela, T("Writing and checking. Keep your mouse connected.",
            "Gravando e conferindo. Mantenha o mouse conectado."), 20, 51, 430, 41);
        gravandoMouse = ocupadoPerfil = true;
        try
        {
            var conferido = await sessao.PerfilAsync(alvo, CancellationToken.None, pedido);
            perfilLido = new(alvo, conferido, DateTime.Now);
            bool enviouMacro = pedido.ConfirmarBanco && Enumerable.Range(0, 5).Any(i =>
                ((pedido.Botoes ?? 0) & (1 << i)) != 0 && pedido.Destino.Keys[i].Type == Mode.Macro);
            if (enviouMacro) BancoEnviado.Criar(conferido, pedido.Destino).Guardar(store.DirectoryPath);
            Toast(enviouMacro
                ? T("Macro transfer acknowledged. Bindings verified. Event playback is unverified.",
                    "Envio da macro aceito. Vínculos conferidos. A execução dos eventos não foi verificada.")
                : T("Settings written and verified on the mouse.", "Ajustes gravados e conferidos no mouse."));
        }
        catch (Exception e)
        {
            perfilLido = null;
            Toast(e.Message);
        }
        finally
        {
            gravandoMouse = ocupadoPerfil = false;
            EndDialog();
            AtualizarEstadoPerfil();
        }
    }
}

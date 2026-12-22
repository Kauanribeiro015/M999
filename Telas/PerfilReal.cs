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
            if (Usb.Marcado(d)) _ = LerAjustesAsync(d, comparar);
            else ConfirmarReceptor(d, comparar);
        }
        // Separado de Sidebar para que uma leitura de bateria não recrie o campo de nome.
        var ler = Btn(T("Read mouse", "Ler do mouse"), () => Abrir(false));
        var aplicar = Btn(T("Apply to mouse", "Aplicar no mouse"), () => Abrir(true));
        ler.Name = "ReadMouse";
        aplicar.Name = "ApplyMouse";
        ler.BorderBrush = aplicar.BorderBrush = Brush.Parse("#777777");
        At(ProfileUsb, ler, 0, 4, 185, 30);
        At(ProfileUsb, aplicar, 0, 40, 185, 30);
        estadoPerfil = Put(ProfileUsb, "", 0, 73, 185, 48, 12, true);
        estadoPerfil.Foreground = Brush.Parse("#D5D5D5");
        AtualizarEstadoPerfil();
    }

    private void AtualizarEstadoPerfil()
    {
        if (!Data.Real || estadoPerfil == null) return;
        estadoPerfil.Text = perfilLido switch
        {
            null => T("Local profile", "Perfil local"),
            var leitura when leitura.Perfil.Diferencas(P) != Parte.Nenhuma => T("Local changes", "Alterações locais"),
            var leitura when !leitura.Perfil.BotoesConhecidos => T("Local button mappings", "Botões do perfil local"),
            var leitura => T("Read at ", "Leitura às ") + leitura.Hora.ToString("HH:mm:ss")
                + $"\n{P.Dpi[P.Active]} DPI  •  {P.Rate} Hz"
        };
    }

    private async Task LerAjustesAsync(DispositivoUsb alvo, bool comparar)
    {
        if (ocupadoPerfil || !Usb.Marcado(alvo)) return;
        ocupadoPerfil = true;
        using var janela = new CancellationTokenSource();
        var tela = Dialog(T("M999 Ultra settings", "Ajustes do M999 Ultra"), 442, 112);
        Put(tela, T("Reading the mouse…", "Lendo o mouse…"), 20, 52, 400, 38);
        modalCleanup = janela.Cancel;
        try
        {
            var dados = await sessao.PerfilAsync(alvo, janela.Token);
            if (janela.IsCancellationRequested || !observando) return;
            EndDialog();
            perfilLido = new(alvo, dados, DateTime.Now);
            AtualizarEstadoPerfil();
            if (comparar)
            {
                RevisarAjustes(alvo, dados);
                return;
            }

            var lido = dados.Carregar(P);
            if (dados.Diferencas(P) != Parte.Nenhuma)
            {
                // Preserva as edições locais. Uma segunda leitura idêntica não cria duplicatas.
                var igual = Data.Profiles.FirstOrDefault(p => p.Name.StartsWith("M999 Ultra", StringComparison.Ordinal)
                    && Store.Export(p).AsSpan().SequenceEqual(ExportarComNome(lido, p.Name)));
                if (igual == null)
                    store.Add(lido, Store.Unique("M999 Ultra", Data.Profiles.Select(p => p.Name)));
                else Data.Current = Data.Profiles.IndexOf(igual);
                macroIndex = rowIndex = -1;
            }
            Draw();
            if (!dados.BotoesConhecidos)
                Toast(T("Settings loaded. Unrecognized buttons kept local.",
                    "Ajustes carregados. Os botões têm funções desconhecidas e continuam no perfil local."));
            Save();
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
        string Nome(Binding b)
        {
            if (b.Type == Mode.Fire) return $"{b.Count} × {b.Interval} ms";
            if (b.Type == Mode.Macro && b.Release == ReleaseMode.Counted) return $"{b.Value} × {b.Count}";
            if (!Data.Portuguese || b.Type != Mode.Mouse) return b.Value;
            return b.Value switch
            {
                "LB" => "Esq.", "RB" => "Dir.", "MB" => "Meio",
                "Forward" => "Avançar", "Backward" => "Voltar", _ => b.Value
            };
        }
        return parte switch
        {
            Parte.Dpi => string.Join("  /  ", p.Dpi.Select((valor, i) =>
                (i == p.Active ? "● " : "") + valor + (p.Enabled[i] ? "" : " ×"))),
            Parte.Taxa => p.Rate + " Hz",
            Parte.Desempenho => $"BT {p.Sleep[0]}/{p.Sleep[1]} min   •   2.4G {p.Sleep[2]}/{p.Sleep[3]} min   •   {p.Debounce} ms   •   {Luz()}",
            _ => string.Join("  /  ", p.Keys.Select(Nome))
        };
    }

    private void RevisarAjustes(DispositivoUsb alvo, PerfilMouse antes)
    {
        var proposto = Store.Copy(P);
        var atual = antes.Carregar(proposto);
        var diferencas = antes.Diferencas(proposto);
        if (diferencas == Parte.Nenhuma)
        {
            Toast(!antes.BotoesConhecidos ? T("Settings match. Button mappings are local only.",
                "Ajustes iguais. Os botões têm funções incompatíveis e ficam locais.") :
                T("The mouse already has these settings.", "O mouse já está com esses ajustes."));
            return;
        }

        int altura = 202 + 72 * System.Numerics.BitOperations.PopCount((uint)diferencas);
        var painel = Dialog(T("Apply to mouse", "Aplicar no mouse") + "   •   " + proposto.Name, 744, altura);
        confirmandoReceptor = alvo;
        modalCleanup = () => confirmandoReceptor = null;
        Put(painel, T("Select what you want to write. All other settings will be kept.",
            "Marque o que quer gravar no mouse. Os outros ajustes serão mantidos."), 22, 52, 700, 26, 14);
        Parte marcadas = Parte.Nenhuma;
        var gravar = Btn(T("Confirm and write", "Confirmar e gravar"), () =>
        {
            if (marcadas != Parte.Nenhuma && !ocupadoPerfil)
                _ = GravarAjustesAsync(alvo, new(antes, proposto, marcadas, store.DirectoryPath));
        });
        gravar.IsEnabled = false;
        int y = 86;
        void Grupo(Parte parte, string titulo)
        {
            if (!diferencas.HasFlag(parte)) return;
            At(painel, Rule(Brush.Parse("#383838")), 22, y, 698, 1);
            var marcar = Check(titulo, false, ativo =>
            {
                if (ativo) marcadas |= parte;
                else marcadas &= ~parte;
                gravar.IsEnabled = marcadas != Parte.Nenhuma;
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
        Grupo(Parte.Botoes, T("Buttons", "Botões"));
        Put(painel, antes.BotoesConhecidos ? T("A backup of supported settings will be saved on your PC.",
            "Uma cópia dos ajustes compatíveis será salva no computador.") :
            T("Unknown button assignments will be kept.", "O mouse tem botões incompatíveis. Eles serão preservados."),
            22, y + 5, 696, 24, 13);
        Put(painel, T("Experimental write. Keep the mouse awake and connected.",
            "Gravação experimental. Mantenha o mouse acordado e conectado."), 22, y + 29, 696, 25, 13)
            .Foreground = Brush.Parse("#FFB39D");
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
            Toast(T("Settings written and verified on the mouse.", "Ajustes gravados e conferidos no mouse."));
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

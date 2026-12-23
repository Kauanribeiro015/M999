using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    public static void TestarPerfilCabo(string temp, string fotos, Action<bool, string> check)
    {
        var mouse = new MouseTeste { Online = false };
        var cabo = TestesBateria.Cabo(TestesBateria.Receptor());
        var presente = cabo;
        int bateria = 0;
        var sessao = new SessaoUsb(() => [presente])
        {
            PortaVinculada = _ => true, TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) => { Interlocked.Increment(ref bateria); return null; }
        };
        var loja = new Store(Path.Combine(temp, "perfil-cabo"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        var local = loja.Data.Selected;
        local.Dpi[1] = 1100;
        var tela = new MainWindow(loja, sessao);
        var modal = tela.FindControl<Grid>("Modal")!;
        var painel = tela.FindControl<Canvas>("ProfileUsb")!;
        var topo = tela.FindControl<Canvas>("Top")!;
        bool SomenteLeitura() => painel.Children.OfType<Button>().SingleOrDefault()?.Name == "ReadMouse" &&
            !topo.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "AutoMouse") &&
            painel.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "USB • Somente leitura");
        void Ler()
        {
            var botao = painel.Children.OfType<Button>().Single(b => b.Name == "ReadMouse");
            var ponto = botao.TranslatePoint(new Point(50, 15), tela)!.Value;
            Clicar(tela, (int)ponto.X, (int)ponto.Y);
        }
        tela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar && SomenteLeitura()) &&
                !sessao.Reconhece(cabo) && !painel.IsVisible && mouse.Comandos.Count == 0,
                "USB direto • nem a porta vinculada autoriza o cabo ou inicia gravação automática");
            F8(tela);
            tela.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            tela.KeyRelease(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
            check(painel.IsVisible && SomenteLeitura() && !modal.IsVisible && bateria == 0,
                "USB direto • F8 revela só a leitura, F7 não consulta o cabo");
            Ler();
            check(modal.IsVisible && mouse.Comandos.Count == 0 &&
                modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("EVISION por cabo") == true),
                "USB direto • mostra identidade e exige confirmação antes de qualquer pacote");
            Captura(tela, fotos, "M999-Cabo-Confirmar");
            Clicar(tela, 291, 340);
            Clicar(tela, 650, 386);
            check(Esperar(() => !modal.IsVisible && loja.Data.Selected.Dpi[1] == 800) && SomenteLeitura() &&
                loja.Data.Profiles.Count == 2 && local.Dpi[1] == 1100 && mouse.Comandos.Count == 26,
                "USB direto • duas leituras preenchem o perfil sem substituir as edições locais");
            Clicar(tela, 115, 261);
            Captura(tela, fotos, "M999-Cabo");
            Clicar(tela, 362, 321);
            check(loja.Data.Selected.Active == 3 && mouse.Dados[12] == 1, "USB direto • editar DPI só muda a cópia local");
            presente = cabo with { Instancia = cabo.Instancia + 1 };
            check(Esperar(() => sessao.Monitor.Ativo == null && sessao.Monitor.Visiveis.Single() == presente) &&
                !sessao.Monitor.Marcado(presente) && SomenteLeitura(), "USB direto • reconectar exige nova confirmação");
            Ler();
            presente = cabo;
            check(Esperar(() => !modal.IsVisible) && bateria == 0 && mouse.Comandos.Count == 26 && mouse.Escritas == 0,
                "USB direto • troca de cabo com o diálogo aberto cancela a confirmação e preserva o mouse");
        }
        finally { tela.Close(); }
    }
}

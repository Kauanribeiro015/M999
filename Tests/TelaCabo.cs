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
        bool vinculoCabo = false;
        int bateria = 0;
        var sessao = new SessaoUsb(() => [presente])
        {
            PortaVinculada = canal => canal.VidPid == "320f:226f" || vinculoCabo, TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (d, _) =>
            {
                Interlocked.Increment(ref bateria);
                return HidLinux.CaboApto(d) ? new CargaUsb(86, true, DateTimeOffset.Now)
                    : new CargaUsb(53, false, DateTimeOffset.Now);
            }
        };
        var loja = new Store(Path.Combine(temp, "perfil-cabo"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        var local = loja.Data.Selected;
        local.Dpi[1] = 1100;
        var tela = new MainWindow(loja, sessao);
        var modal = tela.FindControl<Grid>("Modal")!;
        var painel = tela.FindControl<Canvas>("ProfileUsb")!;
        var topo = tela.FindControl<Canvas>("Top")!;
        bool Controles() => painel.Children.OfType<Button>().Select(b => b.Name).SequenceEqual(["ReadMouse", "ApplyMouse"]) &&
            topo.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "AutoMouse");
        bool Confere(int dpi) => painel.GetVisualDescendants().OfType<TextBlock>()
            .Any(t => t.Text == $"No mouse\n{dpi} DPI  •  1000 Hz");
        void Ler()
        {
            var botao = painel.Children.OfType<Button>().Single(b => b.Name == "ReadMouse");
            var ponto = botao.TranslatePoint(new Point(50, 15), tela)!.Value;
            Clicar(tela, (int)ponto.X, (int)ponto.Y);
        }
        void F7()
        {
            tela.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            tela.KeyRelease(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        tela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar && Controles()) &&
                !sessao.Reconhece(cabo) && !painel.IsVisible && mouse.Comandos.Count == 0,
                "USB direto • vínculo do receptor não autoriza o cabo na mesma porta");
            F8(tela);
            F7();
            check(painel.IsVisible && Controles() && modal.IsVisible && bateria == 0 &&
                modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Bateria do M999 Ultra"),
                "USB direto • F7 pede confirmação antes de consultar o cabo");
            Clicar(tela, 525, 386);
            check(!modal.IsVisible && bateria == 0, "USB direto • cancelar não envia o pedido");
            Ler();
            check(modal.IsVisible && mouse.Comandos.Count == 0 &&
                modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("EVISION por cabo") == true),
                "USB direto • mostra identidade e exige confirmação antes de qualquer pacote");
            Captura(tela, fotos, "M999-Cabo-Confirmar");
            Clicar(tela, 291, 340);
            Clicar(tela, 650, 386);
            check(Esperar(() => !modal.IsVisible && loja.Data.Selected.Dpi[1] == 800) && Controles() &&
                loja.Data.Profiles.Count == 2 && local.Dpi[1] == 1100 && mouse.Comandos.Count == 26,
                "USB direto • duas leituras preenchem o perfil sem substituir as edições locais");
            Clicar(tela, 115, 261);
            Clicar(tela, 362, 321);
            check(loja.Data.Selected.Active == 3 && mouse.Dados[12] == 1, "USB direto • sem ativar só muda a cópia local");
            Clicar(tela, 300, 87);
            check(modal.IsVisible && modal.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Name == "AutoBattery").IsChecked == true &&
                modal.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "StartAuto").IsEnabled &&
                !modal.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Name == "RememberAuto").IsEnabled &&
                mouse.Comandos.Count == 26 && bateria == 0,
                "USB direto • a leitura anterior não autoriza gravações nem vincula o cabo");
            Clicar(tela, 720, 466);
            check(Esperar(() => !modal.IsVisible && Confere(800) && sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 86 &&
                tela.EstadoBandeja.Contains("86% • Carregando")) && bateria == 1 && mouse.Escritas == 0,
                "USB direto • ativar relê o mouse e a bateria sem aplicar o perfil local");
            Captura(tela, fotos, "M999-Cabo");
            F8(tela);
            int antesF7 = mouse.Comandos.Count;
            var hora = sessao.Monitor.Ativo!.BateriaCabo!.Hora;
            F7();
            check(Esperar(() => sessao.Monitor.Ativo?.BateriaCabo?.Hora > hora) && bateria == 2 &&
                mouse.Comandos.Count == antesF7, "USB direto • F7 com F8 oculto atualiza apenas a bateria");
            Clicar(tela, 362, 275);
            check(Esperar(() => Confere(1600)) && !painel.IsVisible && mouse.Escritas == 6,
                "USB direto • F8 oculto grava o nível 3 e confere 1600 DPI");
            Clicar(tela, 362, 230);
            check(Esperar(() => Confere(800)) && mouse.Escritas == 12, "USB direto • volta para 800 DPI");
            F8(tela);
            int total = mouse.Comandos.Count;
            Clicar(tela, 362, 321);
            presente = cabo with { Instancia = cabo.Instancia + 1 };
            check(Esperar(() => sessao.Monitor.Ativo == null && sessao.Monitor.Visiveis.Single() == presente) &&
                !sessao.Monitor.Marcado(presente) && Controles(), "USB direto • reconectar exige nova confirmação");
            Ler();
            presente = cabo;
            check(Esperar(() => !modal.IsVisible) && bateria == 2 && mouse.Comandos.Count == total && mouse.Escritas == 12,
                "USB direto • troca de cabo com o diálogo aberto cancela a confirmação e preserva o mouse");
            vinculoCabo = true;
            check(Esperar(() => Confere(800) && sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 86) &&
                mouse.Escritas == 12 && bateria == 3,
                "USB direto • vínculo liberado depois da conexão ativa a sessão sem gravar");
            Clicar(tela, 362, 275);
            vinculoCabo = false;
            check(Esperar(() => !Confere(800)) && mouse.Escritas == 12 && mouse.Dados[12] == 1,
                "USB direto • revogar acesso descarta o DPI pendente");
            presente = TestesBateria.Receptor() with { Instancia = cabo.Instancia + 2 };
            mouse.Online = true;
            check(Esperar(() => Confere(800) && sessao.Monitor.Ativo is { BateriaReceptor.Percentual: 53,
                BateriaCabo: null, Carregando: false }) && bateria == 4 && mouse.Escritas == 12,
                "USB direto • o receptor assume a sessão e consulta a própria bateria");
            presente = cabo with { Instancia = cabo.Instancia + 3 };
            mouse.Online = false;
            vinculoCabo = true;
            check(Esperar(() => sessao.Monitor.Marcado(presente) && Confere(800) &&
                sessao.Monitor.Ativo is { BateriaCabo.Percentual: 86, BateriaReceptor: null, Carregando: true }) &&
                bateria == 5 && mouse.Escritas == 12,
                "USB direto • voltar ao cabo relê o perfil sem reutilizar a bateria do receptor");
        }
        finally { tela.Close(); }

        // Verificar a porta de novo dentro da consulta, sem aguardar a próxima varredura.
        bool vinculada = false;
        int pedidos = 0;
        var acesso = new SessaoUsb(() => [cabo])
        {
            PortaVinculada = _ => vinculada,
            TransporteDeTeste = (_, _) =>
            {
                pedidos++;
                vinculada = false;
                return new CargaUsb(86, true, DateTimeOffset.Now);
            }
        };
        acesso.Monitor.Atualizar([cabo]);
        acesso.Confirmar(MonitorUsb.Chave(cabo), true);
        void Consultar()
        {
            var tarefa = acesso.ConsultarBateriaAsync(cabo, default, exigirVinculo: true);
            if (!Esperar(() => tarefa.IsCompleted)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
        }
        Consultar();
        check(pedidos == 0 && acesso.Monitor.Ativo?.Percentual == null,
            "USB direto • revogar o vínculo antes da consulta automática impede o envio");
        vinculada = true;
        Consultar();
        check(pedidos == 1 && acesso.Monitor.Ativo?.Percentual == null,
            "USB direto • perder o vínculo durante a consulta automática descarta a resposta");
    }
}

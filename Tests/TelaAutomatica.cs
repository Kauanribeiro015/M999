using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarAutomatico(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var m = new MouseTeste();
        int consultas = 0;
        var sessao = new SessaoUsb(() => [radio])
        {
            PortaVinculada = _ => false,
            TesteDePerfil = m.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                return new CargaUsb(78, false, DateTimeOffset.Now);
            }
        };
        var loja = new Store(Path.Combine(temp, "tela-auto"));
        loja.Data.Portuguese = true;
        loja.Data.Selected.Rate = 125;
        loja.Data.Selected.Macros.Add(new Sequence { Name = "Movimento", Steps =
            [new("80", Stroke.MoveRight, 100), new("80", Stroke.MoveLeft, 480)] });
        loja.Save();
        var tela = new MainWindow(loja, sessao);
        var modal = tela.FindControl<Grid>("Modal")!;
        var extra = tela.FindControl<Canvas>("ProfileUsb")!;
        Control Obter(string nome) => tela.GetVisualDescendants().OfType<Control>().Single(c => c.Name == nome);
        void Tocar(string nome)
        {
            Flush();
            var ponto = Obter(nome).TranslatePoint(new Point(12, 15), tela)!.Value;
            Clicar(tela, (int)ponto.X, (int)ponto.Y);
        }
        void Escolher(int n)
        {
            var lista = tela.FindControl<Canvas>("Choices")!.Children.OfType<ListBox>().Single();
            lista.ScrollIntoView(n);
            Flush();
            var ponto = ((ListBoxItem)lista.ContainerFromIndex(n)!).TranslatePoint(new Point(48, 12), tela)!.Value;
            Clicar(tela, (int)ponto.X, (int)ponto.Y);
        }
        bool Pronto() => Obter("AutoMouse").IsEnabled && !modal.IsVisible;
        tela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar) && !extra.IsVisible &&
                !Obter("AutoMouse").IsEffectivelyVisible, "tela auto • controles ocultos antes de F8");
            Clicar(tela, 300, 87);
            check(!modal.IsVisible && m.Comandos.Count == 0, "tela auto • o topo oculto não recebe cliques");
            F8(tela);
            check(Obter("AutoMouse").IsEffectivelyVisible && extra.IsVisible, "F8 mostra botão e lateral juntos");
            Tocar("AutoMouse");
            check(modal.IsVisible && Obter("StartAuto").IsEnabled && m.Comandos.Count == 0 && consultas == 0,
                "tela auto • sem aceite não lê nem grava");
            check(Obter("RememberAuto") is CheckBox { IsChecked: false, IsEnabled: false } &&
                ((CheckBox)Obter("AutoMacros")).IsChecked == false,
                "tela auto • porta sem vínculo só permite esta sessão e macros começam desligadas");
            Captura(tela, fotos, "M999-Ativar");
            Tocar("StartAuto");
            check(Esperar(() => consultas == 1 && sessao.Monitor.Ativo?.Percentual == 78 && !modal.IsVisible) &&
                loja.Data.Selected.Rate == 1000 && loja.Data.Profiles[0].Rate == 125 && m.Escritas == 0 &&
                !new Store(loja.DirectoryPath).Data.AutoConnect,
                "tela auto • ativação lê bateria e perfil sem enviar o perfil local");
            Clicar(tela, 115, 261);
            Captura(tela, fotos, "M999-Automatico");
            F8(tela);
            Clicar(tela, 400, 580);
            Clicar(tela, 513, 580);
            check(loja.Data.Selected.Rate == 250 && m.Escritas == 0, "tela auto • aguarda o fim das edições");
            check(Esperar(() => m.Dados[11] == 1 && Pronto()) && m.Escritas == 6 && !extra.IsVisible &&
                !Obter("AutoMouse").IsEffectivelyVisible && !tela.FindControl<Border>("Notice")!.IsVisible,
                "tela auto • salva e confere a taxa em segundo plano, sem faixa de confirmação");
            m.Comandos.Clear();
            Clicar(tela, 115, 175);
            Clicar(tela, 690, 227);
            Clicar(tela, 511, 467);
            Escolher(7);
            check(m.Escritas == 0 && loja.Data.Selected.Keys[4].Value == "Backward",
                "tela auto • rascunho de macro espera o disquete");
            Clicar(tela, 952, 467);
            check(modal.IsVisible && !Obter("SendMacro").IsEnabled && m.Escritas == 0,
                "disquete • gravação de ajustes não concede permissão para macros");
            Captura(tela, fotos, "M999-Salvar-Macro");
            Tocar("AllowMacro");
            Tocar("CancelMacro");
            check(!modal.IsVisible && m.Escritas == 0 && loja.Data.Selected.Keys[4].Value == "Backward",
                "disquete • cancelar após marcar a caixa não muda o vínculo");
            Clicar(tela, 952, 467);
            check(!Obter("SendMacro").IsEnabled, "disquete • o novo pedido começa sem permissão");
            Tocar("LocalMacro");
            check(m.Escritas == 0 && new Store(loja.DirectoryPath).Data.Selected.Keys[4].Type == Mode.Macro &&
                m.Botoes[9] != 0x70, "disquete • somente no perfil conserva o botão físico");
            Clicar(tela, 952, 467);
            Tocar("AllowMacro");
            check(m.Escritas == 0 && Obter("SendMacro").IsEnabled, "disquete • marcar a caixa não transmite eventos");
            Tocar("SendMacro");
            check(Esperar(() => m.Botoes[9] == 0x70 && Pronto()) && m.Banco[4] == 1 &&
                File.Exists(Path.Combine(loja.DirectoryPath, "macros-enviadas.json")),
                "tela auto • disquete envia macro e vínculo sem Aplicar no mouse");
            m.Comandos.Clear();
            Clicar(tela, 115, 211);
            Clicar(tela, 298, 384);
            check(Esperar(() => m.Banco[18] == 3 && m.Botoes[9] == 0x70 && Pronto()) &&
                m.Comandos.IndexOf(9) < m.Comandos.IndexOf(0x15),
                "tela auto • editar a macro já atribuída atualiza os eventos no banco");
            var executar = tela.GetVisualDescendants().OfType<Button>().Single(b =>
                Avalonia.Automation.AutomationProperties.GetName(b) == "Executar no Linux");
            check(!executar.IsEffectivelyVisible, "execução local de macros oculta por padrão");
            F8(tela);
            check(executar.IsEffectivelyVisible, "F8 revela a execução local de macros");
            Tocar("AutoMouse");
            check(!tela.FindControl<Border>("Notice")!.IsVisible, "pausar não cobre o editor com avisos");
            m.Comandos.Clear();
            Clicar(tela, 115, 261);
            Clicar(tela, 300, 580);
            check(loja.Data.Selected.Rate == 1000 && m.Dados[11] == 1, "tela auto • pausar mantém edição local");
            Tocar("AutoMouse");
            Tocar("AutoMacros");
            Tocar("AutoBattery");
            Tocar("StartAuto");
            check(Esperar(() => modal.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "UseLocalBank")),
                "tela auto • exige reconhecer a cópia antes de reutilizar os eventos locais");
            Captura(tela, fotos, "M999-Copia");
            Tocar("UseLocalBank");
            check(!modal.IsVisible && m.Escritas == 0 && consultas == 1 && loja.Data.Selected.Rate == 250 &&
                loja.Data.Selected.Keys[4].Type == Mode.Macro, "tela auto • reabrir não reenvia macros nem ajustes locais");
            tela.ProfileAt(0);
            check(Esperar(() => m.Dados[11] == 0 && Pronto()) && m.Escritas == 6 &&
                m.Botoes[9] == 0x70 && !m.Comandos.Contains(0x15),
                "perfil • sessão ativada pelo F8 muda a taxa sem herdar autorização de macros nem apagar o vínculo");
            m.Comandos.Clear();
            Clicar(tela, 400, 580);
            radio = radio with { Instancia = 213 };
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar) && m.Escritas == 0,
                "tela auto • mudar de receptor cancela a gravação pendente");
        }
        finally { tela.Close(); }
    }
}

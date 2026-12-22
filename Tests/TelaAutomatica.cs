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
            TesteDePerfil = m.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                return new CargaReceptor(78, false, DateTimeOffset.Now);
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
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar) && !extra.IsVisible,
                "tela auto • funciona sem abrir F8");
            Tocar("AutoMouse");
            check(modal.IsVisible && !Obter("StartAuto").IsEnabled && m.Comandos.Count == 0 && consultas == 0,
                "tela auto • sem aceite não lê nem grava");
            Tocar("ConfirmAuto");
            check(Obter("StartAuto").IsEnabled && ((CheckBox)Obter("AutoMacros")).IsChecked == false,
                "tela auto • banco tem autorização separada");
            Tocar("AutoMacros");
            Captura(tela, fotos, "M999-Ativar");
            Tocar("StartAuto");
            check(Esperar(() => consultas == 1 && sessao.Monitor.Ativo?.Percentual == 78 && !modal.IsVisible) &&
                loja.Data.Selected.Rate == 1000 && loja.Data.Profiles[0].Rate == 125 && m.Escritas == 0,
                "tela auto • ativação lê bateria e perfil sem enviar o perfil local");
            Clicar(tela, 115, 261);
            Captura(tela, fotos, "M999-Automatico");
            Clicar(tela, 400, 580);
            Clicar(tela, 513, 580);
            check(loja.Data.Selected.Rate == 250 && m.Escritas == 0, "tela auto • aguarda o fim das edições");
            check(Esperar(() => m.Dados[11] == 1 && Pronto()) && m.Escritas == 6 && !extra.IsVisible,
                "tela auto • salva e confere a taxa uma única vez, sem diálogo");
            m.Comandos.Clear();
            Clicar(tela, 115, 175);
            Clicar(tela, 690, 227);
            Clicar(tela, 511, 467);
            Escolher(7);
            check(m.Escritas == 0 && loja.Data.Selected.Keys[4].Value == "Backward",
                "tela auto • rascunho de macro espera o disquete");
            Clicar(tela, 952, 467);
            check(Esperar(() => m.Botoes[9] == 0x70 && Pronto()) && m.Banco[4] == 1 &&
                File.Exists(Path.Combine(loja.DirectoryPath, "macros-enviadas.json")),
                "tela auto • disquete envia macro e vínculo sem Aplicar no mouse");
            m.Comandos.Clear();
            Clicar(tela, 115, 211);
            Clicar(tela, 298, 384);
            check(Esperar(() => m.Banco[18] == 3 && m.Botoes[9] == 0x70 && Pronto()) &&
                m.Comandos.IndexOf(9) < m.Comandos.IndexOf(0x15),
                "tela auto • editar a macro já atribuída atualiza os eventos no banco");
            Tocar("AutoMouse");
            m.Comandos.Clear();
            Clicar(tela, 115, 261);
            Clicar(tela, 300, 580);
            check(loja.Data.Selected.Rate == 1000 && m.Dados[11] == 1, "tela auto • pausar mantém edição local");
            Tocar("AutoMouse");
            Tocar("ConfirmAuto");
            Tocar("AutoMacros");
            Tocar("AutoBattery");
            Tocar("StartAuto");
            check(Esperar(() => modal.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "UseLocalBank")),
                "tela auto • exige reconhecer a cópia antes de reutilizar os eventos locais");
            Captura(tela, fotos, "M999-Copia");
            Tocar("UseLocalBank");
            check(!modal.IsVisible && m.Escritas == 0 && consultas == 1 && loja.Data.Selected.Rate == 250 &&
                loja.Data.Selected.Keys[4].Type == Mode.Macro, "tela auto • reabrir não reenvia macros nem ajustes locais");
            Clicar(tela, 400, 580);
            radio = radio with { Instancia = 213 };
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar) && m.Escritas == 0,
                "tela auto • mudar de receptor cancela a gravação pendente");
        }
        finally { tela.Close(); }
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using M999;

// Usa janelas reais do Avalonia com renderização fora da tela e uma árvore USB temporária.
static partial class TestesConexao
{
    static bool Esperar(Func<bool> pronto)
    {
        if (pronto())
            return true;
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(35)
        };
        timer.Tick += (_, _) =>
        {
            if (pronto())
                limite.Cancel();
        };
        timer.Start();
        try
        {
            Dispatcher.UIThread.MainLoop(limite.Token);
        }
        finally
        {
            timer.Stop();
        }

        return pronto();
    }

    static void Flush()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    static void Clicar(Window janela, int x, int y)
    {
        Point p = new(x, y);
        janela.MouseMove(p);
        janela.MouseDown(p, MouseButton.Left);
        janela.MouseUp(p, MouseButton.Left);
        Flush();
    }

    static void F8(Window janela)
    {
        janela.KeyPress(Key.F8, RawInputModifiers.None, PhysicalKey.None, null);
        janela.KeyRelease(Key.F8, RawInputModifiers.None, PhysicalKey.None, null);
        Flush();
    }

    static void Captura(Window janela, string pasta, string nome)
    {
        janela.MouseMove(new Point(850, 400));
        Flush();
        using var frame = janela.CaptureRenderedFrame();
        frame!.Save(Path.Combine(pasta, nome + ".png"));
    }

    static void MudarModo(MainWindow janela, int opcao)
    {
        Clicar(janela, 908, 22);
        Clicar(janela, 638, 527);
        Clicar(janela, 748, 241);
        var lista = janela.FindControl<Canvas>("Choices")!;
        var item = lista.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(opcao);
        var ponto = item.TranslatePoint(new Point(48, 12), janela)!.Value;
        Clicar(janela, (int)ponto.X, (int)ponto.Y);
        Clicar(janela, 724, 532);
    }

    public static void TestarTelaPrincipal(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        int envios = 0;
        var sessao = new SessaoUsb(() => [radio])
        {
            TransporteDeTeste = (_, _) => new CargaUsb(64, Interlocked.Increment(ref envios) == 2, DateTimeOffset.Now)
        };
        var inicial = new Store(Path.Combine(temp, "principal"));
        var tela = new MainWindow(inicial, sessao);
        var painel = tela.FindControl<Grid>("Modal")!;
        var abas = tela.FindControl<Canvas>("Sidebar")!;
        var corpo = tela.FindControl<Grid>("Host")!;
        var topo = tela.FindControl<Canvas>("Top")!;
        bool NoTopo(string texto) => topo.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == texto);
        void F7()
        {
            tela.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            tela.KeyRelease(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        tela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar && abas.IsVisible && corpo.IsVisible) &&
                sessao.Monitor.Ativo == null && envios == 0 && !NoTopo("97%"),
                "tela principal abre com as abas e sem inventar bateria nem confirmar o receptor");
            var opcoes = App.MenuBandeja(tela, () => tela.Show()).Items;
            check(opcoes.Count == 3 && opcoes.OfType<NativeMenuItem>().Select(item => item.Header)
                .SequenceEqual(["Settings", "About", "Exit"]), "menu padrão segue a ordem e os textos do M999 em inglês");
            Captura(tela, fotos, "M999-Principal");
            var original = corpo.Children.Single();
            Clicar(tela, 594, 87);
            check(painel.IsVisible && !painel.GetVisualDescendants().OfType<CheckBox>().Single().IsChecked.GetValueOrDefault(),
                "clicar na bateria pede confirmação dentro da janela principal");
            Captura(tela, fotos, "M999-Confirmar");
            Clicar(tela, 650, 386);
            check(painel.IsVisible && envios == 0, "sem marcar a caixa o botão da consulta fica inativo");
            Clicar(tela, 291, 340);
            check(sessao.Monitor.Ativo == null && envios == 0, "marcar a caixa sozinho não envia o pedido");
            Clicar(tela, 650, 386);
            check(Esperar(() => !painel.IsVisible && tela.EstadoBandeja.Contains("64% • Not charging") && NoTopo("64%"))
                && envios == 1 && corpo.Children.Single() == original, "Consultar atualiza o topo sem recriar a aba");
            Captura(tela, fotos, "M999-Bateria");
            Clicar(tela, 907, 22);
            bool Texto(string texto) => painel.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == texto);
            check(Texto("V0104") && !Texto("M999 Linux") && !Texto("Not checked") && !Texto("Language and connection") &&
                envios == 1, "engrenagem usa a revisão USB do receptor confirmado sem nova consulta");
            Captura(tela, fotos, "M999-Versoes");
            F8(tela);
            check(Texto("0104") && Texto("Language and connection") && Texto("USB diagnostics") &&
                envios == 1, "F8 mostra as ferramentas na engrenagem sem nova consulta");
            F8(tela);
            check(!Texto("USB diagnostics") && !Texto("Language") && Texto("V0104") && envios == 1,
                "F8 restaura a engrenagem normal sem sair da janela");
            Clicar(tela, 945, 86);
            F7();
            check(Esperar(() => tela.EstadoBandeja.Contains("64% • Charging")) && envios == 2,
                "F7 faz uma nova consulta na tela principal já confirmada");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            check(!NoTopo("64%") && corpo.IsVisible, "revogar a confirmação mantém os perfis acessíveis");
            F8(tela);
            Clicar(tela, 605, 112);
            check(painel.IsVisible, "atalho abaixo do indicador também abre a confirmação");
            radio = radio with { Instancia = 19 };
            check(Esperar(() => !painel.IsVisible) && sessao.Monitor.Ativo == null && envios == 2,
                "reconexão cancela uma confirmação pendente");
            F7();
            check(painel.IsVisible && envios == 2, "F7 não assume a confirmação da conexão anterior");
        }
        finally
        {
            tela.Close();
        }
    }

    public static void TestarPerfil(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var m = new MouseTeste();
        var sessao = new SessaoUsb(() => [radio]) { TesteDePerfil = m.Trocar };
        var loja = new Store(Path.Combine(temp, "interface-perfil"));
        // Um perfil salvo antes da correção dos padrões deve sobreviver à leitura.
        loja.Data.Portuguese = true;
        loja.Data.Selected.Dpi[2] = 1200;
        loja.Data.Selected.Debounce = 6;
        loja.Save();
        loja = new Store(loja.DirectoryPath);
        var tela = new MainWindow(loja, sessao);
        var modal = tela.FindControl<Grid>("Modal")!;
        var atalhos = tela.FindControl<Canvas>("ProfileUsb")!;
        void Acionar(string nome)
        {
            Flush();
            var botao = atalhos.Children.OfType<Button>().Single(b => b.Name == nome);
            var ponto = botao.TranslatePoint(new Point(50, 15), tela)!.Value;
            Clicar(tela, (int)ponto.X, (int)ponto.Y);
        }
        bool EmRevisao() => modal.IsVisible && modal.GetVisualDescendants().OfType<CheckBox>().Any();
        tela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar) && m.Comandos.Count == 0,
                "perfil USB sem consulta automática");
            check(!atalhos.IsVisible, "interface inicial sem comandos USB adicionais");
            F8(tela);
            check(atalhos.IsVisible && m.Comandos.Count == 0, "F8 só revela os controles, sem acessar o receptor");
            check(atalhos.Children.OfType<Button>().Count() == 2 &&
                !tela.FindControl<Canvas>("Top")!.GetVisualDescendants().OfType<TextBlock>()
                    .Any(t => t.Text is "Ler do mouse" or "Aplicar no mouse"),
                "os dois comandos do perfil ficam na lateral, fora da faixa da bateria");
            Acionar("ReadMouse");
            check(EmRevisao() && m.Comandos.Count == 0, "Ler do mouse exige confirmação na janela principal");
            Clicar(tela, 291, 340);
            Clicar(tela, 650, 386);
            check(Esperar(() => !modal.IsVisible && loja.Data.Selected.Dpi[2] == 1600) && loja.Data.Selected.Debounce == 8
                && loja.Data.Profiles.Count == 2 && loja.Data.Profiles[0].Dpi[2] == 1200 &&
                loja.Data.Profiles[0].Debounce == 6 && m.Escritas == 0,
                "leitura realmente preenche a interface e preserva o perfil anterior");
            Clicar(tela, 115, 261);
            Captura(tela, fotos, "M999-Perfil");
            Acionar("ReadMouse");
            check(Esperar(() => !modal.IsVisible) && loja.Data.Profiles.Count == 2 && m.Escritas == 0,
                "nova consulta sem duplicar perfis");
            // Repete em memória o caminho do teste físico no nível ativo.
            var original = new PerfilMouse(m.Dados, m.Botoes);
            foreach (int dpi in new[] { 1200, 800 })
            {
                m.Comandos.Clear();
                Clicar(tela, 760, 228);
                var campo = tela.GetVisualDescendants().OfType<TextBox>()
                    .Single(t => Avalonia.Automation.AutomationProperties.GetName(t) == "Dpi2");
                campo.SelectAll();
                tela.KeyTextInput(dpi.ToString());
                tela.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
                tela.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
                Flush();
                check(loja.Data.Selected.Active == 1 && loja.Data.Selected.Dpi[1] == dpi && m.Escritas == 0,
                    $"DPI 2 • digitar {dpi} e pressionar Enter só edita o perfil");
                Acionar("ApplyMouse");
                check(Esperar(EmRevisao) && modal.GetVisualDescendants().OfType<CheckBox>()
                    .Single().Content as string == "DPI" && m.Escritas == 0,
                    $"DPI 2 • somente o grupo DPI disponível antes de aplicar {dpi}");
                Clicar(tela, 160, 304);
                Clicar(tela, 767, 423);
                byte[] esperado = original.Dados.ToArray();
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(esperado.AsSpan(25), (ushort)(dpi - 10));
                check(Esperar(() => !modal.IsVisible) && m.Escritas == 6 && m.Dados.SequenceEqual(esperado)
                    && original.Teclas.SequenceEqual(m.Botoes) && !m.Comandos.Contains(9),
                    $"DPI 2 • grava {dpi} e confere todos os demais bytes do perfil e dos botões");
                Acionar("ReadMouse");
                check(Esperar(() => !modal.IsVisible) && atalhos
                    .GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains(dpi + " DPI") == true),
                    $"DPI 2 • Ler do mouse confirma {dpi} na lateral da janela");
            }
            foreach (int nivel in new[] { 2, 1 })
            {
                m.Comandos.Clear();
                Clicar(tela, 362, 183 + 45 * nivel);
                check(loja.Data.Selected.Active == nivel && m.Escritas == 0,
                    $"seleção do nível {nivel+1} ainda não grava");
                Acionar("ApplyMouse");
                check(Esperar(EmRevisao) && m.Escritas == 0, "revisão da troca de nível de DPI");
                Clicar(tela, 160, 304);
                Clicar(tela, 767, 423);
                byte[] esperado = original.Dados.ToArray();
                esperado[12] = (byte)nivel;
                check(Esperar(() => !modal.IsVisible) && m.Escritas == 6 && m.Dados.SequenceEqual(esperado)
                    && original.Teclas.SequenceEqual(m.Botoes) && !m.Comandos.Contains(9),
                    $"ativar nível {nivel+1} preserva a tabela de DPI e todos os demais campos");
            }
            m.Comandos.Clear();
            loja.Data.Selected.Dpi[0] = 45000;
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao) && modal.GetVisualDescendants().OfType<CheckBox>().Single().IsEnabled,
                "revisão permite selecionar 45000 DPI no sensor 0070");
            Clicar(tela, 767, 423);
            check(EmRevisao() && m.Escritas == 0, "a revisão de 45000 DPI não envia ajustes ao receptor");
            Clicar(tela, 610, 423);
            loja.Data.Selected.Dpi[0] = 400;
            m.Comandos.Clear();
            Clicar(tela, 400, 580);
            check(loja.Data.Selected.Rate == 500 && m.Escritas == 0, "edição de taxa permanece local");
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao) && m.Escritas == 0, "Aplicar abre uma revisão sem gravar nada");
            Clicar(tela, 767, 423);
            check(EmRevisao() && m.Escritas == 0, "sem seleção explícita o envio fica bloqueado");
            Clicar(tela, 160, 304);
            Captura(tela, fotos, "M999-Revisao");
            check(EmRevisao() && m.Escritas == 0, "selecionar uma alteração ainda não grava");
            Clicar(tela, 610, 423);
            check(!modal.IsVisible && m.Escritas == 0, "cancelar não altera o receptor");
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao), "é possível revisar novamente");
            Clicar(tela, 160, 304);
            Clicar(tela, 767, 423);
            check(Esperar(() => !modal.IsVisible) && m.Dados[11] == 2 && m.Escritas == 6 && !m.Comandos.Contains(9),
                "confirmação envia somente o ajuste selecionado ao receptor de teste");
            var perfil = loja.Data.Selected;
            var amostra = new Sequence { Name = "Tecla K", Steps = [new("K", Stroke.Click, 50)] };
            perfil.Macros.Add(amostra);
            perfil.Keys[3] = new Binding(Mode.Macro, amostra.Name) { Release = ReleaseMode.Counted, Count = 2 };
            perfil.Keys[4] = new Binding(Mode.Office, "Control + OemMinus");
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao), "revisão mostra os botões alterados");
            Flush();
            check(modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Voltar  →  Reduzir zoom"),
                "a revisão mostra os nomes localizados do botão e do atalho");
            void Marcar(string nome)
            {
                var controle = modal.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == nome);
                var ponto = controle.TranslatePoint(new Point(10, 15), tela)!.Value;
                Clicar(tela, (int)ponto.X, (int)ponto.Y);
            }
            Button Confirmar() => modal.GetVisualDescendants().OfType<Button>().Single(b =>
                Avalonia.Automation.AutomationProperties.GetName(b) == "Confirmar e gravar");
            Marcar("WriteButton3");
            check(!Confirmar().IsEnabled && m.Escritas == 6, "marcar a macro exige confirmação separada do banco");
            Marcar("ConfirmMacroBank");
            check(Confirmar().IsEnabled && m.Escritas == 6, "a confirmação do banco sozinha não grava");
            Captura(tela, fotos, "M999-Botoes-USB");
            Marcar("ConfirmMacroBank");
            Marcar("WriteButton3");
            Marcar("WriteButton4");
            check(Confirmar().IsEnabled && m.Escritas == 6, "outro botão é independente da macro desmarcada");
            void Gravar()
            {
                var ponto = Confirmar().TranslatePoint(new Point(15, 15), tela)!.Value;
                Clicar(tela, (int)ponto.X, (int)ponto.Y);
            }
            m.Comandos.Clear();
            Gravar();
            check(Esperar(() => !modal.IsVisible) && m.Escritas == 8 && !m.Comandos.Contains(0x15) &&
                m.Botoes[9..12].SequenceEqual(Convert.FromHexString("20102D")) &&
                original.Teclas[12..].SequenceEqual(m.Botoes.AsSpan(12)),
                "a confirmação grava só Reduzir zoom e não envia a macro desmarcada");
            perfil.RemoveMacro(amostra);
            perfil.Keys[4] = new Binding(Mode.Mouse, "Backward");
            perfil.Rate = 1000;
            m.Comandos.Clear();
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao), "revisão de dois grupos antes de restaurar o botão");
            Flush();
            Marcar("WriteButton4");
            Gravar();
            check(Esperar(() => !modal.IsVisible) && m.Escritas == 8 && !m.Comandos.Contains(6) &&
                m.Dados[11] == 2 && original.Teclas.SequenceEqual(m.Botoes),
                "a restauração de Voltar preserva a taxa de atualização desmarcada");
            m.Comandos.Clear();
            Clicar(tela, 300, 580);
            Acionar("ApplyMouse");
            check(Esperar(EmRevisao), "nova edição abre revisão");
            radio = radio with { Instancia = 88 };
            check(Esperar(() => !modal.IsVisible) && m.Escritas == 0, "trocar o receptor cancela a revisão");
            loja.Data.Selected.Macros.Add(new Sequence { Steps = [new("5", Stroke.MoveDown, 10)] });
            Clicar(tela, 115, 211);
            Clicar(tela, 872, 148);
            check(modal.IsVisible && modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Iniciar uma vez"),
                "Executar no Linux abre revisão antes de iniciar a macro");
            Captura(tela, fotos, "M999-Macro");
            Clicar(tela, 521, 482);
            check(!modal.IsVisible && m.Escritas == 0, "cancelar a macro preserva o mouse");
        }
        finally { tela.Close(); }
    }

    public static void TestarF7(string temp, string fotos, Action<bool, string> check, bool cabo = false)
    {
        var radio = TestesBateria.Receptor();
        var alvo = cabo ? TestesBateria.Cabo(radio) : radio;
        var pasta = Path.Combine(temp, cabo ? "teste-f7-cabo" : "teste-f7");
        int envios = 0;
        var agora = DateTimeOffset.Now;
        bool carregando = true, responder = true;
        var sessao = new SessaoUsb(() => [alvo])
        {
            Monitor = new MonitorUsb { Agora = () => agora },
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref envios);
                return responder ? new CargaUsb(68, carregando, agora) : null;
            }
        };
        var preferenciasIniciais = new Store(pasta);
        preferenciasIniciais.Data.Portuguese = true;
        var tela = new MainWindow(preferenciasIniciais, sessao);
        var painel = new UsbWindow(sessao, pasta);
        var resultados = new List<string>();
        painel.ConsultaConcluida += resultados.Add;
        tela.Show();
        painel.Show();
        void F7()
        {
            painel.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            painel.KeyRelease(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        try
        {
            var botao = painel.FindControl<Button>("PedirBateria")!;
            var bateria = painel.FindControl<TextBlock>("Bateria")!;
            var feedback = painel.FindControl<SelectableTextBlock>("Feedback")!;
            check(painel.FindControl<TextBlock>("VersaoApp")!.Text?.Contains("M999   /   3.0") == true,
                "diagnóstico identifica a versão 3.0");
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar && botao.IsVisible) &&
                !botao.IsEnabled && envios == 0, "nenhuma solicitação automática ao abrir diagnóstico");
            check(painel.FindControl<ComboBox>("Etapa")!.SelectedIndex == (cabo ? 2 : 1), "sugere etapa da conexão atual");
            F7();
            check(Esperar(() => feedback.Text?.Contains("Confirme primeiro") == true) && envios == 0,
                "tecla F7 bloqueada antes da confirmação");
            Clicar(painel, 46, 378);
            check(botao.IsEnabled && envios == 0, "confirmar não consulta a bateria");
            F7();
            check(Esperar(() => bateria.Text == "68% • Carregando" && tela.EstadoBandeja.Contains("68% • Carregando")) &&
                envios == 1, "F7 reflete uma resposta no diagnóstico e na bandeja");
            check(resultados.Count == 2 && resultados[^1] == "F7 • " + feedback.Text &&
                feedback.Text!.Contains("68% • Carregando"), "terminal e rodapé informam a mesma leitura manual");
            Captura(painel, fotos, cabo ? "USB-F7-Cabo" : "USB-F7-exemplo");
            carregando = false;
            Clicar(painel, 895, 236);
            check(Esperar(() => envios == 2 && botao.IsEnabled), "botão Consultar faz um único novo pedido");
            check(bateria.Text == "68% • Sem recarga" && tela.EstadoBandeja.Contains("68% • Sem recarga") &&
                tela.Title!.Contains("68% • Sem recarga"), "a recarga pode mudar sem alterar o percentual");
            F8(tela);
            tela.ShowSettings();
            Flush();
            var preferencias = tela.FindControl<Grid>("Modal")!;
            bool MostraNasPreferencias(string valor) => preferencias.GetVisualDescendants()
                .OfType<TextBlock>().Any(b => b.Text == valor && b.IsVisible);
            check(MostraNasPreferencias("68% • Sem recarga"), "preferências exibem o mesmo estado de carga");

            // Avança só o relógio dos testes. A varredura passiva não pode repetir o pedido.
            agora = agora.AddMinutes(2);
            check(Esperar(() => bateria.Text == "Não informada") && !tela.EstadoBandeja.Contains("68%") &&
                !feedback.Text!.Contains("68%") && resultados.Count == 3 && envios == 2,
                "expiração limpa rodapé, indicador e bandeja sem outra consulta");
            check(MostraNasPreferencias("Não informada") && !MostraNasPreferencias("68% • Sem recarga"),
                "preferências abertas descartam o valor expirado");
            tela.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            tela.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            F7();
            check(Esperar(() => botao.IsEnabled && bateria.Text == "68% • Sem recarga") && envios == 3,
                "é possível consultar de novo após a expiração");
            responder = false;
            F7();
            check(Esperar(() => feedback.Text?.Contains("Sem resposta") == true) &&
                bateria.Text == "Não informada" && !tela.EstadoBandeja.Contains("68%") && envios == 4,
                "consulta sem resposta não mantém a porcentagem anterior");
            responder = true;
            F7();
            check(Esperar(() => botao.IsEnabled && tela.EstadoBandeja.Contains("68%")) && envios == 5,
                "a próxima leitura válida recupera o indicador");
            Clicar(painel, 46, 378);
            check(bateria.Text == "Não informada" && !tela.EstadoBandeja.Contains("68%") &&
                !feedback.Text!.Contains("68%"), "revogar apaga o valor na tela, no rodapé e na bandeja");
        }
        finally
        {
            painel.Close();
            tela.Close();
        }
    }

    public static void Executar(string temp, string fotos, Action<bool, string> check, Func<List<DispositivoUsb>> leitor, Action ligar, Action desligar, DispositivoUsb receptor)
    {
        var baseConfig = Path.Combine(temp, "real");
        var loja = new Store(baseConfig);
        loja.Data.Portuguese = true;
        var pasta = Path.Combine(temp, "saidas-ui");
        int modo = 0, consultas = 0;
        List<DispositivoUsb> Buscar()
        {
            Interlocked.Increment(ref consultas);
            return Volatile.Read(ref modo) switch
            {
                1 => [receptor],
                2 => throw new DirectoryNotFoundException(),
                3 => [receptor with
                {
                    Produto = "Redragon M999",
                    BateriaLinux = null
                }

                ],
                _ => leitor()};
        }

        var sessao = new SessaoUsb(Buscar);
        var tela = new MainWindow(loja, sessao);
        var offline = tela.FindControl<Grid>("Offline")!;
        var host = tela.FindControl<Grid>("Host")!;
        var top = tela.FindControl<Canvas>("Top")!;
        string Cabecalho() => string.Join(" ", top.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        tela.Show();
        Flush();
        try
        {
            check(loja.Data.Real && Esperar(() => sessao.Monitor.Estado == EstadoUsb.Ausente && offline.IsVisible), "modo inicial USB real • outros mouses não habilitam a tela");
            Captura(tela, fotos, "M999-ausente");
            ligar();
            check(Esperar(() => !offline.IsVisible && host.IsVisible && tela.EstadoBandeja.Contains("78%")), "monitor automático • conexão física de exemplo na janela principal");
            Flush();
            check(Cabecalho().Contains("78%") && !Cabecalho().Contains("97%") && loja.Data.Battery == 97, "bateria real e simulada independentes");
            Captura(tela, fotos, "M999-real");
            Clicar(tela, 110, 254);
            var elemento = host.Children.First();
            desligar();
            check(Esperar(() => offline.IsVisible && !host.IsVisible && tela.EstadoBandeja.Contains("Não detectado")), "monitor automático • desconexão na tela e na bandeja");
            ligar();
            check(Esperar(() => host.IsVisible && !offline.IsVisible) && elemento == host.Children.First(), "monitor automático • reconexão preserva aba e perfil");
            Clicar(tela, 115, 177);
            var painel = new UsbWindow(sessao, pasta);
            painel.Show();
            Flush();
            try
            {
                check(painel.FindControl<ListBox>("ListaUsb")!.ItemCount == 1 && painel.FindControl<TextBlock>("Codigo")!.Text == "320f:22a4", "diagnóstico e tela compartilham leitura");
                check(painel.FindControl<StackPanel>("Historico")!.Children.Count >= 3, "histórico anterior à abertura do diagnóstico");
                Captura(painel, fotos, "USB-exemplo");
                Clicar(painel, 601, 535);
                check(painel.FindControl<Button>("Salvar")!.IsEnabled, "guardar amostra pela janela");
                Clicar(painel, 777, 535);
                check(Directory.GetFiles(pasta, "*.json").Length == 1, "exportar pela janela");
                Clicar(painel, 914, 535);
                check(!painel.FindControl<Button>("Salvar")!.IsEnabled && Directory.GetFiles(pasta, "*.json").Length == 1, "limpeza da seleção não apaga arquivos");
                Volatile.Write(ref modo, 1);
                check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar && offline.IsVisible), "receptor genérico permanece na tela de confirmação");
                Captura(painel, fotos, "USB-confirmar");
                Clicar(painel, 46, 378);
                check(sessao.Monitor.Estado == EstadoUsb.Receptor && host.IsVisible && tela.EstadoBandeja.Contains("Receptor"), "confirmação pela caixa de seleção");
                check(Cabecalho().Contains("—") && !Cabecalho().Contains("97%"), "sem porcentagem fictícia");
                Clicar(painel, 46, 378);
                check(offline.IsVisible && sessao.Monitor.Ativo == null, "usuário pode revogar a confirmação");
                Volatile.Write(ref modo, 2);
                check(Esperar(() => painel.FindControl<TextBlock>("Estado")!.Text!.Contains("indisponível") && !painel.FindControl<Button>("Guardar")!.IsEnabled), "falha de sysfs desabilita a leitura");
                Volatile.Write(ref modo, 3);
                check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.Receptor && host.IsVisible), "retorno após falha • receptor identificado pelo nome");
                Volatile.Write(ref modo, 0);
                desligar();
                check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.Ausente && offline.IsVisible), "remoção do último dispositivo");
                Captura(painel, fotos, "USB-vazio");
            }
            finally
            {
                painel.Close();
            }

            {
                bool minimizou = false;
                tela.RequestedMinimize += () => minimizou = true;
                check(offline.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "OK") &&
                    !offline.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Simular M999"),
                    "sem mouse • simulação oculta até F8");
                Clicar(tela, 925, 588);
                check(minimizou && loja.Data.Real && sessao.Monitor.Iniciou, "OK minimiza sem desconectar o monitor real");
                F8(tela);
                var botao = offline.GetVisualDescendants().OfType<Button>().Single();
                check(botao.IsEffectivelyVisible, "F8 permite acessar as ferramentas sem receptor");
                var ponto = botao.TranslatePoint(new Point(45, 15), tela)!.Value;
                Clicar(tela, (int)ponto.X, (int)ponto.Y);
            }

            check(!loja.Data.Real && !offline.IsVisible && Cabecalho().Contains("97%") && !new Store(baseConfig).Data.Real, "atalho sem mouse • modo simulado salvo");
            var conta = Volatile.Read(ref consultas);
            ligar();
            var aguardar = System.Diagnostics.Stopwatch.StartNew();
            Esperar(() => aguardar.ElapsedMilliseconds > 1250);
            check(Volatile.Read(ref consultas) == conta && !sessao.Monitor.Iniciou, "simulação sozinha não consulta USB");
            MudarModo(tela, 4);
            check(Esperar(() => loja.Data.Real && !offline.IsVisible && tela.EstadoBandeja.Contains("78%")), "engrenagem • modo real volta a acompanhar o USB");
            Clicar(tela, 907, 23);
            Captura(tela, fotos, "M999-ajustes");
            Clicar(tela, 790, 96);
            MudarModo(tela, 2);
            check(!loja.Data.Real && loja.Data.Connection == Link.Bluetooth && Cabecalho().Contains("97%") && loja.Data.Battery == 97, "engrenagem • voltar à simulação preserva carga de teste");
            MudarModo(tela, 4);
            check(Esperar(() => loja.Data.Real && !offline.IsVisible) && new Store(baseConfig).Data.Real, "preferência de modo real restaurada do disco");
        }
        finally
        {
            tela.Close();
            Flush();
        }

        check(!sessao.Monitor.Iniciou, "janela encerrada libera o monitor USB");
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarInicioAutomatico(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var mouse = new MouseTeste();
        var agora = DateTimeOffset.UtcNow;
        var vinculada = false;
        var consultas = 0;
        List<DispositivoUsb> aparelhos = [radio];
        var sessao = new SessaoUsb(() => aparelhos)
        {
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = no => vinculada && no == "/dev/hidraw61",
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                int vez = Interlocked.Increment(ref consultas);
                if (radio.Instancia == 15)
                {
                    var resposta = HidLinux.PedidoBateria(28);
                    if (vez > 2) resposta[8] = 89;
                    return HidLinux.InterpretarBateria(resposta, 28) is { } carga
                        ? carga with { Hora = agora } : null;
                }
                return new CargaReceptor(82, false, agora);
            }
        };
        var pasta = Path.Combine(temp, "login");
        var antes = new Store(pasta);
        check(!antes.Data.AutoConnect, "login • reconhecimento desligado em instalações novas");
        antes.Data.Portuguese = true;
        antes.Data.AutoConnect = true;
        antes.Data.Selected.Rate = 125;
        antes.Save();
        var loja = new Store(pasta);
        var janela = new MainWindow(loja, sessao);
        var modal = janela.FindControl<Grid>("Modal")!;
        var topo = janela.FindControl<Canvas>("Top")!;
        bool Ativo() => topo.GetVisualDescendants().OfType<Button>().Any(b =>
            b.Name == "AutoMouse" && b.Content is TextBlock { Text: "Gravação automática  •  Pausar" });
        void Atualizar()
        {
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Iniciou) && mouse.Comandos.Count == 0 &&
                !Ativo() && !modal.IsVisible, "login • outra porta não autoriza uma consulta");
            vinculada = true;
            aparelhos = [radio, radio with { Porta = "2-4", Instancia = 9 }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && sessao.Monitor.Ativo == null, "login • dois receptores bloqueiam o vínculo");
            aparelhos = [radio with { RevisaoUsb = "0105" }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && sessao.Monitor.Ativo == null, "login • revisão diferente exige confirmação");
            aparelhos = [radio with { Interfaces = [radio.Interfaces[0], radio.Interfaces[1] with { Acessos = [] }] }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && !Ativo(), "login • aguarda permissão de leitura e escrita da interface 01");

            janela.Hide();
            mouse.Online = false;
            aparelhos = [radio];
            Atualizar();
            check(Esperar(() => mouse.Comandos.Count > 0 && sessao.Monitor.Ativo == null) &&
                !modal.IsVisible && !Ativo(), "login • mouse dormindo não ativa gravação nem abre diálogos");
            var contagem = mouse.Comandos.Count;
            Atualizar();
            check(mouse.Comandos.Count == contagem, "login • respeita o intervalo de nova leitura");
            agora = agora.AddSeconds(12);
            mouse.Online = true;
            Atualizar();
            check(Esperar(Ativo) && !janela.IsVisible && !modal.IsVisible && consultas == 0 &&
                loja.Data.Selected.Rate == 1000 && loja.Data.Profiles[0].Rate == 125 && mouse.Escritas == 0,
                "login • inicia na bandeja lendo o perfil do receptor simulado e preserva o local sem gravar");
            janela.Show();
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 82) && consultas == 1,
                "login • primeira abertura mostra a bateria após iniciar minimizado");
            bool FerramentasVisiveis() => janela.GetVisualDescendants().OfType<Control>()
                .Any(c => c.Classes.Contains("linux") && c.IsEffectivelyVisible);
            check(Ativo() && !FerramentasVisiveis(), "login • sessão ativa com todos os controles técnicos ocultos");
            Captura(janela, fotos, "M999-Botoes-Limpo");
            Clicar(janela, 115, 211);
            Captura(janela, fotos, "M999-Macros-Limpo");
            Clicar(janela, 115, 278);
            Captura(janela, fotos, "M999-Desempenho-Limpo");
            Clicar(janela, 115, 261);
            Captura(janela, fotos, "M999-800-Limpo");
            Clicar(janela, 362, 274);
            var aba = janela.FindControl<Grid>("Host")!.Children.Single();
            F8(janela);
            check(FerramentasVisiveis() && Ativo() && topo.GetVisualDescendants().OfType<TextBlock>()
                .Any(t => t.IsEffectivelyVisible && t.Text == "Preparando gravação…"),
                "F8 expõe o estado da sessão durante uma edição");
            F8(janela);
            check(!FerramentasVisiveis() && Ativo() && aba == janela.FindControl<Grid>("Host")!.Children.Single(),
                "ocultar F8 não reconstrói a aba nem desativa a gravação");
            janela.Hide();
            check(Esperar(() => mouse.Dados[12] == 2 && mouse.Escritas == 6 && Ativo() &&
                topo.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Ajustes • Sem envio de macros")) &&
                !mouse.Comandos.Any(c => c == 9 || c == 0x15) && !janela.FindControl<Border>("Notice")!.IsVisible,
                "login • edição de DPI enviada e verificada uma vez com a janela minimizada");
            janela.Show();
            Flush();
            check(!FerramentasVisiveis() && Ativo() && consultas == 1,
                "login • ao restaurar, ferramentas seguem ocultas e gravação permanece ativa");
            Captura(janela, fotos, "M999-DPI-Limpo");
            F8(janela);
            Captura(janela, fotos, "M999-F8");
            var pausar = topo.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AutoMouse");
            var ponto = pausar.TranslatePoint(new Point(12, 15), janela)!.Value;
            Clicar(janela, (int)ponto.X, (int)ponto.Y);
            Atualizar();
            check(!Ativo() && !modal.IsVisible, "login • pausar continua valendo durante esta conexão");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Atualizar();
            check(sessao.Monitor.Ativo == null && !Ativo(), "login • respeita revogação manual");
            radio = radio with { Instancia = 15 };
            aparelhos = [radio];
            Atualizar();
            check(Esperar(Ativo) && mouse.Escritas == 6, "login • nova conexão repete só a leitura");
            bool Mostra(string texto) => topo.GetVisualDescendants().OfType<TextBlock>()
                .Any(t => t.IsEffectivelyVisible && t.Text == texto);
            check(Esperar(() => consultas == 2) && sessao.Monitor.Ativo?.Percentual == null &&
                Mostra("—") && !Mostra("0%") && !janela.EstadoBandeja.Contains('%') &&
                !janela.FindControl<Border>("Notice")!.IsVisible,
                "eco de bateria • sem falso alerta de carga baixa ou 0% na janela e na bandeja");
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 89 && Mostra("89%")) &&
                janela.EstadoBandeja.Contains("89%") && consultas == 3 && Ativo() && mouse.Escritas == 6,
                "eco de bateria • nova consulta automática recupera 89% sem gravar o perfil");
            janela.ShowSettings();
            Captura(janela, fotos, "M999-Inicio");
            var opcao = modal.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Name == "AutoConnect");
            ponto = opcao.TranslatePoint(new Point(12, 15), janela)!.Value;
            Clicar(janela, (int)ponto.X, (int)ponto.Y);
            Clicar(janela, 724, 532);
            check(!modal.IsVisible && !Ativo() && !new Store(pasta).Data.AutoConnect,
                "login • desativar a opção interrompe a sessão e persiste a escolha");
        }
        finally { janela.Close(); }
    }
}

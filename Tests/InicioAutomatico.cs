using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarDpiAposTroca(string temp, Action<bool, string> check, bool cabo = false)
    {
        var radio = TestesBateria.Receptor();
        var alvo = cabo ? TestesBateria.Cabo(radio) : radio;
        var mouse = new MouseTeste { Online = !cabo };
        Action? duranteEnvio = null;
        Action? duranteConsulta = null;
        var agora = DateTimeOffset.Now;
        int consultas = 0;
        var original = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var sessao = new SessaoUsb(() => [alvo])
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = canal => canal.VidPid == alvo.VidPid,
            TesteDePerfil = pacote =>
            {
                if (pacote[3] == 6 && Interlocked.Exchange(ref duranteEnvio, null) is { } escolher)
                    Dispatcher.UIThread.Invoke(escolher);
                return mouse.Trocar(pacote);
            },
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                if (Interlocked.Exchange(ref duranteConsulta, null) is { } pausar)
                    Dispatcher.UIThread.Invoke(pausar);
                return new CargaUsb(89, false, agora);
            }
        };
        var loja = new Store(Path.Combine(temp, cabo ? "troca-dpi-cabo" : "troca-dpi"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        var local = loja.Data.Selected;
        local.Dpi[4] = 45000;
        local.Active = 2;
        local.Rate = 125;
        local.Sleep[0] = 10;
        loja.Save();
        var janela = new MainWindow(loja, sessao);
        var bandeja = new List<string>();
        janela.StateSaved += () => bandeja.Add(janela.EstadoBandeja);
        bool Confere(int dpi, int taxa = 1000) => janela.FindControl<Canvas>("ProfileUsb")!.GetVisualDescendants()
            .OfType<TextBlock>().Any(t => t.Text == $"No mouse\n{dpi} DPI  •  {taxa} Hz");
        bool EmRepouso() => janela.FindControl<Canvas>("Top")!.GetVisualDescendants()
            .OfType<TextBlock>().Any(t => t.Text == "Ajustes • Sem envio de macros");
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 89 && Confere(800)) &&
                loja.Data.Current == 1 && mouse.Escritas == 0, "DPI • abre com os valores reais sem gravar o perfil local");
            string origem = cabo ? "USB" : "Receptor USB";
            check(bandeja.Contains(origem + " • Lendo ajustes…") && bandeja.Contains(origem + " • Lendo bateria…") &&
                bandeja.Last() == origem + " • 89% • Sem recarga" &&
                !bandeja.Any(s => s.Contains("Confirmar USB") || s.Contains("Carga indisponível")),
                "login • a bandeja acompanha os ajustes e a bateria sem indicar falha no primeiro acesso");
            Clicar(janela, 115, 261);
            EscolherAjuste(janela, 156, 109, 0);
            var escolhido = original.Alterar(local, Parte.Dpi | Parte.Taxa | Parte.Desempenho);
            check(loja.Data.Selected == local && Esperar(() => Confere(1600, 125)) && mouse.Escritas == 6 &&
                escolhido.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)) && !janela.LinuxTools,
                "perfil • escolher na lista grava DPI, nível, taxa e suspensão com F8 oculto");
            Clicar(janela, 362, 321);
            check(Esperar(() => Confere(2400, 125)) && mouse.Escritas == 12 && mouse.Dados[12] == 3 &&
                mouse.Dados[13..].SequenceEqual(escolhido.Dados[13..].ToArray()),
                "DPI • clicar em Dpi4 muda apenas o índice ativo com o F8 oculto");
            Clicar(janela, 362, 230);
            Clicar(janela, 760, 228);
            var campo = janela.GetVisualDescendants().OfType<TextBox>()
                .Single(t => Avalonia.Automation.AutomationProperties.GetName(t) == "Dpi2");
            campo.SelectAll();
            janela.KeyTextInput("1600");
            janela.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            var esperado = escolhido.Dados.ToArray();
            esperado[12] = 1;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(esperado.AsSpan(25), 1590);
            check(Esperar(() => Confere(1600, 125)) && mouse.Escritas == 18 && mouse.Dados.SequenceEqual(esperado)
                && original.Teclas.SequenceEqual(mouse.Botoes) && local.Dpi[4] == 45000,
                "DPI • Enter altera só o nível editado e preserva os demais valores, taxa, suspensão e botões");
            Clicar(janela, 362, 275);
            janela.ProfileAt(1);
            check(Esperar(() => Confere(800)) && mouse.Escritas == 24 &&
                original.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)),
                "perfil • seleção pela bandeja descarta a fila antiga e restaura os 213 bytes");
            janela.ProfileAt(0);
            janela.ProfileAt(1);
            check(Esperar(EmRepouso) && Confere(800) && mouse.Escritas == 24,
                "perfil • duas escolhas rápidas que terminam no perfil original não gravam");
            loja.Add(Store.Copy(local), "Importado");
            janela.Save();
            check(EmRepouso() && Confere(800) && mouse.Escritas == 24, "perfil • importar não aplica ajustes");
            janela.ProfileAt(2);
            Clicar(janela, 362, 321);
            check(Esperar(() => Confere(2400, 125)) && mouse.Escritas == 30 && mouse.Dados[77] == 10,
                "perfil • selecionar o importado e editar logo em seguida preserva todos os ajustes");
            duranteEnvio = () =>
            {
                janela.ProfileAt(0);
                janela.ProfileAt(1);
            };
            Clicar(janela, 362, 230);
            check(Esperar(() => Confere(800) && EmRepouso()) && loja.Data.Current == 1 && mouse.Escritas == 42 &&
                original.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)),
                "perfil • durante uma escrita a última escolha aguarda a releitura e prevalece");
            F8(janela);
            if (cabo)
            {
                check(consultas == 1 && sessao.Monitor.Ativo?.BateriaCabo != null &&
                    !mouse.Comandos.Contains(0xaa) && !mouse.Comandos.Contains(0x15),
                    "USB direto • uma consulta ao iniciar, sem comandos de rádio ou macros");
                // Faça o clique cair entre o pedido e a resposta, independentemente da velocidade do PC.
                duranteConsulta = () => Clicar(janela, 300, 86);
                agora = agora.AddSeconds(5);
                var leitura = sessao.AtualizarAsync();
                check(Esperar(() => leitura.IsCompletedSuccessfully && !sessao.Ocupada && consultas == 2) &&
                    !EmRepouso() && !Confere(800),
                    "USB direto • Pausar durante a consulta de bateria interrompe a gravação automática");
            }
            else Clicar(janela, 300, 86);
            janela.ProfileAt(0);
            check(!Confere(1600, 125) && !Confere(800) && mouse.Escritas == 42,
                "DPI • trocar perfil respeita uma pausa explícita");
        }
        finally { janela.Close(); }
    }

    internal static void TestarInicioAutomatico(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor() with { Transferencias = 100 };
        var mouse = new MouseTeste();
        var agora = DateTimeOffset.UtcNow;
        var vinculada = false;
        var consultas = 0;
        List<DispositivoUsb> aparelhos = [radio];
        var sessao = new SessaoUsb(() => aparelhos)
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = canal => vinculada && canal.No == "/dev/hidraw61" && canal.VidPid == radio.VidPid,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                int vez = Interlocked.Increment(ref consultas);
                if (radio.Instancia == 16)
                    return new CargaUsb(vez == 4 ? 0 : 88, true, agora);
                if (radio.Instancia == 15)
                {
                    var resposta = HidLinux.PedidoBateria(cabo: false);
                    if (vez > 2) resposta[8] = 89;
                    return HidLinux.InterpretarBateria(resposta, cabo: false) is { } carga
                        ? carga with { Hora = agora } : null;
                }
                return new CargaUsb(82, false, agora);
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
        var bandeja = new List<string>();
        janela.StateSaved += () => bandeja.Add(janela.EstadoBandeja);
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
            check(Esperar(() => sessao.Monitor.Iniciou) && mouse.Comandos.Count == 0 && bandeja.Last() == "Confirmar USB" &&
                !Ativo() && !modal.IsVisible, "login • outra porta não autoriza uma consulta");
            vinculada = true;
            aparelhos = [radio, radio with { Porta = "2-4", Instancia = 9 }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && sessao.Monitor.Ativo == null && bandeja.Last() == "Confirmar USB",
                "login • dois receptores bloqueiam o vínculo");
            aparelhos = [radio with { RevisaoUsb = "0105" }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && sessao.Monitor.Ativo == null && bandeja.Last() == "Confirmar USB",
                "login • revisão diferente exige confirmação");
            bandeja.Clear();
            aparelhos = [radio with { Interfaces = [radio.Interfaces[0], radio.Interfaces[1] with { Acessos = [] }] }];
            Atualizar();
            check(mouse.Comandos.Count == 0 && !Ativo() && bandeja.Last() == "Aguardando acesso USB",
                "login • a porta vinculada aguarda acesso à interface 01 sem pedir outra confirmação");

            janela.Hide();
            mouse.Online = false;
            aparelhos = [radio];
            Atualizar();
            check(Esperar(() => mouse.Comandos.Count > 0 && sessao.Monitor.Ativo == null) &&
                !modal.IsVisible && !Ativo(), "login • mouse dormindo não ativa gravação nem abre diálogos");
            check(bandeja.Last() == "Receptor USB • Aguardando o mouse" && !bandeja.Contains("Confirmar USB"),
                "login • mouse adormecido na porta já vinculada não exige confirmação");
            var contagem = mouse.Comandos.Count;
            vinculada = false;
            Atualizar();
            check(bandeja.Last() == "Confirmar USB", "login • remoção do vínculo durante o repouso volta a exigir confirmação");
            vinculada = true;
            Atualizar();
            check(bandeja.Last() == "Receptor USB • Aguardando o mouse", "login • retorno do vínculo atualiza a bandeja em repouso");
            bandeja.Clear();
            check(mouse.Comandos.Count == contagem, "login • respeita o intervalo de nova leitura");
            agora = agora.AddSeconds(12);
            mouse.Online = true;
            Atualizar();
            check(!sessao.Ocupada && mouse.Comandos.Count == contagem && consultas == 0,
                "login • o prazo sozinho não dispara nova consulta ao receptor em repouso");
            radio = radio with { Transferencias = 230 };
            aparelhos = [radio];
            Atualizar();
            check(Esperar(() => Ativo() && sessao.Monitor.Ativo?.Percentual == 82) &&
                !janela.IsVisible && !modal.IsVisible && consultas == 1 && janela.EstadoBandeja.Contains("82%") &&
                loja.Data.Selected.Rate == 1000 && loja.Data.Profiles[0].Rate == 125 && mouse.Escritas == 0,
                "login • atividade retoma o perfil e a bateria na bandeja sem gravar nem abrir a janela");
            check(bandeja.Last() == "Receptor USB • 82% • Sem recarga" &&
                !bandeja.Any(s => s.Contains("Confirmar USB") || s.Contains("Carga indisponível")),
                "login • ao acordar, a bandeja passa das leituras ao percentual sem alertas indevidos");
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
            check(sessao.Monitor.Ativo == null && !Ativo() && bandeja.Last() == "Confirmar USB",
                "login • respeita revogação manual");
            radio = radio with { Instancia = 15 };
            aparelhos = [radio];
            Atualizar();
            check(Esperar(Ativo) && mouse.Escritas == 6, "login • nova conexão repete só a leitura");
            bool Mostra(string texto) => topo.GetVisualDescendants().OfType<TextBlock>()
                .Any(t => t.IsEffectivelyVisible && t.Text == texto);
            check(Esperar(() => consultas == 2 && !sessao.Ocupada) && sessao.Monitor.Ativo?.Percentual == null &&
                Mostra("—") && !Mostra("0%") && !janela.EstadoBandeja.Contains('%') &&
                !janela.FindControl<Border>("Notice")!.IsVisible,
                "eco de bateria • sem falso alerta de carga baixa ou 0% na janela e na bandeja");
            agora = agora.AddSeconds(5);
            Atualizar();
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 89 && Mostra("89%")) &&
                janela.EstadoBandeja.Contains("89%") && consultas == 3 && Ativo() && mouse.Escritas == 6,
                "eco de bateria • nova consulta automática recupera 89% sem gravar o perfil");
            radio = radio with { Instancia = 16 };
            aparelhos = [radio];
            Atualizar();
            check(Esperar(() => sessao.Monitor.Ativo?.NivelPendente == true) && consultas == 4 &&
                Mostra("—") && !Mostra("0%") && !Mostra("?") && !Mostra("89%") &&
                janela.EstadoBandeja.Contains("Carregando") && !janela.EstadoBandeja.Contains('%') &&
                !janela.FindControl<Border>("Notice")!.IsVisible,
                "base • na reconexão o raio aparece sem reutilizar o percentual nem mostrar um zero duvidoso");
            Captura(janela, fotos, "M999-Recarga-Pendente");
            agora = agora.AddSeconds(5);
            Atualizar();
            check(Esperar(() => Mostra("88%")) && janela.EstadoBandeja.Contains("88% • Carregando") &&
                consultas == 5 && Ativo() && mouse.Escritas == 6,
                "base • a próxima consulta recupera o nível sem alterar o perfil");
            janela.ShowSettings();
            Flush();
            // Reproduza as opções do guia sem criar um atalho de login para o teste.
            foreach (var nome in new[] { "Iniciar com o sistema", "Iniciar minimizado" })
            {
                var item = modal.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Content as string == nome);
                ponto = item.TranslatePoint(new Point(12, 15), janela)!.Value;
                Clicar(janela, (int)ponto.X, (int)ponto.Y);
                check(item.IsChecked == true, "login • marca a opção " + nome);
            }
            Captura(janela, fotos, "M999-Inicio");
            Clicar(janela, 582, 532);
            check(!modal.IsVisible && !File.Exists(Desktop.AutoPath) && !loja.Data.StartHidden && Ativo(),
                "login • cancelar preserva a sessão e não altera o início automático");
            janela.ShowSettings();
            Flush();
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

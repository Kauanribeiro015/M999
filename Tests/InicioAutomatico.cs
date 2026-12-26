using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarDpiAposTroca(string temp, Action<bool, string> check, bool cabo = false)
    {
        var radio = TestesBateria.Receptor();
        var alvo = cabo ? TestesBateria.Cabo(radio) : radio;
        var mouse = new MouseTeste { Online = !cabo };
        int consultas = 0;
        var original = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var sessao = new SessaoUsb(() => [alvo])
        {
            PortaVinculada = canal => canal.VidPid == alvo.VidPid,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) => { Interlocked.Increment(ref consultas); return new CargaUsb(89, false, DateTimeOffset.Now); }
        };
        var loja = new Store(Path.Combine(temp, cabo ? "troca-dpi-cabo" : "troca-dpi"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        var local = loja.Data.Selected;
        local.Dpi[2] = 45000;
        local.Active = 2;
        local.Rate = 125;
        local.Sleep[0] = 10;
        loja.Save();
        var janela = new MainWindow(loja, sessao);
        bool Confere(int dpi) => janela.FindControl<Canvas>("ProfileUsb")!.GetVisualDescendants()
            .OfType<TextBlock>().Any(t => t.Text == $"No mouse\n{dpi} DPI  •  1000 Hz");
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 89 && Confere(800)) &&
                loja.Data.Current == 1, "DPI • abre com os valores reais e preserva o perfil local");
            Clicar(janela, 115, 261);
            janela.ProfileAt(0);
            Flush();
            check(loja.Data.Selected == local && Confere(800) && mouse.Escritas == 0,
                "DPI • selecionar Profile1 mantém a sessão e não envia os 45000 DPI locais");
            Clicar(janela, 362, 321);
            check(Esperar(() => Confere(2400)) && mouse.Escritas == 6 && mouse.Dados[12] == 3 &&
                mouse.Dados[13..].SequenceEqual(original.Dados[13..].ToArray()),
                "DPI • clicar em Dpi4 muda apenas o índice ativo com o F8 oculto");
            Clicar(janela, 362, 230);
            Clicar(janela, 760, 228);
            var campo = janela.GetVisualDescendants().OfType<TextBox>()
                .Single(t => Avalonia.Automation.AutomationProperties.GetName(t) == "Dpi2");
            campo.SelectAll();
            janela.KeyTextInput("1600");
            janela.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            var esperado = original.Dados.ToArray();
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(esperado.AsSpan(25), 1590);
            check(Esperar(() => Confere(1600)) && mouse.Escritas == 12 && mouse.Dados.SequenceEqual(esperado)
                && original.Teclas.SequenceEqual(mouse.Botoes) && local.Dpi[2] == 45000,
                "DPI • Enter altera só o nível editado e preserva os demais valores, taxa, suspensão e botões");
            Clicar(janela, 362, 275);
            janela.ProfileAt(1);
            Clicar(janela, 362, 230);
            check(Esperar(() => Confere(800)) && mouse.Escritas == 18 &&
                original.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)),
                "DPI • troca descarta a fila antiga e restaura os 213 bytes originais");
            janela.ProfileAt(0);
            Clicar(janela, 760, 275);
            Clicar(janela, 760, 230);
            check(Confere(800) && mouse.Escritas == 18, "DPI • sair do campo sem editar não aplica o perfil");
            Clicar(janela, 760, 275);
            janela.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            check(Esperar(() => Confere(45000)) && mouse.Escritas == 24 && mouse.Dados[12] == 2 &&
                mouse.Dados[25..27].SequenceEqual(original.Dados[25..27].ToArray()),
                "DPI • Enter confirma o valor local da linha mesmo sem redigitar no simulador");
            F8(janela);
            Clicar(janela, 300, 86);
            janela.ProfileAt(1);
            check(!Confere(45000) && !Confere(800) && mouse.Escritas == 24,
                "DPI • trocar perfil respeita uma pausa explícita");
            if (cabo) check(consultas == 1 && sessao.Monitor.Ativo?.BateriaCabo != null &&
                !mouse.Comandos.Contains(0xaa) && !mouse.Comandos.Contains(0x15),
                "USB direto • uma consulta ao iniciar, sem comandos de rádio ou macros");
        }
        finally { janela.Close(); }
    }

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
            PortaVinculada = canal => vinculada && canal.No == "/dev/hidraw61" && canal.VidPid == radio.VidPid,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                int vez = Interlocked.Increment(ref consultas);
                if (radio.Instancia == 16)
                    return new CargaUsb(vez == 4 ? 0 : 88, true, agora);
                if (radio.Instancia == 15)
                {
                    var resposta = HidLinux.PedidoBateria(28);
                    if (vez > 2) resposta[8] = 89;
                    return HidLinux.InterpretarBateria(resposta, 28) is { } carga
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
            radio = radio with { Instancia = 16 };
            aparelhos = [radio];
            Atualizar();
            check(Esperar(() => sessao.Monitor.Ativo?.NivelPendente == true) && consultas == 4 &&
                Mostra("—") && !Mostra("0%") && !Mostra("?") && !Mostra("89%") &&
                janela.EstadoBandeja.Contains("Carregando") && !janela.EstadoBandeja.Contains('%') &&
                !janela.FindControl<Border>("Notice")!.IsVisible,
                "base • na reconexão o raio aparece sem reutilizar o percentual nem mostrar um zero duvidoso");
            Captura(janela, fotos, "M999-Recarga-Pendente");
            check(Esperar(() => Mostra("88%")) && janela.EstadoBandeja.Contains("88% • Carregando") &&
                consultas == 5 && Ativo() && mouse.Escritas == 6,
                "base • a próxima consulta recupera o nível sem alterar o perfil");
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

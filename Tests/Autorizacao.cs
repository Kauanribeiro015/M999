using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarAutorizacao(string temp, string fotos, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var atual = radio;
        var mouse = new MouseTeste();
        bool vinculada = true, revogarNaLeitura = false;
        int consultas = 0;
        var sessao = new SessaoUsb(() => [atual])
        {
            VarreduraPeriodica = false,
            PortaVinculada = _ => vinculada,
            TesteDePerfil = pacote =>
            {
                if (revogarNaLeitura && pacote[3] == 3) vinculada = false;
                return mouse.Trocar(pacote);
            },
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                return new CargaUsb(80, false, DateTimeOffset.Now);
            }
        };
        var pasta = Path.Combine(temp, "primeira-autorizacao");
        var loja = new Store(pasta);
        loja.Data.Selected.Rate = 125;
        loja.Save();
        var janela = new MainWindow(loja, sessao);
        var modal = janela.FindControl<Grid>("Modal")!;
        Control Obter(string nome) => janela.GetVisualDescendants().OfType<Control>().Single(c => c.Name == nome);
        void Tocar(string nome)
        {
            var ponto = Obter(nome).TranslatePoint(new Point(12, 15), janela)!.Value;
            Clicar(janela, (int)ponto.X, (int)ponto.Y);
        }
        void Tecla(Key tecla)
        {
            janela.KeyPress(tecla, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(tecla, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        void Atualizar()
        {
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompletedSuccessfully)) throw new TimeoutException();
            Flush();
        }
        bool Lembra() => loja.Data.AutoConnect && new Store(pasta).Data.AutoConnect;
        bool SemConsentimento() => !loja.Data.AutoConnect && !new Store(pasta).Data.AutoConnect &&
            mouse.Comandos.Count == 0 && consultas == 0 && sessao.Monitor.Ativo == null;
        bool Ativa() => Obter("AutoMouse") is Button { Content: TextBlock { Text: "Auto-save on  •  Pause" } };
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Iniciou) && SemConsentimento(),
                "autorização • o vínculo da porta sozinho não inicia uma sessão");
            F8(janela);
            Tocar("AutoMouse");
            check(Obter("RememberAuto") is CheckBox { IsEnabled: true, IsChecked: false } &&
                Obter("StartAuto") is Button { IsEnabled: true, Content: TextBlock { Text: "Confirm and enable" } },
                "autorização • um botão confirma a sessão e lembrar é opcional");
            Tecla(Key.Enter);
            check(modal.IsVisible && SemConsentimento(), "autorização • Enter sem foco no botão não confirma");
            Tocar("RememberAuto");
            Tocar("AutoMacros");
            Tecla(Key.Escape);
            check(!modal.IsVisible && SemConsentimento(), "autorização • Esc descarta todas as escolhas");

            Tocar("AutoMouse");
            Tocar("RememberAuto");
            atual = radio with { Instancia = radio.Instancia + 1 };
            Atualizar();
            check(!modal.IsVisible && SemConsentimento(), "autorização • reconectar cancela o diálogo anterior");
            Tocar("AutoMouse");
            Tocar("RememberAuto");
            vinculada = false;
            Tocar("StartAuto");
            check(SemConsentimento(), "autorização • revogar o vínculo antes do clique não permite ativação");

            Tocar("AutoMouse");
            atual = atual with { Interfaces = [radio.Interfaces[0], radio.Interfaces[1] with { Acessos = [] }] };
            Atualizar();
            Tocar("StartAuto");
            check(SemConsentimento(), "autorização • sem acesso à interface 01 não há leitura nem gravação");
            atual = radio;
            vinculada = true;
            Atualizar();
            mouse.Online = false;
            Tocar("AutoMouse");
            Tocar("RememberAuto");
            Tocar("StartAuto");
            check(Esperar(() => !modal.IsVisible && !sessao.Ocupada) && !Ativa() &&
                !loja.Data.AutoConnect && !new Store(pasta).Data.AutoConnect && mouse.Escritas == 0 &&
                consultas == 0 && loja.Data.Selected.Rate == 125,
                "autorização • leitura inicial sem resposta não salva a permissão nem troca o perfil");

            mouse.Online = true;
            revogarNaLeitura = true;
            Tocar("AutoMouse");
            Tocar("RememberAuto");
            Tocar("StartAuto");
            check(Esperar(() => !modal.IsVisible && !sessao.Ocupada) && !vinculada && !Ativa() &&
                !loja.Data.AutoConnect && !new Store(pasta).Data.AutoConnect && mouse.Comandos.Last() == 3 &&
                mouse.Escritas == 0 && consultas == 0,
                "autorização • perder o vínculo durante a leitura interrompe antes do próximo bloco");
            revogarNaLeitura = false;
            vinculada = true;
            // Uma pasta no lugar do arquivo de teste impede a substituição atômica.
            File.Move(loja.FilePath, loja.FilePath + ".original");
            Directory.CreateDirectory(loja.FilePath);
            Tocar("AutoMouse");
            Tocar("RememberAuto");
            Tocar("StartAuto");
            check(Esperar(() => !modal.IsVisible && !sessao.Ocupada) && !Ativa() &&
                !loja.Data.AutoConnect && mouse.Escritas == 0 && consultas == 0,
                "autorização • falha ao salvar a preferência encerra a sessão e desfaz a autorização");
            Directory.Delete(loja.FilePath);
            File.Move(loja.FilePath + ".original", loja.FilePath);

            Tocar("AutoMouse");
            Tocar("RememberAuto");
            Tocar("AutoBattery");
            Captura(janela, fotos, "M999-AutoConnect");
            Tocar("StartAuto");
            check(Esperar(Ativa) && Lembra() && consultas == 0 && mouse.Escritas == 0 &&
                loja.Data.Selected.Rate == 1000 && loja.Data.Profiles[0].Rate == 125,
                "autorização • só a leitura validada salva a preferência, sem enviar dados locais");
            Tocar("AutoMouse");
            Atualizar();
            check(!Ativa() && Lembra(), "autorização • lembrar respeita Pausar na mesma conexão");
            atual = radio with { Instancia = radio.Instancia + 2 };
            Atualizar();
            check(Esperar(() => Ativa() && sessao.Monitor.Ativo?.Percentual == 80) &&
                consultas == 1 && mouse.Escritas == 0 && janela.GetVisualDescendants().OfType<TextBlock>()
                    .Any(t => t.Text == "Settings • No macro transfers"),
                "autorização • reconectar ativa ajustes e bateria sem enviar macros");

            F8(janela);
            Clicar(janela, 656, 266); // Avançar
            EscolherAjuste(janela, 511, 467, 4);
            foreach (var (tecla, uso) in new[] { (Key.Tab, 43), (Key.Escape, 41) })
            {
                int antes = mouse.Escritas;
                Clicar(janela, 555, 570);
                Tecla(tecla);
                check(mouse.Escritas == antes, $"autorização • editar {tecla} aguarda o disquete");
                Clicar(janela, 944, 467);
                check(Esperar(() => !sessao.Ocupada && mouse.Botoes[14] == uso) && Ativa() &&
                    mouse.Botoes[12] == 0x20 && mouse.Botoes[13] == 0 && !mouse.Comandos.Contains(0x15) &&
                    !janela.LinuxTools, $"autorização • disquete grava {tecla} em Avançar sem enviar macros");
            }
        }
        finally { janela.Close(); }
    }
}

using Avalonia.Headless;
using Avalonia.Input;
using M999;

static partial class TestesConexao
{
    static void TestarBateriaNoLogin(string temp, Action<bool, string> check)
    {
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor() with { Transferencias = 100 };
        var mouse = new MouseTeste();
        List<DispositivoUsb> aparelhos = [radio];
        bool vinculada = false;
        int consultas = 0;
        var sessao = new SessaoUsb(() => aparelhos)
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => vinculada,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) => new CargaUsb(90 - Interlocked.Increment(ref consultas), false, agora)
        };
        var pasta = Path.Combine(temp, "login-bateria");
        var loja = new Store(pasta);
        check(!loja.Data.AutoBattery, "login • monitoração por porta desativada por padrão");
        loja.Data.AutoBattery = loja.Data.StartHidden = loja.Data.Tray = true;
        loja.Data.Selected.Rate = 125;
        loja.Save();
        loja = new Store(pasta);
        var janela = new MainWindow(loja, sessao);
        void Avancar(params DispositivoUsb[] lista)
        {
            agora = agora.AddSeconds(6);
            aparelhos = [.. lista];
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        janela.Show();
        janela.Hide();
        try
        {
            check(Esperar(() => sessao.Monitor.Iniciou) && loja.Data.AutoBattery && !loja.Data.AutoConnect &&
                consultas == 0 && sessao.Monitor.Ativo == null, "login • somente bateria exige porta vinculada");
            vinculada = true;
            Avancar(TestesBateria.Cabo(radio));
            Avancar(radio, radio with { Instancia = 15, Porta = "2-3" });
            Avancar(radio with { RevisaoUsb = "0105" });
            Avancar(radio with { Interfaces = [radio.Interfaces[0], radio.Interfaces[1] with { Acessos = [] }] });
            check(consultas == 0 && sessao.Monitor.Ativo == null,
                "login • aguarda receptor único, revisão correta e permissão da interface 01");
            Avancar(radio);
            check(consultas == 1 && janela.EstadoBandeja.Contains("89%") && !janela.IsVisible,
                "login • a permissão atrasada inicia uma só leitura na bandeja sem F7");
            Avancar(radio with { Transferencias = 102 });
            Avancar(radio with { Transferencias = 152 });
            check(consultas == 2 && janela.EstadoBandeja.Contains("88%"), "login • atividade renova a carga");
            vinculada = false;
            Avancar(radio);
            check(consultas == 2 && sessao.Monitor.Ativo == null, "login • retirar o vínculo encerra a leitura");
            vinculada = true;
            Avancar(radio);
            check(consultas == 3 && janela.EstadoBandeja.Contains("87%"), "login • retorno do vínculo recupera o nível");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Avancar(radio);
            check(consultas == 3 && sessao.Monitor.Ativo == null,
                "login • desmarcar o receptor impede nova ativação na mesma conexão");
            Avancar();
            Avancar(radio with { Instancia = 18 });
            check(consultas == 4 && janela.EstadoBandeja.Contains("86%") && !janela.IsVisible &&
                mouse.Comandos.Count == 0 && loja.Data.Selected.Rate == 125 && !loja.Data.AutoConnect,
                "login • reconectar restaura apenas a bateria, sem comandos de perfil ou macros");
        }
        finally { janela.Close(); }
    }

    static void TestarBateriaSemGravacao(string temp, Action<bool, string> check)
    {
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor() with { Transferencias = 100 };
        var mouse = new MouseTeste();
        int consultas = 0;
        bool naBase = true, eco = false;
        var sessao = new SessaoUsb(() => [radio])
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => false,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                return eco ? null : new CargaUsb(99, naBase, agora);
            }
        };
        var loja = new Store(Path.Combine(temp, "bateria-sem-gravacao"));
        loja.Data.Portuguese = true;
        var janela = new MainWindow(loja, sessao);
        void Avancar(int segundos, uint trafego = 0)
        {
            agora = agora.AddSeconds(segundos);
            radio = radio with { Transferencias = radio.Transferencias + trafego };
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        void F7()
        {
            janela.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            janela.KeyRelease(Key.F7, RawInputModifiers.None, PhysicalKey.None, null);
            Flush();
        }
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Estado == EstadoUsb.AConfirmar), "bateria • receptor sem vínculo");
            F7();
            Clicar(janela, 291, 340);
            Avancar(10, 35);
            check(consultas == 0, "bateria • aguarda a confirmação antes de iniciar o monitor");
            Clicar(janela, 650, 386);
            check(Esperar(() => !sessao.Ocupada && janela.EstadoBandeja.Contains("99% • Carregando")) &&
                consultas == 1, "bateria • F7 confirma a base sem ativar a gravação");
            janela.Hide();
            naBase = false;
            Avancar(1, 2);
            Avancar(4, 30);
            check(consultas == 2 && janela.EstadoBandeja.Contains("99% • Sem recarga") &&
                sessao.Monitor.Ativo?.BateriaHid?.Hora == agora, "bateria • sair da base atualiza a bandeja sem outro F7");
            Avancar(1, 2);
            Avancar(3, 50);
            check(consultas == 2, "bateria • respeita o intervalo com a janela oculta");
            Avancar(1, 60);
            check(consultas == 3 && sessao.Monitor.Ativo?.BateriaHid?.Hora == agora,
                "bateria • renova a hora mesmo quando o percentual não muda");
            Avancar(1, 2);
            Avancar(121);
            check(consultas == 3 && janela.EstadoBandeja.Contains("Última leitura • 99%"),
                "bateria • em repouso distingue o histórico de uma medição nova");
            Avancar(1, 70);
            check(consultas == 4 && janela.EstadoBandeja.Contains("99% • Sem recarga"),
                "bateria • volta a medir depois do repouso");
            janela.Show();
            eco = true;
            F7();
            check(Esperar(() => consultas == 5 && !sessao.Ocupada), "bateria • F7 atualiza imediatamente");
            eco = false;
            Avancar(1, 2);
            Avancar(4);
            check(consultas == 6 && janela.EstadoBandeja.Contains("99% • Sem recarga"),
                "bateria • eco no F7 não adia a recuperação por um minuto");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Avancar(1, 2);
            Avancar(5, 90);
            check(consultas == 6 && !janela.EstadoBandeja.Contains('%'), "bateria • revogar encerra a monitoração");
            radio = radio with { Instancia = radio.Instancia + 1 };
            Avancar(1);
            Avancar(6, 90);
            check(consultas == 6 && sessao.Monitor.Ativo == null && !loja.Data.AutoConnect &&
                mouse.Comandos.Count == 0, "bateria • sem comandos de perfil e sem autorização após reconectar");
        }
        finally { janela.Close(); }
    }

    internal static void TestarBateriaBandeja(string temp, Action<bool, string> check)
    {
        TestarBateriaNoLogin(temp, check);
        TestarBateriaSemGravacao(temp, check);
        TestarPrimeiroNivel(temp, check);
        TestarTrocaDeFonte(temp, check);
        TestarBaseNaBandeja(temp, check);
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor();
        var mouse = new MouseTeste();
        int consultas = 0;
        bool semNivel = false, carregando = false;
        int? nivelNaBase = null;
        List<DispositivoUsb> aparelhos = [radio with { Transferencias = 10 }];
        var sessao = new SessaoUsb(() => aparelhos)
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                int n = Interlocked.Increment(ref consultas);
                return semNivel ? null : new CargaUsb(nivelNaBase ?? (90 - n), carregando, agora);
            }
        };
        var loja = new Store(Path.Combine(temp, "bateria-bandeja"));
        loja.Data.AutoConnect = loja.Data.Portuguese = true;
        var janela = new MainWindow(loja, sessao);
        void Avancar(int segundos, uint? contador)
        {
            agora = agora.AddSeconds(segundos);
            aparelhos = [radio with { Transferencias = contador }];
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        janela.Show();
        janela.Hide();
        try
        {
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 89) && consultas == 1 &&
                !janela.IsVisible, "bandeja • leitura inicial sem abrir a janela novamente");
            int comandos = mouse.Comandos.Count;
            Avancar(1, 38);
            check(!sessao.PodeConsultarNovamente(radio), "bandeja • tráfego do próprio app não conta como uso");
            Avancar(53, 42);
            Avancar(6, 42);
            check(consultas == 1 && !sessao.PodeConsultarNovamente(radio),
                "bandeja • as quatro transferências do receptor parado não renovam a consulta");
            Avancar(60, 44);
            Avancar(600, 44);
            check(consultas == 1 && mouse.Comandos.Count == comandos && sessao.Monitor.Ativo?.Percentual == null &&
                janela.EstadoBandeja.Contains("Última leitura • 89%") && !janela.EstadoBandeja.Contains("Sem recarga"),
                "bandeja • em repouso não há comandos e o percentual antigo fica identificado");
            janela.Show();
            Avancar(1, 44);
            check(consultas == 1, "bandeja • restaurar a janela não acorda o rádio");
            janela.Hide();
            Avancar(1, 142);
            check(consultas == 2 && janela.EstadoBandeja.Contains("88% • Sem recarga") && !janela.IsVisible,
                "bandeja • atividade após o repouso atualiza na próxima varredura");
            Avancar(1, 144);
            Avancar(3, 188);
            check(consultas == 2, "bandeja • aguarda cinco segundos mesmo em movimento");
            Avancar(1, 210);
            check(consultas == 3 && janela.EstadoBandeja.Contains("87%"), "bandeja • atualização periódica em uso");
            Avancar(1, 212);
            Avancar(1, 260);
            Avancar(2, 260);
            Avancar(1, null);
            Avancar(1, 300);
            Avancar(1, 2);
            check(consultas == 3, "bandeja • uso antigo e contador ausente ou reiniciado não autorizam consulta");
            semNivel = true;
            Avancar(1, 50);
            check(janela.EstadoBandeja == "Receptor USB • Aguardando bateria…",
                "bandeja • um eco inicia a recuperação curta sem anunciar uma falha");
            Avancar(5, 52);
            Avancar(10, 54);
            Avancar(20, 56);
            Avancar(1, 58);
            Avancar(600, 58);
            check(janela.EstadoBandeja == "Receptor USB • Carga indisponível",
                "bandeja • o aviso de espera termina quando as tentativas acabam");
            check(consultas == 7 && !janela.EstadoBandeja.Contains('%') && mouse.Comandos.Count == comandos,
                "bandeja • recuperação limitada a três tentativas sem repetir leituras de perfil");
            semNivel = false;
            Avancar(1, 100);
            Avancar(1, 102);
            Avancar(121, 102);
            check(janela.EstadoBandeja.Contains("Última leitura • 82%"), "bandeja • nova medição após a recuperação");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Avancar(90, 250);
            check(sessao.Monitor.UltimaCargaReceptor == null && !janela.EstadoBandeja.Contains('%') && consultas == 8,
                "bandeja • revogar confirmação descarta o histórico e interrompe consultas");
            radio = TestesBateria.Cabo(radio);
            Avancar(1, null);
            check(Esperar(() => sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 81),
                "bandeja • cabo inicia com a própria medição");
            Avancar(4, null);
            check(consultas == 9, "bandeja • o cabo também aguarda cinco segundos");
            Avancar(1, null);
            check(sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 80 && consultas == 10 && mouse.Escritas == 0 &&
                !janela.IsVisible, "bandeja • cabo atualiza após cinco segundos sem gravar configurações");
            radio = TestesBateria.Receptor() with { Instancia = 22 };
            semNivel = true;
            Avancar(1, 300);
            check(Esperar(() => consultas == 11 && !sessao.Ocupada) &&
                !janela.EstadoBandeja.Contains('%') && sessao.Monitor.Ativo?.BateriaCabo == null,
                "bandeja • ao voltar do cabo o eco não conserva o percentual anterior");
            Avancar(600, 302);
            check(consultas == 11 && janela.EstadoBandeja == "Receptor USB • Carga indisponível",
                "bandeja • ao retomar o PC, uma tentativa vencida aguarda atividade");
            semNivel = false;
            Avancar(1, 380);
            check(consultas == 12 && janela.EstadoBandeja.Contains("78%") && mouse.Escritas == 0,
                "bandeja • retoma a medição após a pausa sem gravar no receptor");
            radio = TestesBateria.Cabo(radio) with { Instancia = 23 };
            Avancar(1, null);
            check(Esperar(() => sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 77),
                "bandeja • novo cabo reconhecido");
            semNivel = true;
            radio = TestesBateria.Receptor() with { Instancia = 24 };
            Avancar(1, 400);
            check(Esperar(() => consultas == 14 && !sessao.Ocupada), "bandeja • receptor voltou sem medição");
            int comandosAposTroca = mouse.Comandos.Count;
            Avancar(5, 402);
            Avancar(10, 404);
            Avancar(20, 406);
            Avancar(1, 408);
            Avancar(19, 408);
            check(consultas == 17 && !janela.EstadoBandeja.Contains('%'),
                "bandeja • após três tentativas o rádio parado continua em repouso");
            semNivel = false;
            Avancar(1, 450);
            check(consultas == 18 && sessao.Monitor.Ativo?.BateriaReceptor?.Percentual == 72 &&
                janela.EstadoBandeja.Contains("72%") && !janela.IsVisible &&
                mouse.Comandos.Count == comandosAposTroca && mouse.Escritas == 0,
                "bandeja • recupera ao detectar uso sem reler perfil, gravar ou reiniciar");
            Avancar(1, 452);
            Avancar(3, 480);
            check(consultas == 18, "bandeja • o primeiro nível válido encerra a recuperação sem repetir de imediato");
            semNivel = true;
            Avancar(1, 500);
            Avancar(5, 502);
            Avancar(10, 504);
            Avancar(20, 506);
            uint transferencias = 508;
            for (int i = 0; i < 15; i++)
            {
                Avancar(1, transferencias);
                Avancar(19, transferencias += 30);
            }
            check(consultas == 22 + 15, "bandeja • até quinze novas tentativas durante o uso");
            Avancar(1, transferencias);
            Avancar(19, transferencias += 30);
            check(consultas == 37, "bandeja • encerra o intervalo reduzido mesmo com atividade contínua");
            Avancar(40, transferencias + 30);
            check(consultas == 38 && mouse.Escritas == 0 && mouse.Comandos.Count == comandosAposTroca,
                "bandeja • se o nível continuar ausente, consulta por minuto sem repetir o perfil");

            // Após o login o 0104 pode continuar ecoando os pedidos, mesmo em uso.
            // O movimento para antes de vencer o minuto e pode ser um encaixe na base.
            transferencias += 32;
            Avancar(1, transferencias);
            Avancar(20, transferencias += 1000);
            Avancar(6, transferencias);
            check(consultas == 38, "bandeja • sem nível, aguarda a pausa completa antes de conferir a base");
            Avancar(1, transferencias);
            check(consultas == 39 && !janela.EstadoBandeja.Contains('%'),
                "bandeja • após ecos persistentes, confere a base uma vez mesmo sem um percentual inicial");
            Avancar(1, transferencias += 2);
            Avancar(7, transferencias += 4);
            Avancar(1, transferencias += 300);
            Avancar(7, transferencias);
            check(consultas == 39, "bandeja • uma segunda pausa não antecipa outra consulta no mesmo intervalo");
            Avancar(180, transferencias);
            check(consultas == 39, "bandeja • o eco na pausa e o tráfego de repouso não criam novas consultas");
            Avancar(1, transferencias += 100);
            Avancar(1, transferencias += 2);
            Avancar(10, transferencias += 200);
            semNivel = false;
            carregando = true;
            Avancar(7, transferencias);
            check(consultas == 41 && janela.EstadoBandeja.Contains("49% • Carregando") && !janela.IsVisible &&
                mouse.Comandos.Count == comandosAposTroca && mouse.Escritas == 0,
                "bandeja • a primeira leitura válida na pausa recupera o nível sem F7 ou gravações");
            Avancar(1, transferencias += 2);
            Avancar(4, transferencias);
            check(consultas == 42 && janela.EstadoBandeja.Contains("48% • Carregando"),
                "bandeja • a carga confirmada restabelece o intervalo de cinco segundos na base");

            // No início do KDE, a última movimentação pode provocar uma
            // consulta sem nível ou ocorrer enquanto se espera a resposta.
            void EcoNoEncaixe(bool duranteConsulta)
            {
                int inicio = consultas;
                semNivel = true;
                Avancar(1, transferencias += 2);
                Avancar(4, transferencias += 100);
                Avancar(5, transferencias += 2);
                Avancar(10, transferencias += 2);
                Avancar(1, transferencias += 2);
                Avancar(19, transferencias += duranteConsulta ? 0u : 87u);
                check(consultas == inicio + 4 && !janela.EstadoBandeja.Contains('%'),
                    "bandeja • os ecos iniciais não inventam um percentual");
                Avancar(1, transferencias += duranteConsulta ? 198u : 2u);
                Avancar(5, transferencias);
                check(consultas == inicio + 4, "bandeja • um eco não encurta os sete segundos de pausa");
                semNivel = false;
                Avancar(duranteConsulta ? 2 : 1, transferencias);
                check(consultas == inicio + 5 && janela.EstadoBandeja.Contains("% • Carregando") &&
                    !janela.IsVisible && mouse.Escritas == 0 && mouse.Comandos.Count == comandosAposTroca,
                    duranteConsulta ? "bandeja • recupera o movimento ocorrido durante uma consulta sem nível"
                        : "bandeja • preserva a pausa quando o último movimento dispara uma consulta sem nível");
            }
            EcoNoEncaixe(false);
            EcoNoEncaixe(true);

            // O receptor pode confirmar a recarga muito depois das tentativas
            // iniciais. Acompanhe a recarga mesmo com o mouse imóvel.
            semNivel = true;
            Avancar(1, transferencias += 2);
            Avancar(4, transferencias += 100);
            Avancar(5, transferencias += 2);
            Avancar(10, transferencias += 2);
            Avancar(20, transferencias += 2);
            Avancar(1, transferencias += 2);
            Avancar(1, transferencias += 500);
            semNivel = false;
            nivelNaBase = 0;
            Avancar(7, transferencias);
            int encaixe = consultas;
            bool Aguardando() => janela.EstadoBandeja == "Receptor USB • Carregando • Aguardando percentual";
            check(Aguardando(), "base • recarga após ecos não exibe o zero provisório");
            Avancar(5, transferencias += 2);
            check(consultas == encaixe + 1 && Aguardando(),
                "base • o sinal de carga após ecos retoma a leitura sem movimento");
            Avancar(10, transferencias += 2);
            for (int i = 0; i < 3; i++) Avancar(20, transferencias += 2);
            check(consultas == encaixe + 5 && Aguardando(),
                "base • a bandeja ainda aguarda o nível aos 75 segundos sem exibir 0%");
            Avancar(20, transferencias += 2);
            nivelNaBase = 94;
            Avancar(20, transferencias += 2);
            check(consultas == encaixe + 7 && janela.EstadoBandeja.Contains("94% • Carregando") &&
                mouse.Escritas == 0 && mouse.Comandos.Count == comandosAposTroca,
                "base • recupera 94% aos 115 segundos sem reler o perfil nem gravar");

            nivelNaBase = 0;
            Avancar(5, transferencias += 2);
            int inicioEspera = consultas;
            Avancar(5, transferencias += 2);
            Avancar(10, transferencias += 2);
            for (int i = 0; i < 6; i++) Avancar(20, transferencias += 2);
            check(consultas == inicioEspera + 8 && Aguardando(),
                "base • um novo zero com recarga inicia uma espera limitada");
            Avancar(20, transferencias += 2);
            Avancar(60, transferencias);
            Avancar(300, transferencias);
            check(consultas == inicioEspera + 8 && !janela.EstadoBandeja.Contains('%'),
                "base • o zero repetido não mantém consultas indefinidas nem vira histórico");
            semNivel = true;
            Avancar(1, transferencias += 180);
            Avancar(1, transferencias += 2);
            semNivel = false;
            Avancar(6, transferencias);
            Avancar(5, transferencias += 2);
            Avancar(20, transferencias);
            check(consultas == inicioEspera + 10 && Aguardando() && mouse.Escritas == 0,
                "base • alternar eco e zero não reinicia a espera em repouso");

            // Recupere o nível e inicie outro encaixe. O terceiro pedido
            // depois do sinal de recarga recebe apenas uma cópia do pedido.
            nivelNaBase = 95;
            Avancar(1, transferencias += 100);
            check(janela.EstadoBandeja.Contains("95% • Carregando"),
                "base • atividade com resposta válida encerra a espera anterior");
            nivelNaBase = 0;
            Avancar(5, transferencias += 2);
            int inicioComEco = consultas;
            Avancar(5, transferencias += 2);
            Avancar(10, transferencias += 2);
            semNivel = true;
            Avancar(20, transferencias += 2);
            check(consultas == inicioComEco + 3 && !janela.EstadoBandeja.Contains('%') &&
                !janela.EstadoBandeja.Contains("Carregando"),
                "base • o eco aos 35 segundos não serve como medição");
            semNivel = false;
            nivelNaBase = 96;
            Avancar(19, transferencias += 2);
            check(consultas == inicioComEco + 3, "base • o eco não adianta a próxima tentativa");
            Avancar(1, transferencias);
            check(consultas == inicioComEco + 4 && janela.EstadoBandeja.Contains("96% • Carregando") &&
                !janela.IsVisible && mouse.Escritas == 0 && mouse.Comandos.Count == comandosAposTroca,
                "base • um eco aos 35 segundos mantém a tentativa aos 55 segundos sem movimento");

            nivelNaBase = 0;
            Avancar(5, transferencias += 2);
            int inicioAlternado = consultas;
            for (int i = 1; i <= 8; i++)
            {
                semNivel = i % 2 == 1;
                Avancar(i == 1 ? 5 : i == 2 ? 10 : 20, transferencias += 2);
                check(consultas == inicioAlternado + i && !janela.EstadoBandeja.Contains('%'),
                    $"base • recarga intercalada com ecos, tentativa {i} sem falso percentual");
            }
            Avancar(20, transferencias += 2);
            Avancar(300, transferencias);
            check(consultas == inicioAlternado + 8 && !janela.EstadoBandeja.Contains('%') &&
                mouse.Escritas == 0 && mouse.Comandos.Count == comandosAposTroca,
                "base • oito tentativas no total mesmo alternando ecos com zeros desde o início");

            nivelNaBase = 94;
            Avancar(1, transferencias += 100);
            nivelNaBase = 0;
            Avancar(5, transferencias += 2);
            int inicioSemSinal = consultas;
            Avancar(5, transferencias += 2);
            Avancar(10, transferencias += 2);
            semNivel = true;
            Avancar(20, transferencias += 2);
            Avancar(20, transferencias += 2);
            Avancar(20, transferencias += 2);
            Avancar(120, transferencias);
            check(consultas == inicioSemSinal + 4 && janela.EstadoBandeja == "Receptor USB • Carga indisponível" &&
                !sessao.PodeConsultarNovamente(radio) && mouse.Escritas == 0,
                "base • dois ecos seguidos encerram a espera prolongada com o mouse parado");
        }
        finally { janela.Close(); }
    }

    // O temporizador real amostra a cada segundo. Inclua o tempo da
    // operação para detectar prazos que escorregam uma varredura por vez.
    static void TestarPrimeiroNivel(string temp, Action<bool, string> check)
    {
        var inicio = DateTimeOffset.Now;
        var agora = inicio;
        var radio = TestesBateria.Receptor() with { Transferencias = 30 };
        var mouse = new MouseTeste();
        List<int> pedidos = [];
        int? nivel = null;
        var sessao = new SessaoUsb(() => [radio])
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                pedidos.Add((int)(agora - inicio).TotalSeconds);
                agora = agora.AddMilliseconds(nivel == null ? 1000 : 40);
                return nivel is int n ? new CargaUsb(n, true, agora) : null;
            }
        };
        var loja = new Store(Path.Combine(temp, "primeiro-nivel"));
        loja.Data.AutoConnect = loja.Data.Portuguese = true;
        var janela = new MainWindow(loja, sessao);
        void Ate(int segundo)
        {
            while (agora < inicio.AddSeconds(segundo))
            {
                agora = inicio.AddSeconds((int)(agora - inicio).TotalSeconds + 1);
                var tarefa = sessao.AtualizarAsync();
                if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
                tarefa.GetAwaiter().GetResult();
                Flush();
            }
        }
        janela.Show();
        janela.Hide();
        try
        {
            check(Esperar(() => !sessao.Ocupada && pedidos.Count == 1), "primeiro nível • eco ao conectar");
            int comandos = mouse.Comandos.Count;
            nivel = 0;
            Ate(5);
            check(pedidos.SequenceEqual([0, 5]) && sessao.Monitor.Ativo?.NivelPendente == true,
                "primeiro nível • o segundo gasto no eco não adia a tentativa de cinco segundos");
            Ate(89);
            check(pedidos.SequenceEqual(Enumerable.Range(0, 18).Select(i => i * 5)) &&
                !janela.EstadoBandeja.Contains('%'), "primeiro nível • acompanha a recarga sem exibir o zero provisório");
            nivel = 93;
            Ate(90);
            check(pedidos.Last() == 90 && janela.EstadoBandeja.Contains("93% • Carregando") &&
                !janela.IsVisible && mouse.Escritas == 0 && mouse.Comandos.Count == comandos,
                "primeiro nível • mostra a primeira resposta válida entre duas tentativas longas");
            nivel = 0;
            Ate(96);
            int primeira = pedidos.Last();
            Ate(primeira + 135);
            check(pedidos.Last() == primeira + 135 && pedidos.Count(t => t >= primeira) == 28,
                "primeiro nível • a recarga pendente continua coberta aos 135 segundos");
            Ate(primeira + 165);
            check(pedidos.Last() == primeira + 135 && !janela.EstadoBandeja.Contains('%'),
                "primeiro nível • zeros seguidos não prolongam a espera em repouso");

            // Novo encaixe. Um eco no intervalo não autoriza enxergar
            // carga, nem altera o prazo da próxima tentativa principal.
            nivel = 94;
            radio = radio with { Transferencias = 230 };
            Ate(primeira + 166);
            nivel = 0;
            Ate(primeira + 172);
            int baseNova = pedidos.Last();
            Ate(baseNova + 15);
            nivel = null;
            Ate(baseNova + 20);
            nivel = 95;
            Ate(baseNova + 34);
            check(pedidos.Last() == baseNova + 20 && !janela.EstadoBandeja.Contains('%'),
                "primeiro nível • eco intermediário interrompe as consultas extras");
            Ate(baseNova + 35);
            check(pedidos.Last() == baseNova + 35 && janela.EstadoBandeja.Contains("95% • Carregando"),
                "primeiro nível • após o eco mantém o prazo original da próxima leitura");
            nivel = 0;
            Ate(baseNova + 52);
            int antes = pedidos.Count;
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Ate(baseNova + 72);
            check(pedidos.Count == antes && mouse.Escritas == 0 && mouse.Comandos.Count == comandos,
                "primeiro nível • revogar a conexão cancela a espera sem reler ou gravar o perfil");
        }
        finally { janela.Close(); }
    }

    // Reproduz os níveis que o M999 0104 enviou na troca. Cada leitura é
    // independente, mesmo se o receptor repetir o nível ou subir vários pontos.
    static void TestarTrocaDeFonte(string temp, Action<bool, string> check)
    {
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor() with { Transferencias = 20 };
        var cabo = TestesBateria.Cabo(radio) with { Porta = radio.Porta };
        List<DispositivoUsb> aparelhos = [cabo];
        int nivel = 93, consultas = 0, horarios = 0;
        var mouse = new MouseTeste();
        var sessao = new SessaoUsb(() => aparelhos)
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (d, _) =>
            {
                Interlocked.Increment(ref consultas);
                var usb = HidLinux.CaboApto(d);
                var resposta = HidLinux.PedidoBateria(usb);
                resposta[8] = (byte)nivel;
                resposta[9] = (byte)(usb ? 1 : 0);
                return HidLinux.InterpretarBateria(resposta, usb) is { } leitura
                    ? leitura with { Hora = agora } : null;
            }
        };
        var loja = new Store(Path.Combine(temp, "bateria-troca"));
        loja.Data.AutoConnect = loja.Data.Portuguese = true;
        var janela = new MainWindow(loja, sessao);
        janela.HoraBateriaAtualizada += () => horarios++;
        void Avancar(int segundos)
        {
            agora = agora.AddSeconds(segundos);
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        bool Exibe(string estado) => janela.EstadoBandeja == estado &&
            janela.DicaBandeja.Contains($"{estado} • {agora:HH:mm:ss}") && janela.Title!.Contains(estado);
        janela.Show();
        janela.Hide();
        try
        {
            check(Esperar(() => Exibe("USB • 93% • Carregando")), "ao vivo • hora e nível do cabo na bandeja");
            nivel = 94;
            Avancar(5);
            check(Exibe("USB • 94% • Carregando") && consultas == 2, "ao vivo • nova leitura do cabo");
            aparelhos = [];
            Avancar(1);
            check(!janela.DicaBandeja.Contains('%') && !janela.DicaBandeja.Contains(':'),
                "ao vivo • desconectar descarta nível e horário do cabo");
            aparelhos = [radio];
            nivel = 0;
            Avancar(2);
            check(Esperar(() => consultas == 3 && !sessao.Ocupada) && !janela.DicaBandeja.Contains('%'),
                "ao vivo • eco do receptor não reaproveita o cabo nem mostra zero");
            nivel = 98;
            Avancar(5);
            check(Exibe("Receptor USB • 98% • Sem recarga") && sessao.Monitor.Ativo is
                { BateriaReceptor.Percentual: 98, BateriaCabo: null }, "ao vivo • salto de 94 para 98 preserva o valor recebido");
            Avancar(1);
            aparelhos = [radio with { Transferencias = 100 }];
            Avancar(4);
            check(Exibe("Receptor USB • 98% • Sem recarga") && horarios == 1 && consultas == 5,
                "ao vivo • mesmo nível com novo horário atualiza só a dica da bandeja");
            Avancar(1);
            nivel = 97;
            aparelhos = [radio with { Transferencias = 200 }];
            Avancar(4);
            check(Exibe("Receptor USB • 97% • Sem recarga") && consultas == 6 && mouse.Escritas == 0,
                "ao vivo • a descida seguinte aparece sem compensação nem gravação");
            Avancar(1);
            aparelhos = [radio with { Transferencias = 250 }];
            Avancar(1);
            Avancar(3);
            check(consultas == 6, "ao vivo • ao parar entre duas consultas aguarda a verificação da base");
            Avancar(4);
            Avancar(1);
            Avancar(1);
            Avancar(120);
            check(consultas == 7 && janela.DicaBandeja.Contains("Última leitura • 97%") &&
                !janela.DicaBandeja.Contains("Sem recarga") && !janela.IsVisible,
                "ao vivo • uma verificação da base e nenhuma repetição no repouso");
        }
        finally { janela.Close(); }
    }

    static void TestarBaseNaBandeja(string temp, Action<bool, string> check)
    {
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor() with { Transferencias = 100 };
        var mouse = new MouseTeste();
        int consultas = 0;
        int nivel = 95;
        bool carregando = false;
        var sessao = new SessaoUsb(() => [radio])
        {
            VarreduraPeriodica = false,
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                Interlocked.Increment(ref consultas);
                return new CargaUsb(nivel, carregando, agora);
            }
        };
        var loja = new Store(Path.Combine(temp, "base-bandeja"));
        loja.Data.AutoConnect = loja.Data.Portuguese = true;
        var janela = new MainWindow(loja, sessao);
        void Avancar(int segundos, uint contador)
        {
            agora = agora.AddSeconds(segundos);
            radio = radio with { Transferencias = contador };
            var tarefa = sessao.AtualizarAsync();
            if (!Esperar(() => tarefa.IsCompleted && !sessao.Ocupada)) throw new TimeoutException();
            tarefa.GetAwaiter().GetResult();
            Flush();
        }
        janela.Show();
        janela.Hide();
        try
        {
            check(Esperar(() => consultas == 1 && !sessao.Ocupada && janela.EstadoBandeja.Contains("95%")),
                "base • primeira leitura fora da base");
            int comandos = mouse.Comandos.Count;
            Avancar(1, 130);
            Avancar(2, 280);
            Avancar(1, 380);
            check(consultas == 1, "base • o movimento adia a verificação de encaixe");
            Avancar(1, 480);
            check(consultas == 2 && janela.EstadoBandeja.Contains("95% • Sem recarga"),
                "base • consulta em movimento no quinto segundo");
            carregando = true;
            Avancar(1, 482);
            Avancar(5, 482);
            check(consultas == 2, "base • aguarda o fim da pausa sem repetir a consulta");
            Avancar(1, 482);
            check(consultas == 3 && janela.EstadoBandeja.Contains("95% • Carregando"),
                "base • detecta o encaixe mesmo se o movimento parou no instante da leitura");
            Avancar(1, 484);
            nivel = 96;
            Avancar(3, 484);
            check(consultas == 3, "base • sem consultas repetidas no intervalo");
            Avancar(1, 484);
            check(consultas == 4 && janela.EstadoBandeja.Contains("96% • Carregando"),
                "base • o nível aumenta com o receptor imóvel");
            Avancar(1, 486);
            nivel = 97;
            Avancar(4, 486);
            check(consultas == 5 && janela.EstadoBandeja.Contains("97% • Carregando"),
                "base • segunda atualização automática sem movimento");
            carregando = false;
            Avancar(1, 488);
            Avancar(1, 500);
            Avancar(7, 500);
            check(consultas == 6 && janela.EstadoBandeja.Contains("97% • Sem recarga"),
                "base • a retirada encerra a leitura periódica em carga");
            Avancar(1, 502);
            Avancar(59, 506);
            Avancar(60, 506);
            Avancar(120, 506);
            check(consultas == 6 && janela.EstadoBandeja.Contains("Última leitura") && !janela.IsVisible,
                "base • nem a transição de repouso nem o histórico renovam consultas");
            // No 0104, encaixar o mouse durante a consulta fez o contador
            // subir de 11808 para 11825. A recarga só apareceu depois.
            nivel = 100;
            Avancar(1, 11806);
            Avancar(1, 11808);
            Avancar(6, 11808);
            check(consultas == 8 && janela.EstadoBandeja.Contains("100% • Sem recarga"),
                "base • a consulta no início do encaixe ainda recebe 100% sem recarga");
            Avancar(1, 11825);
            nivel = 99;
            carregando = true;
            Avancar(6, 11825);
            check(consultas == 8, "base • o movimento durante a consulta não inicia leituras contínuas");
            Avancar(1, 11825);
            check(consultas == 9 && janela.EstadoBandeja.Contains("99% • Carregando") && !janela.IsVisible,
                "base • o movimento no instante da consulta permite reconhecer o encaixe tardio");
            Avancar(1, 11827);
            Avancar(300, 11827);
            check(consultas == 9 && janela.EstadoBandeja.Contains("Última leitura") &&
                !janela.EstadoBandeja.Contains("Carregando"), "base • leitura expirada após suspensão não autoriza consulta");
            carregando = false;
            Avancar(1, 11900);
            Avancar(1, 11902);
            Avancar(6, 11902);
            Avancar(1, 11908);
            Avancar(7, 11908);
            Avancar(180, 11908);
            check(consultas == 11, "base • o par da consulta mais quatro transferências de repouso não renovam a pausa");
            Avancar(1, 12000);
            Avancar(1, 12002);
            Avancar(6, 12002);
            Avancar(300, 12019);
            Avancar(7, 12019);
            check(consultas == 13, "base • uma amostra após suspensão do PC não recupera o movimento antigo");
            Avancar(1, 12100);
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            Avancar(60, 12130);
            check(consultas == 14 && !janela.EstadoBandeja.Contains('%') && mouse.Comandos.Count == comandos &&
                mouse.Escritas == 0, "base • revogação interrompe consultas e nenhuma edição é enviada");
        }
        finally { janela.Close(); }
    }
}

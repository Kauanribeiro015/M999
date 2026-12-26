using M999;

static partial class TestesConexao
{
    internal static void TestarBateriaBandeja(string temp, Action<bool, string> check)
    {
        var agora = DateTimeOffset.Now;
        var radio = TestesBateria.Receptor();
        var mouse = new MouseTeste();
        int consultas = 0;
        bool semNivel = false;
        List<DispositivoUsb> aparelhos = [radio with { Transferencias = 10 }];
        var sessao = new SessaoUsb(() => aparelhos)
        {
            Monitor = new MonitorUsb { Agora = () => agora },
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) =>
            {
                int n = Interlocked.Increment(ref consultas);
                return semNivel ? null : new CargaUsb(90 - n, false, agora);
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
            Avancar(58, 188);
            check(consultas == 2, "bandeja • respeita o minuto entre leituras durante o uso");
            Avancar(1, 210);
            check(consultas == 3 && janela.EstadoBandeja.Contains("87%"), "bandeja • atualização periódica em uso");
            Avancar(1, 212);
            Avancar(30, 260);
            Avancar(29, 260);
            Avancar(1, null);
            Avancar(1, 300);
            Avancar(1, 2);
            check(consultas == 3, "bandeja • uso antigo e contador ausente ou reiniciado não autorizam consulta");
            semNivel = true;
            Avancar(1, 50);
            Avancar(5, 52);
            Avancar(10, 54);
            Avancar(20, 56);
            Avancar(1, 58);
            Avancar(600, 58);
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
            Avancar(60, null);
            check(sessao.Monitor.Ativo?.BateriaCabo?.Percentual == 80 && consultas == 10 && mouse.Escritas == 0 &&
                !janela.IsVisible, "bandeja • cabo mantém a leitura por minuto sem gravar configurações");
            radio = TestesBateria.Receptor() with { Instancia = 22 };
            semNivel = true;
            Avancar(1, 300);
            check(Esperar(() => consultas == 11 && !sessao.Ocupada), "bandeja • nova conexão inicia sem nível");
            Avancar(600, 302);
            check(consultas == 11, "bandeja • ao retomar o PC, uma tentativa vencida aguarda atividade");
            semNivel = false;
            Avancar(1, 380);
            check(consultas == 12 && janela.EstadoBandeja.Contains("78%") && mouse.Escritas == 0,
                "bandeja • retoma a medição após a pausa sem gravar no receptor");
        }
        finally { janela.Close(); }
    }
}

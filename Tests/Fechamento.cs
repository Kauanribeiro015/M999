using Avalonia.Controls;
using Avalonia.Threading;
using M999;

static partial class TestesConexao
{
    enum MomentoSaida { NaFila, NaEscrita, NaBateria }

    internal static void TestarFechamento(string temp, Action<bool, string> check)
    {
        Rodada(MomentoSaida.NaFila);
        Rodada(MomentoSaida.NaFila, conflito: true);
        Rodada(MomentoSaida.NaEscrita);
        Rodada(MomentoSaida.NaEscrita, recusar: true);
        Rodada(MomentoSaida.NaBateria);

        void Rodada(MomentoSaida momento, bool conflito = false, bool recusar = false)
        {
            var alvo = TestesBateria.Receptor();
            var mouse = new MouseTeste { IgnorarEscrita = recusar };
            Action? naEscrita = null, naBateria = null;
            var sessao = new SessaoUsb(() => [alvo])
            {
                VarreduraPeriodica = false,
                PortaVinculada = _ => true,
                TesteDePerfil = pacote =>
                {
                    if (pacote[3] == 6 && Interlocked.Exchange(ref naEscrita, null) is { } fechar)
                        Dispatcher.UIThread.Invoke(fechar);
                    return mouse.Trocar(pacote);
                },
                TransporteDeTeste = (_, _) =>
                {
                    if (Interlocked.Exchange(ref naBateria, null) is { } editar)
                        Dispatcher.UIThread.Invoke(editar);
                    return new CargaUsb(83, false, DateTimeOffset.Now);
                }
            };
            var loja = new Store(Path.Combine(temp, $"saida-{momento}-{conflito}-{recusar}"));
            loja.Data.Real = loja.Data.Portuguese = loja.Data.AutoConnect = true;
            var tela = new MainWindow(loja, sessao);
            bool fechou = false, solicitou = false;
            tela.Closed += (_, _) => fechou = true;
            var aviso = tela.FindControl<TextBlock>("NoticeText")!;

            void Fechar()
            {
                solicitou = true;
                tela.Close();
                tela.Close(); // dois pedidos não podem duplicar a escrita
            }

            void Editar()
            {
                loja.Data.Selected.Rate = 500;
                tela.Save(Parte.Taxa);
                if (conflito) mouse.Dados[12] = 2;
                if (momento == MomentoSaida.NaEscrita) naEscrita = Fechar;
                else Fechar();
            }

            if (momento == MomentoSaida.NaBateria) naBateria = Editar;
            tela.Show();
            try
            {
                if (momento != MomentoSaida.NaBateria)
                {
                    check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 83 && !sessao.Ocupada),
                        "saída • perfil e bateria disponíveis antes da edição");
                    if (conflito) tela.Hide(); // Sair pelo menu da bandeja
                    Editar();
                }
                if (conflito || recusar)
                {
                    var motivo = conflito ? "ajustes do mouse mudaram" : "mudanças parciais";
                    check(Esperar(() => !tela.AplicandoEdicoes && aviso.Text?.Contains(motivo) == true) &&
                        solicitou && !fechou && tela.IsVisible && aviso.IsEffectivelyVisible &&
                        mouse.Escritas == (conflito ? 0 : 6) && mouse.Dados[11] == 3,
                        $"saída • mantém a janela aberta com o aviso de {motivo}");
                    int escritas = mouse.Escritas;
                    tela.Close();
                    check(fechou && mouse.Escritas == escritas, "saída • fechar após o erro não repete o envio");
                }
                else
                {
                    check(Esperar(() => fechou) && solicitou && mouse.Dados[11] == 2 &&
                        mouse.Escritas == 6 && !mouse.Aberto && !sessao.Ocupada,
                        $"saída • {momento} aguarda a confirmação de uma única gravação");
                }
            }
            finally { if (!fechou) tela.Close(); }
        }
    }
}

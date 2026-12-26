using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    static void EscolherAjuste(MainWindow janela, int x, int y, int indice)
    {
        Clicar(janela, x, y);
        var opcoes = janela.FindControl<Canvas>("Choices")!.Children.OfType<ListBox>().Single();
        opcoes.ScrollIntoView(indice);
        Flush();
        var linha = (ListBoxItem)opcoes.ContainerFromIndex(indice)!;
        var ponto = linha.TranslatePoint(new Point(48, 12), janela)!.Value;
        Clicar(janela, (int)ponto.X, (int)ponto.Y);
    }

    static string Detalhes24(MainWindow janela)
    {
        var texto = janela.FindControl<Canvas>("ProfileUsb")!.GetVisualDescendants()
            .OfType<TextBlock>().SingleOrDefault(t => t.Name == "ConfirmedProfile");
        return texto == null ? "" : ToolTip.GetTip(texto) as string ?? "";
    }

    internal static void TestarDesempenho24(string pasta, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var mouse = new MouseTeste();
        var antes = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var sessao = new SessaoUsb(() => [radio])
        {
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) => new CargaUsb(80, false, DateTimeOffset.Now)
        };
        var loja = new Store(Path.Combine(pasta, "desempenho24"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        loja.Data.Selected.Sleep[0] = 15;
        loja.Data.Selected.Debounce = 6;
        loja.Data.Selected.Led = "Off";
        loja.Save();
        var janela = new MainWindow(loja, sessao);
        var esperado = antes.Dados.ToArray();
        int gravacoes = 0;
        void Conferir(string trecho)
        {
            gravacoes += 6;
            check(Esperar(() => Detalhes24(janela).Contains(trecho) && mouse.Escritas == gravacoes) &&
                mouse.Dados.SequenceEqual(esperado) && antes.Teclas.SequenceEqual(mouse.Botoes) && !janela.LinuxTools,
                $"2,4 GHz • gravação automática de {trecho} preserva os outros campos");
        }
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 80 && loja.Data.Current == 1),
                "2,4 GHz • sessão de teste iniciada pela porta");
            janela.ProfileAt(0);
            Clicar(janela, 115, 245);
            check(Detalhes24(janela).Contains("8 ms") && Detalhes24(janela).Contains("Respiração") &&
                Detalhes24(janela).Contains("Voltar → Voltar") && mouse.Escritas == 0,
                "2,4 GHz • enquanto aguarda o envio, F8 conserva a última leitura confirmada");
            esperado[77] = 15;
            esperado[81] = 0;
            esperado[1] = esperado[86] = 4;
            Conferir("Desligada");
            janela.ProfileAt(1);
            esperado = antes.Dados.ToArray();
            Conferir("Respiração");
            foreach (var (x, hz, codigo) in new[] { (650,125,0), (530,250,1), (410,500,2), (300,1000,3) })
            {
                Clicar(janela, x, 580);
                esperado[11] = (byte)codigo;
                Conferir(hz + " Hz");
            }
            Clicar(janela, 115, 282);
            foreach (var (item, ms) in new[] { (0,6), (2,12), (1,8) })
            {
                EscolherAjuste(janela, 634, 196, item);
                esperado[81] = (byte)item;
                Conferir(ms + " ms");
            }
            foreach (var (i, j, a, b) in new[] { (0,1,1,2), (2,4,3,10) })
            {
                EscolherAjuste(janela, 407, 348, i);
                EscolherAjuste(janela, 407, 423, j);
                esperado[79] = (byte)a;
                esperado[80] = (byte)b;
                Conferir($"2.4G {a}/{b} min");
            }
            foreach (var (item, codigo, nome) in new[] { (0,0,"Fixa"), (2,4,"Desligada"), (1,1,"Respiração") })
            {
                EscolherAjuste(janela, 634, 271, item);
                esperado[1] = esperado[86] = (byte)codigo;
                Conferir(nome);
            }
            check(antes.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)) &&
                loja.Data.Profiles[0].Sleep[0] == 15, "2,4 GHz • restaurados 213 bytes, preservada a preferência local de Bluetooth");
            sessao.Confirmar(MonitorUsb.Chave(radio), false);
            check(Detalhes24(janela) == "", "2,4 GHz • revogar a confirmação remove a leitura anterior");
        }
        finally { janela.Close(); }
    }
}

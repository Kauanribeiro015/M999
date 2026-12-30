using System.Text;
using M999;

static class Paridade30
{
    internal static void Conferir(string pasta, Action<bool, string> check)
    {
        // REC no aplicativo original. As seis ações foram inseridas no Xvfb,
        // sem usar o teclado da sessão do usuário. O USB de teste reteve o envio.
        const string arquivo = """
            {"Guid":"2026_12_29_22_05_30_599","MacroName":"macro_2","Version":64,"Events":[
              {"Button":14,"Type":10,"Action":"down","Delay":"60"},
              {"Button":14,"Type":10,"Action":"up","Delay":"192"},
              {"Button":1,"Type":1,"Action":"down","Delay":"90"},
              {"Button":1,"Type":1,"Action":"up","Delay":"270"},
              {"Button":16,"Type":10,"Action":"down","Delay":"60"},
              {"Button":16,"Type":10,"Action":"up","Delay":"10"}]}
            """;
        static Sequence Ler(byte[] dados) =>
            Store.ImportarArquivo<Sequence>(new MemoryStream(dados), "macro_2.mac");
        var macro = Ler(Encoding.UTF8.GetBytes(arquivo));
        check(macro.DelayAfter && macro.Steps[2] == new Step("LB", Stroke.Down, 90) &&
            macro.Steps[3] == new Step("LB", Stroke.Up, 270), "3.0 • arquivo original conserva a duração do clique");
        var loja = new Store(pasta);
        var a = loja.Data.Selected;
        loja.Data.AdicionarCompartilhada(macro);
        a.Keys[3] = new Binding(Mode.Macro, macro.Name);
        var banco = new MacrosMouse();
        var vinculo = banco.Vincular(a, a.Keys[3]);
        var eventos = banco.Montar()![22..];
        check(vinculo.SequenceEqual(new byte[] { 0x70, 0, 0 }) &&
            Convert.ToHexString(eventos) == "3C008A0EC0000A0E5A0081010E0101013C008A100A000A10",
            "3.0 • vínculo e 24 bytes de eventos iguais aos enviados pelo original");
        check(macro.MesmosEventos(Ler(ArquivosWindows.ExportarMacro(macro))),
            "3.0 • exportar e reimportar preserva o sentido dos intervalos");
        var clique = new Sequence { Name = "Longo", DelayAfter = true, Steps = [
            new("LB", Stroke.Click, 60000), new("Wait", Stroke.Wait, 5535)] };
        var longo = Ler(ArquivosWindows.ExportarMacro(clique));
        check(longo.DelayAfter && longo.Steps.SequenceEqual([
            new Step("LB", Stroke.Down, 0), new Step("LB", Stroke.Up, 60000), new Step("Wait", Stroke.Wait, 5535)]),
            "3.0 • a espera de 65535 ms permanece depois de soltar o botão");
        clique.Steps.Add(new("Wait", Stroke.Wait, 1));
        bool rejeitada = false;
        try { ArquivosWindows.ExportarMacro(clique); }
        catch (InvalidDataException) { rejeitada = true; }
        check(rejeitada, "3.0 • uma espera acima de 65535 ms não pode voltar a zero");
        var anterior = Store.Copy(a);
        anterior.Macros[0].DelayAfter = false;
        var antigo = new MacrosMouse();
        antigo.Vincular(anterior, a.Keys[3]);
        check(antigo.Montar()![22] == 192 && antigo.Montar()![42] == 60 &&
              !macro.MesmosEventos(anterior.Macros[0]), "3.0 • formato da Preview 6 mantém a rotação de pausas");
        var acoes = MacroLinux.Preparar(macro);
        check(acoes.Count == 12 && acoes[0].Espera == 0 && acoes[1].Espera == 60 &&
            acoes.Where(x => x.Tipo == 0).Select(x => x.Espera).SequenceEqual([60,192,90,270,60,10]),
            "3.0 • reprodução local usa as mesmas seis esperas");
        var b = new Profile();
        loja.Add(b, "Profile2", selecionar: false);
        check(a == loja.Data.Selected && b.Macros.Single() == macro && b.Keys[3].Type == Mode.Mouse,
            "3.0 • adicionar perfil mantém seleção e compartilha apenas a sequência");
        b.Keys[4] = a.Keys[3];
        loja.Save();
        var nova = new Store(pasta);
        var perfis = nova.Data.Profiles;
        var compartilhada = perfis[1].Macros.Single();
        check(compartilhada == perfis[0].Macros.Single() && compartilhada.MesmosEventos(macro),
            "3.0 • reabrir reconecta referências iguais");
        nova.Data.Renomear(compartilhada, "Atalho");
        check(perfis[0].Keys[3].Value == "Atalho" && perfis[1].Keys[4].Value == "Atalho",
            "3.0 • renomear atualiza somente as atribuições da biblioteca");
        var independente = new Sequence { Name = "Atalho", Steps = [new Step("5", Stroke.MoveLeft, 30)] };
        nova.Add(new Profile { Macros = [independente] }, "Legado");
        nova.Data.Remover(compartilhada);
        check(perfis[0].Macros.Count == 0 && perfis[1].Macros.Count == 0 &&
            perfis[0].Keys[3].Value == "Forward" && perfis[1].Keys[4].Value == "Backward" &&
            perfis[2].Macros.Single() == independente, "3.0 • nomes iguais de macro local não misturam perfis");
    }
}

static partial class TestesConexao
{
    // Mesmos valores e mesma sequência da comparação no Wine. A janela é
    // renderizada em memória e não precisa de uma conexão com o dispositivo.
    internal static void CapturarComparacao(string temp, string fotos, Action<bool, string> check)
    {
        var loja = new Store(Path.Combine(temp, "comparacao-30"));
        var d = loja.Data;
        d.Real = false;
        d.Battery = 98;
        d.Selected.Debounce = 6;
        d.Selected.Led = "Steady";
        d.Selected.Sleep = [3, 5, 3, 3];
        var janela = new MainWindow(loja);
        janela.Show();
        try
        {
            Flush();
            Captura(janela, fotos, "3.0-Botoes");
            Clicar(janela, 110, 248);
            Captura(janela, fotos, "3.0-DPI");
            Clicar(janela, 110, 282);
            Captura(janela, fotos, "3.0-Desempenho");
            Clicar(janela, 190, 110);
            Clicar(janela, 541, 435);
            check(d.Current == 0 && d.Profiles.Count == 2, "3.0 • criação mantém Profile1 e cria Profile2");
            Captura(janela, fotos, "3.0-Adicionar");
        }
        finally { janela.Close(); }

        d.Current = 1;
        d.Selected.Interval = 75;
        d.AdicionarCompartilhada(new Sequence { Name = "macro_1", DelayAfter = true });
        d.AdicionarCompartilhada(new Sequence { Name = "macro_2", DelayAfter = true, Steps = [
            new("K", Stroke.Down, 60), new("K", Stroke.Up, 192),
            new("LB", Stroke.Down, 90), new("LB", Stroke.Up, 270),
            new("M", Stroke.Down, 60), new("M", Stroke.Up, 10)] });
        loja.Save();
        var segunda = new MainWindow(loja);
        segunda.Show();
        try
        {
            Flush();
            Clicar(segunda, 110, 210);
            Clicar(segunda, 314, 241);
            Clicar(segunda, 680, 353);
            Captura(segunda, fotos, "3.0-Macros");
        }
        finally { segunda.Close(); }
    }
}

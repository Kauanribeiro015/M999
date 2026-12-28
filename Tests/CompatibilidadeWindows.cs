using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using M999;

static class CompatibilidadeWindows
{
    internal static void Testar(Action<bool, string> check)
    {
        static Profile Importar(byte[] bytes) =>
            Store.ImportarArquivo<Profile>(new MemoryStream(bytes), "Teste.windows.json");
        static Sequence LerMacro(byte[] bytes) =>
            Store.ImportarArquivo<Sequence>(new MemoryStream(bytes), "Movimento.mac");
        void Recusar(Action operacao, string descricao)
        {
            try { operacao(); }
            catch (InvalidDataException) { check(true, descricao); return; }
            check(false, descricao);
        }

        var fabrica = ArquivosWindows.ExportarPerfil(new Profile());
        var raiz = JsonNode.Parse(fabrica)!;
        var dispositivo = raiz["Device"]![0]!;
        var niveis = dispositivo["DPIStages"]!["StageDPIs"]!.AsArray();
        var teclas = dispositivo["KeyList"]!.AsArray();
        check(niveis.Count == 6 && niveis[1]!["StageDPIX"]!.GetValue<int>() == 790 &&
            niveis[5]!["StageDPIX"]!.GetValue<int>() == 519 && teclas.Count == 57 &&
            teclas[3]!["Assignment"]!.GetValue<int>() == 0x101000 &&
            teclas[4]!["Assignment"]!.GetValue<int>() == 0x100800, "Windows • posições de fábrica e ordem dos laterais");
        check(raiz["AppLink"]!.GetValue<bool>() == false && raiz["AppPath"]!.GetValue<string>() == "" &&
            dispositivo["MacroInfo"] == null && raiz["Format"] == null, "Windows • perfil sem vínculos externos ou dados da sessão");

        // Os exemplos publicados também exercitam a leitura sem depender do instalador.
        string exemplos = Path.Combine(AppContext.BaseDirectory, "Exemplos");
        var exemplo = Importar(File.ReadAllBytes(Path.Combine(exemplos, "TesteM999.windows.json")));
        check(exemplo.Name == "TesteM999" && exemplo.Active == 1 && exemplo.Rate == 500 &&
            exemplo.Dpi.SequenceEqual([400, 800, 1600, 2400, 3600]) &&
            exemplo.Enabled.SequenceEqual([true, true, true, false, true]) &&
            exemplo.Sleep.SequenceEqual([1, 10, 5, 15]) && exemplo.Debounce == 12 && exemplo.Led == "Steady",
            "Windows • o perfil de exemplo mantém 800 DPI, 500 Hz e os ajustes de desempenho");
        using var arquivoLinux = File.OpenRead(Path.Combine(exemplos, "Movimento-M999.json"));
        var movimento = Store.Import<Sequence>(arquivoLinux);
        var movimentoWin = LerMacro(File.ReadAllBytes(Path.Combine(exemplos, "Movimento.mac")));
        check(movimento.Name == movimentoWin.Name && movimento.Steps.SequenceEqual(movimentoWin.Steps),
            "Windows • o .mac de exemplo corresponde à sequência do backup Linux");

        if (Environment.GetEnvironmentVariable("M999_TESTE_MAC_WINDOWS") is string arquivo)
        {
            using var entrada = File.OpenRead(arquivo);
            var original = Store.ImportarArquivo<Sequence>(entrada, Path.GetFileName(arquivo));
            var volta = LerMacro(ArquivosWindows.ExportarMacro(original));
            check(volta.Name == original.Name && volta.Steps.SequenceEqual(original.Steps),
                "Redragon • nome, ações e pausas da macro externa preservados");
        }

        if (Environment.GetEnvironmentVariable("M999_TESTE_PADRAO_WINDOWS") is string caminho)
        {
            var dadosPadrao = File.ReadAllBytes(caminho);
            var original = JsonNode.Parse(dadosPadrao)!;
            var padrao = Importar(dadosPadrao);
            var gerado = JsonNode.Parse(ArquivosWindows.ExportarPerfil(padrao))!;
            check(!JsonNode.DeepEquals(original["profileUUID"], gerado["profileUUID"]),
                "Redragon • cada exportação tem seu próprio identificador");
            gerado["profileUUID"] = original["profileUUID"]!.DeepClone();
            check(JsonNode.DeepEquals(gerado, original),
                "Redragon • todos os campos do perfil de fábrica coincidem, exceto o identificador");
        }

        var p = new Profile
        {
            Name = "Ação", Enabled = [false, true, true, false, true], Active = 2,
            Dpi = [100, 800, 1600, 30002, 45000], Sleep = [1, 30, 15, 2]
        };
        p.Keys[1] = new Binding(Mode.Keyboard, "Control + F10");
        p.Keys[2] = new Binding(Mode.Office, "Control + C");
        p.Keys[3] = Binding.Fire(100, 3);
        p.Keys[4] = new Binding(Mode.Media, "Mute");
        foreach (var taxa in Profile.Rates)
        foreach (var (led, clique) in new[] { ("Steady", 6), ("Breath", 8), ("Off", 12) })
        {
            p.Rate = taxa;
            p.Led = led;
            p.Debounce = clique;
            var bytes = ArquivosWindows.ExportarPerfil(p);
            var lido = Importar(bytes);
            check(Store.Export(lido).SequenceEqual(Store.Export(p)),
                $"Windows • ida e volta de níveis, botões e desempenho em {taxa} Hz, {clique} ms, {led}");
        }

        raiz["AppLink"] = true;
        raiz["AppPath"] = "ignorar.exe";
        raiz["GameImagePath"] = "../ignorar";
        var limpo = ArquivosWindows.ExportarPerfil(Importar(Encoding.UTF8.GetBytes(raiz.ToJsonString())));
        check(!Encoding.UTF8.GetString(limpo).Contains("ignorar"), "Windows • descarta caminhos recebidos ao reexportar");
        Recusar(() => Store.Import<Profile>(new MemoryStream(fabrica)), "Windows • perfil externo não substitui um backup Linux");
        Recusar(() => LerMacro(fabrica), "Windows • perfil não é macro");

        var seq = new Sequence { Name = "Movimento", Steps =
            [new("80", Stroke.MoveRight, 100), new("80", Stroke.MoveLeft, 480)] };
        p.Macros.Add(seq);
        p.Keys[3] = new Binding(Mode.Preserved, "710001");
        p.Keys[4] = new Binding(Mode.Macro, seq.Name) { Release = ReleaseMode.Counted, Count = 2 };
        var antes = Store.Export(p);
        check(ArquivosWindows.BotoesSemEquivalente(p).SequenceEqual([3, 4]),
            "Windows • sinaliza o índice desconhecido e a macro vinculada");
        Recusar(() => ArquivosWindows.ExportarPerfil(p), "Windows • sem consentimento não troca botões por padrões");
        var separado = Importar(ArquivosWindows.ExportarPerfil(p, permitirPadroes: true));
        check(separado.Keys.Take(3).SequenceEqual(p.Keys.Take(3)) &&
            separado.Keys.Skip(3).SequenceEqual(new Profile().Keys.Skip(3)) && separado.Macros.Count == 0 &&
            antes.SequenceEqual(Store.Export(p)), "Windows • só a cópia recebe as funções padrão dos botões indicados");
        var mac = ArquivosWindows.ExportarMacro(seq);
        using var documento = JsonDocument.Parse(mac);
        var dados = documento.RootElement;
        var eventos = dados.GetProperty("Events");
        check(dados.GetProperty("Version").GetInt32() == 64 && dados.GetProperty("Guid").GetString()?.Length > 0 &&
            eventos[0].GetProperty("Delay").GetString() == "100" && eventos[1].GetProperty("Delay").GetString() == "480" &&
            eventos[0].GetProperty("Type").GetInt32() == 4 && eventos[0].GetProperty("Action").GetString() == "up" &&
            eventos[1].GetProperty("Action").GetString() == "down" && eventos[1].GetProperty("Button").GetInt32() == 80,
            "Windows • .mac mantém a espera antes de cada movimento, sem a rotação do banco USB");
        Recusar(() => Importar(mac), "Windows • macro não é perfil");
        var legado = LerMacro(Encoding.UTF8.GetBytes("""
            {"Events":[{"Type":"5","Action":"down","Delay":65535,"Button":"7"}]}
            """));
        check(legado.Name == "Movimento" && legado.Steps.SequenceEqual(
            [new Step("Wait", Stroke.Wait, 60000), new Step("7", Stroke.MoveUp, 5535)]) &&
            LerMacro(ArquivosWindows.ExportarMacro(legado)).Steps.SequenceEqual(legado.Steps),
            "Windows • aceita o formato anterior, nome do arquivo e a espera máxima de 65535 ms");
        seq.Steps = Enumerable.Repeat(new Step("A", Stroke.Click, 15), 30).ToList();
        check(LerMacro(ArquivosWindows.ExportarMacro(seq)).Steps.Count == 60, "Windows • 30 cliques ocupam 60 eventos");
        seq.Steps.Add(new("1", Stroke.MoveDown, 0));
        Recusar(() => ArquivosWindows.ExportarMacro(seq), "Windows • não corta silenciosamente o evento 61");
        seq.Steps = [new("A", Stroke.Down, 0)];
        Recusar(() => ArquivosWindows.ExportarMacro(seq), "Windows • não exporta tecla presa");
    }
}

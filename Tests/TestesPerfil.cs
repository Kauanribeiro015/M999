using System.Buffers.Binary;
using M999;

// Protocolo em memória. Nunca abre /dev nem usa arquivos pessoais.
internal sealed class MouseTeste
{
    internal byte[] Base = new byte[24], Botoes = new byte[126], Dados = new byte[87];
    internal byte[] Banco = new byte[MacrosMouse.Capacidade];
    internal List<int> Comandos = [];
    internal bool Online = true, IgnorarEscrita, Aberto;
    internal int Escritas => Comandos.Count(n => n is 1 or 2 or 6 or 9 or 0x15);

    internal MouseTeste()
    {
        Base[0] = 0xaa; Base[1] = 0x55; Base[5] = 42; Base[6] = 24; Base[7] = 21; Base[9] = 0x70;
        Dados[1] = Dados[86] = 1;
        Dados[11] = 3;
        Dados[12] = 1;
        int[] x = [390, 790, 1590, 2390, 3190, 519];
        for (int i = 0; i < 6; i++)
        {
            Dados[14 + i * 9] = 1;
            BinaryPrimitives.WriteUInt16LittleEndian(Dados.AsSpan(16 + i * 9), (ushort)x[i]);
            Dados[18 + i * 9] = 61;
            Dados[22 + i * 9] = 249;
        }
        Dados[77] = Dados[79] = 3;
        Dados[78] = Dados[80] = 10;
        Dados[81] = 1;
        Dados[85] = 7;
        PerfilMouse.Fabrica.CopyTo(Botoes, 0);
        Botoes[125] = 128;
    }

    internal byte[] Trocar(byte[] pacote)
    {
        if (pacote.Length != 64 || pacote[0] != 4 || pacote[7] != 0 ||
            BinaryPrimitives.ReadUInt16LittleEndian(pacote.AsSpan(1)) != pacote.Skip(3).Sum(b => b))
            throw new Exception("Cabeçalho inválido.");
        int id = pacote[3], n = pacote[4], pos = BinaryPrimitives.ReadUInt16LittleEndian(pacote.AsSpan(5));
        if (n > 24 || pacote.Skip(id is 6 or 9 or 0x15 ? 8 + n : 8).Any(b => b != 0))
            throw new Exception("Bloco de dados inválido.");
        Comandos.Add(id);
        byte[] r = [.. pacote];
        switch (id)
        {
            case 0xaa: r[8] = Online ? (byte)255 : (byte)0; break;
            case 3: Base.CopyTo(r, 8); break;
            case 5: Array.Copy(Dados, pos, r, 8, n); break;
            case 7: PerfilMouse.Fabrica.CopyTo(r, 8); break;
            case 8: Array.Copy(Botoes, pos, r, 8, n); break;
            case 1 when !Aberto: Aberto = true; break;
            case 2 when Aberto: Aberto = false; break;
            case 0x15 when Aberto:
                if (!IgnorarEscrita) Array.Copy(pacote, 8, Banco, pos, n);
                break;
            case 6 or 9 when Aberto:
                if (!IgnorarEscrita) Array.Copy(pacote, 8, id == 6 ? Dados : Botoes, pos, n);
                break;
            default: throw new Exception("Comando fora da sequência.");
        }
        return r;
    }
}

static class TestesPerfil
{
    internal static void Executar(string temp, Action<bool, string> check)
    {
        TestesAutomatico.Executar(temp, check);
        TestesCabo.Executar(temp, check);
        CompatibilidadeWindows.Testar(check);
        Paridade30.Conferir(Path.Combine(temp, "paridade-30"), check);
        var radio = TestesBateria.Receptor();
        var m = new MouseTeste();
        string pasta = Path.Combine(temp, "perfis");
        var origem = Vinculo.PeloUsuario;
        List<DispositivoUsb> listar() => [radio];
        PerfilMouse Ler() => HidLinux.LerPerfil(radio, origem, listar, default, m.Trocar);
        void Recusa(Action acao, string msg)
        {
            try { acao(); }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or OperationCanceledException)
            { check(true, msg); return; }
            check(false, msg);
        }
        origem = Vinculo.Candidato;
        Recusa(() => Ler(), "configurações exigem confirmação humana");
        origem = Vinculo.PeloUsuario;
        Recusa(() => HidLinux.LerPerfil(radio, origem, () => [radio, radio], default, m.Trocar), "dois receptores bloqueiam o acesso");
        Recusa(() => HidLinux.LerPerfil(radio, origem, () => [radio, radio with { VidPid = "320f:22a4" }], default, m.Trocar), "cabo bloqueia a leitura do perfil");
        Recusa(() => HidLinux.LerPerfil(radio, origem, listar, new(true), m.Trocar), "cancelamento anterior à consulta");
        check(m.Comandos.Count == 0, "nenhum pacote sem validação");
        m.Online = false;
        Recusa(() => Ler(), "mouse adormecido não devolve perfil antigo");
        m.Online = true;
        m.Base[9] = 0x71;
        Recusa(() => Ler(), "rejeita outro sensor");
        m.Base[9] = 0x70;
        foreach (int i in new[] { 0, 1, 3, 4, 5, 6, 7 })
            Recusa(() => HidLinux.LerPerfil(radio, origem, listar, default, p =>
            {
                var resposta = m.Trocar(p);
                resposta[i]++;
                return resposta;
            }), $"resposta divergente no byte {i}");
        Recusa(() => HidLinux.LerPerfil(radio, origem, listar, default, p => m.Trocar(p)[..8]), "resposta truncada");
        var lido = Ler();
        var p = lido.Carregar(new Profile());
        check(m.Escritas == 0 && p.Rate == 1000 && p.Active == 1 && p.Dpi.SequenceEqual([400,800,1600,2400,3200]) &&
            p.Enabled.All(x => x), "perfil recebido • DPI e taxa USB");
        check(p.Sleep.SequenceEqual([3,10,3,10]) && p.Debounce == 8 && p.Led == "Breath" &&
            p.Keys.SequenceEqual(new Profile().Keys), "perfil recebido • desempenho e ordem física dos botões");
        var local = Store.Copy(p);
        var exemplo = new Sequence { Name = "Local" };
        local.Macros.Add(exemplo);
        local.Keys[3] = new Binding(Mode.Macro, exemplo.Name) { Release = ReleaseMode.Counted, Count = 255 };
        local.RenameMacro(exemplo, "Nova");
        check(local.Keys[3] is { Value: "Nova", Count: 255, Release: ReleaseMode.Counted },
            "renomear mantém modo e quantidade da macro");
        var salvo = Store.Import<Profile>(new MemoryStream(Store.Export(local)));
        check(salvo.Keys[3] == local.Keys[3], "exporta e importa os parâmetros da macro");
        local.RemoveMacro(exemplo);
        check(local.Keys[3] == p.Keys[3], "exclusão remove também vínculos de repetição");
        foreach (var b in new Binding[] { Binding.Fire(30, 4), new(Mode.SystemKey, "Sleep"), new(Mode.Media, "Email") })
        {
            local.Keys[3] = b;
            Store.Validate(local);
            check(lido.Alterar(local, Parte.Botoes).Botao(3) == b, "gravação e leitura de " + b.Value);
            check(lido.Alterar(local, Parte.Dpi).Teclas.SequenceEqual(lido.Teclas), "DPI preserva a tabela com " + b.Value);
        }
        check(ComandosMouse.Codificar(Binding.Fire(50, 2)).SequenceEqual(new byte[] { 0x14, 50, 2 }),
            "disparo padrão preserva o comando conhecido de clique duplo");
        foreach (var b in new Binding[] { Binding.Fire(0, 2), Binding.Fire(256, 2), Binding.Fire(10, 0),
            new(Mode.SystemKey, "Outra"), new(Mode.Media, "Outra"), new Binding(Mode.Mouse, "LB") { Count = 42 } })
        {
            local.Keys[3] = b;
            Recusa(() => Store.Validate(local), "perfil local inválido • " + b.Type);
        }
        Parte todos = Parte.Dpi | Parte.Taxa | Parte.Desempenho | Parte.Botoes;
        check(lido.Igual(lido.Alterar(p, todos)), "ida e volta preserva todos os bytes");
        check(lido.Diferencas(new Profile()) == Parte.Nenhuma, "perfil novo coincide com os ajustes do M999 de referência");
        var alto = Store.Copy(p);
        alto.Dpi[0] = 45000;
        Store.Validate(alto);
        var limite = lido.Alterar(alto, Parte.Dpi);
        check(BinaryPrimitives.ReadUInt16LittleEndian(limite.Dados[16..]) == 44990 &&
            limite.Carregar(p).Dpi[0] == 45000, "45000 DPI no sensor 0070");
        foreach (int valor in new[] { 100, 29999, 30000, 30001, 42001, 44999 })
        {
            alto.Dpi[0] = valor;
            var ajustado = lido.Alterar(alto, Parte.Dpi);
            check(ajustado.Carregar(p).Dpi[0] == (valor > 30000 ? valor + 1 : valor) &&
                ajustado.Diferencas(alto) == Parte.Nenhuma, "arredondamento do sensor • " + valor);
        }
        alto.Dpi[0] = 45000;
        check(lido.Igual(lido.Alterar(alto, Parte.Taxa)), "DPI local não interfere nos demais grupos");
        alto.Dpi[0]++;
        Recusa(() => Store.Validate(alto), "perfil recusa DPI acima de 45000");
        p.Keys[0] = new(Mode.Mouse, "RB");
        Recusa(() => lido.Alterar(p, Parte.Botoes), "clique esquerdo obrigatório");
        p.Keys[0] = new(Mode.Mouse, "LB");
        p.Keys[3] = new(Mode.Keyboard, "Sem mapeamento");
        Recusa(() => lido.Alterar(p, Parte.Botoes), "tecla desconhecida permanece local");
        p.Keys[3] = new(Mode.Keyboard, "Control + C");
        p.Keys[4] = new(Mode.Dpi, "DPI Cycle");
        p.Keys[2] = new(Mode.Media, "Volume +");
        p.Dpi[0] = 42000;
        p.Active = 0;
        p.Enabled[2] = false;
        p.Rate = 125;
        p.Sleep = [1,2,15,30];
        p.Led = "Off";
        p.Debounce = 12;
        var mudado = lido.Alterar(p, todos);
        check(mudado.Dados[14] == 1 && mudado.Dados[32] == 0 && mudado.Dados[12] == 0 &&
            BinaryPrimitives.ReadUInt16LittleEndian(mudado.Dados[16..]) == 41990 && mudado.Dados[11] == 0 &&
            mudado.Dados[81] == 2 && mudado.Dados[1] == 4 && mudado.Dados[86] == 4, "codifica valores de DPI, LED, taxa e debounce");
        check(mudado.Teclas.Slice(3,3).SequenceEqual(new byte[]{0x30,0xe9,0}) &&
            mudado.Teclas.Slice(9,6).SequenceEqual(new byte[]{0x13,3,0,0x20,1,6}) &&
            mudado.Teclas[15..].SequenceEqual(lido.Teclas[15..]), "atribuições e teclas extras preservadas");
        check(mudado.Dados[59..77].SequenceEqual(lido.Dados[59..77]) && mudado.Dados[85] == 7 &&
            mudado.Dados[18] == 61 && mudado.Dados[22] == 249 && mudado.Diferencas(p) == Parte.Nenhuma,
            "preserva campos reservados e o eixo Y");
        PerfilMouse Aplicar(Parte partes) => HidLinux.AplicarPerfil(radio, origem, listar, default,
            new(lido, p, partes, pasta), m.Trocar);
        Recusa(() => Aplicar(Parte.Nenhuma), "só grava diferenças selecionadas");
        m.Dados[10]++;
        Recusa(() => Aplicar(todos), "perfil alterado depois da revisão bloqueia escrita");
        m.Dados[10]--;
        check(m.Escritas == 0, "rejeições sem nenhum comando de gravação");
        var resultado = Aplicar(todos);
        check(resultado.Igual(mudado) && !m.Aberto && m.Comandos.Where(n => n is 1 or 2 or 6 or 9)
            .SequenceEqual([1,6,6,6,6,2,1,9,9,9,9,9,9,2]), "gravação simulada por blocos, encerramento e releitura");
        using (var copia = File.OpenRead(Directory.GetFiles(Path.Combine(pasta, "antes-de-aplicar")).Single()))
            check(lido.Diferencas(Store.Import<Profile>(copia)) == Parte.Nenhuma, "backup importável do perfil anterior");
        m = new MouseTeste { IgnorarEscrita = true };
        Recusa(() => Aplicar(todos), "releitura divergente não informa sucesso");
        check(!m.Comandos.Contains(9) && m.Comandos.Count(n => n == 6) == 4, "falha impede a próxima gravação e não repete o envio");
        m = new MouseTeste();
        var soTaxa = Aplicar(Parte.Taxa);
        check(m.Dados[11] == 0 && !m.Comandos.Contains(9) && soTaxa.Igual(lido.Alterar(p, Parte.Taxa)), "somente a taxa selecionada é atualizada");
        m = new MouseTeste();
        m.Botoes[3] = 0x70;
        var desconhecido = Ler();
        Recusa(() => desconhecido.Alterar(p, Parte.Botoes), "macros desconhecidas protegidas");
        check(desconhecido.Alterar(p, Parte.Dpi).Teclas.SequenceEqual(m.Botoes), "DPI não modifica funções desconhecidas");
        m = new MouseTeste();
        var auxiliar = desconhecido.Carregar(new Profile());
        check(auxiliar.Keys[2] is { Type: Mode.Preserved, Value: "700400" } && auxiliar.Keys[1].Value == "RB",
            "um vínculo de macro não esconde os demais botões");
        auxiliar.Keys[4] = Binding.Fire(255, 255);
        var parcial = desconhecido.Alterar(auxiliar, Parte.Botoes, 1 << 4);
        check(parcial.Teclas[..9].SequenceEqual(desconhecido.Teclas[..9]) &&
            parcial.Teclas[9..12].SequenceEqual(new byte[] { 0x14, 255, 255 }) &&
            parcial.Teclas[12..].SequenceEqual(desconhecido.Teclas[12..]), "grava só o botão marcado");
        Recusa(() => desconhecido.Alterar(auxiliar, Parte.Botoes, 0), "sem botão marcado não grava a tabela");
        Recusa(() => desconhecido.Alterar(auxiliar, Parte.Botoes, 32), "protege posições extras da tabela");
        Recusa(() => ComandosMouse.Codificar(Binding.Fire(9, 1)), "mínimo de dez milissegundos no mouse");
        Recusa(() => ComandosMouse.Codificar(new Binding(Mode.Preserved, "400100")), "texto preservado nunca vira comando");
        string[] midia = ["308301","30CD00","30B700","30B600","30B500","30EA00","30E900","30E200",
            "302302","302702","302602","302402","302502","302A02","302102","309401","309201","308A01"];
        void ConferirCodigos(Mode tipo, string[] nomes, string[] codigos)
        {
            for (int i = 0; i < nomes.Length; i++)
            {
                var b = new Binding(tipo, nomes[i]);
                var bytes = Convert.FromHexString(codigos[i]);
                check(bytes.SequenceEqual(ComandosMouse.Codificar(b)) && ComandosMouse.Decodificar(bytes) == b,
                    $"Windows • {tipo} • {nomes[i]}");
            }
        }
        ConferirCodigos(Mode.Media, Profile.MediaMenu, midia);
        ConferirCodigos(Mode.SystemKey, Profile.SystemKeys, ["400100","400200","400400"]);
        ConferirCodigos(Mode.Office, Profile.OfficeKeys, ["201012","201011","20101D","201016","201006","20101B",
            "201019","201009","201004","20102D","20102E"]);
        ConferirCodigos(Mode.Keyboard, ["NumPad1","Control + K","NumPad0","OemMinus","OemPlus","F12","Apps"],
            ["200059","20010E","200062","20002D","20002E","200045","200065"]);
        var seq = new Sequence { Name = "Teclas", Steps = [
            new("LeftCtrl", Stroke.Down, 0), new("K", Stroke.Click, 300), new("LeftCtrl", Stroke.Up, 1),
            new("LB", Stroke.Click, 20), new("-", Stroke.Wait, 5), new("6", Stroke.MoveLeft, 10),
            new("1", Stroke.MoveDown, 0)] };
        byte[] eventosEditor = Convert.FromHexString("000089012C018A0E00000A0E0100090114008101000001010F00840600000501");
        check(MacrosMouse.CodificarEventos(seq).SequenceEqual(eventosEditor), "macro • teclas, clique, espera, movimento e ordem dos bytes");
        foreach (Stroke direcao in new[] {Stroke.MoveLeft, Stroke.MoveRight, Stroke.MoveUp, Stroke.MoveDown})
        {
            byte[] tipos = [0x84, 4, 0x85, 5];
            check(MacrosMouse.CodificarEventos(new() { Steps = [new("255", direcao, 0)] })[2] ==
                tipos[(int)direcao - (int)Stroke.MoveLeft], "eixo e sentido • " + direcao);
        }
        foreach (var invalida in new Sequence[] { new(), new() { Steps = [new("K", Stroke.Down, 0)] },
            new() { Steps = [new("K", Stroke.Up, 0)] }, new() { Steps = [new("?", Stroke.Click, 0)] },
            new() { Steps = [new("-", Stroke.Wait, 60000), new("A", Stroke.Click, 6000)] },
            new() { Steps = [new("B", Stroke.Click, 0), new("-", Stroke.Wait, 50)] },
            new() { Steps = Enumerable.Repeat(new Step("A", Stroke.Click, 1), 31).ToList() } })
            Recusa(() => MacrosMouse.CodificarEventos(invalida), "macro não representável recusada antes da escrita");
        var perfilMacro = new Profile { Macros = [seq, new() { Name = "Mover", Steps = [new("1", Stroke.MoveUp, 20)] }] };
        perfilMacro.Keys[2] = new Binding(Mode.Macro, "Teclas");
        perfilMacro.Keys[3] = perfilMacro.Keys[2] with { Release = ReleaseMode.Counted, Count = 4 };
        perfilMacro.Keys[4] = new Binding(Mode.Macro, "Mover") { Release = ReleaseMode.ReleaseStop };
        var teclasTeste = lido.Teclas.ToArray();
        Convert.FromHexString("200F30").CopyTo(teclasTeste, 6);
        var longo = new PerfilMouse(lido.Dados.ToArray(), teclasTeste);
        check(longo.Carregar(new Profile()).Keys[1].Value == "Alt + Control + Shift + Meta + OemCloseBrackets" &&
            longo.Alterar(longo.Carregar(new Profile()), Parte.Botoes, 2).Igual(longo),
            "combinação longa de quatro modificadores pode ser lida e gravada");
        teclasTeste[6] = 0xfe;
        var comIncognita = new PerfilMouse(lido.Dados.ToArray(), teclasTeste);
        Recusa(() => comIncognita.Planejar(perfilMacro, Parte.Botoes, 28), "botão desconhecido protege o banco de macros");
        teclasTeste = lido.Teclas.ToArray();
        teclasTeste[123] = 0x71;
        var posicaoExtra = new PerfilMouse(lido.Dados.ToArray(), teclasTeste);
        Recusa(() => posicaoExtra.Planejar(perfilMacro, Parte.Botoes, 28), "macro na última posição protege todo o banco");
        var plano = lido.Planejar(perfilMacro, Parte.Botoes, 28);
        var banco = plano.Banco!;
        byte[] eventosUsb = Convert.FromHexString("2C01890100008A0E01000A0E14000901000081010F0001010000840600000501");
        check(banco.Length == 64 && banco[..24].SequenceEqual(Convert.FromHexString("AA5540000200000000000000000000001400380008000000")) &&
            banco[24..56].SequenceEqual(eventosUsb) && banco[56..].SequenceEqual(Convert.FromHexString("0100000014008501")),
            "banco • pausas independentes por sequência, inclusive após cliques e esperas somadas");
        var macroLimite = new Sequence { Name = "Limite", Steps = [
            new("3", Stroke.MoveUp, 37), new("-", Stroke.Wait, 60000), new("2", Stroke.MoveRight, 5535),
            new("1", Stroke.MoveLeft, 258)] };
        var repetido = new MacrosMouse();
        repetido.Vincular(new Profile { Macros = [macroLimite] }, new Binding(Mode.Macro, macroLimite.Name));
        var eventosLimite = Convert.FromHexString("FFFF85030201040225008401");
        check(repetido.Montar()![22..].SequenceEqual(eventosLimite) &&
            repetido.Montar()![22..].SequenceEqual(eventosLimite) &&
            MacrosMouse.CodificarEventos(macroLimite).SequenceEqual(Convert.FromHexString("25008503FFFF040202018401")),
            "banco • montar duas vezes preserva as ações, as esperas originais e os 16 bits de cada pausa");
        check(plano.Depois.Teclas.Slice(3, 3).SequenceEqual(Convert.FromHexString("700000")) &&
            plano.Depois.Teclas.Slice(9, 6).SequenceEqual(Convert.FromHexString("700101710004")),
            "dois botões usam a mesma sequência com modos independentes");
        foreach (var modo in Enum.GetValues<ReleaseMode>())
        {
            var b = new Binding(Mode.Macro, "Teclas") { Release = modo, Count = modo == ReleaseMode.Counted ? 255 : 0 };
            byte[] codigo = new MacrosMouse().Vincular(perfilMacro, b);
            check(codigo[0] == (modo == ReleaseMode.Counted ? 0x71 : 0x70) && codigo[1] == 0 &&
                codigo[2] == (modo == ReleaseMode.Counted ? 255 : (int)modo), "modo gravável • " + modo);
        }
        var pedidoMacro = new Aplicacao(lido, perfilMacro, Parte.Botoes, pasta, 28, true);
        Recusa(() => HidLinux.AplicarPerfil(radio, origem, listar, default,
            pedidoMacro with { ConfirmarBanco = false }, m.Trocar), "exige aceite separado para substituir o banco");
        check(m.Escritas == 0, "sem confirmação não abre transação");
        var comMacro = HidLinux.AplicarPerfil(radio, origem, listar, default, pedidoMacro, m.Trocar);
        check(comMacro.Igual(plano.Depois) && m.Banco[..64].SequenceEqual(banco) &&
            m.Comandos.Count(i => i == 0x15) == 3 && m.Comandos.LastIndexOf(0x15) < m.Comandos.IndexOf(9),
            "envio de 24 + 24 + 16 bytes seguido da ativação dos botões e releitura");
        Recusa(() => comMacro.Planejar(perfilMacro, Parte.Botoes, 28), "protege macros já vinculadas no mouse");
        var removido = comMacro.Alterar(new Profile(), Parte.Botoes, 28);
        check(removido.Igual(lido), "restaura os três botões selecionados sem tocar no banco");
        m = new MouseTeste();
        Recusa(() => HidLinux.AplicarPerfil(radio, origem, listar, default, pedidoMacro, pacote =>
        {
            var resposta = m.Trocar(pacote);
            if (pacote[3] == 0x15 && pacote[5] == 24) resposta[7] = 1;
            return resposta;
        }), "uma falha no banco interrompe o envio");
        check(!m.Aberto && !m.Comandos.Contains(9) && m.Botoes.SequenceEqual(lido.Teclas.ToArray()),
            "nenhum vínculo ativo após erro no segundo bloco");
        m = new MouseTeste();
        int instancia = radio.Instancia;
        Recusa(() => HidLinux.AplicarPerfil(radio, origem, () => [radio with { Instancia = instancia }], default,
            new(lido, p, todos, pasta), pacote =>
            {
                if (pacote[3] == 6) instancia++;
                return m.Trocar(pacote);
            }), "troca de receptor durante a gravação interrompe o envio");
        check(m.Comandos.Count(n => n == 6) == 1 && !m.Comandos.Contains(2), "não encerra transação em outro dispositivo");
        foreach (var tipo in new[] { Mode.Mouse, Mode.Media, Mode.Dpi })
        {
            var nomes = tipo switch { Mode.Mouse => Profile.MouseKeys.Take(6), Mode.Dpi => Profile.DpiKeys, _ => Profile.Media };
            foreach (string nome in nomes)
            {
                var b = new Binding(tipo, nome);
                check(ComandosMouse.Decodificar(ComandosMouse.Codificar(b)) == b, "botão • " + nome);
            }
        }
        Recusa(() => MacroLinux.Preparar(new() { Steps = [new("LB", Stroke.Up, 0)] }), "macro com soltura sem clique é rejeitada");
        Recusa(() => MacroLinux.Preparar(new() { Steps = [new("RB", Stroke.Down, 0)] }), "macro com botão preso é rejeitada");
        Recusa(() => MacroLinux.Preparar(new() { Steps = [new("indefinido", Stroke.Click, 0)] }), "ação importada inválida é rejeitada");
        var acoes = MacroLinux.Preparar(new() { Steps = [
            new("LB", Stroke.Down, 0), new("10", Stroke.MoveUp, 0), new("LB", Stroke.Up, 0), new("RB", Stroke.Click, 0)] });
        check(acoes.Count == 5 && acoes[1] == new MacroLinux.Acao(0,2,1,-10) &&
            acoes[4] == new MacroLinux.Acao(15,1,273,0), "macro • direção do movimento e clique com soltura");
        List<MacroLinux.Acao> eventos = [];
        using var cancelar = new CancellationTokenSource();
        Recusa(() => MacroLinux.Reproduzir(acoes, cancelar.Token, _ => {}, a =>
        {
            eventos.Add(a);
            cancelar.Cancel();
        }).GetAwaiter().GetResult(), "macro testada em memória • cancelamento");
        check(eventos.Count == 2 && eventos[0].Valor == 1 && eventos[1].Valor == 0 &&
            eventos[0].Codigo == eventos[1].Codigo, "solta a tecla após interrupção, sem emitir eventos reais");
        if (OperatingSystem.IsLinux() && System.Runtime.InteropServices.NativeLibrary.TryLoad("libevdev.so.2", out var lib))
        {
            System.Runtime.InteropServices.NativeLibrary.Free(lib);
            var teclado = MacroLinux.Preparar(new() { Steps = [
                new("LeftCtrl", Stroke.Down, 0), new("C", Stroke.Down, 0), new("C", Stroke.Up, 0), new("LeftCtrl", Stroke.Up, 0)] });
            eventos.Clear();
            MacroLinux.Reproduzir(teclado, default, _ => {}, eventos.Add).GetAwaiter().GetResult();
            check(eventos.Select(a => a.Codigo).SequenceEqual([29,46,46,29]), "libevdev • ordem de teclas sem emitir eventos reais");
        }
    }
}

using System.Buffers.Binary;
using M999;

// Protocolo em memória. Nunca abre /dev nem usa arquivos pessoais.
internal sealed class MouseTeste
{
    internal byte[] Base = new byte[24], Botoes = new byte[126], Dados = new byte[87];
    internal List<int> Comandos = [];
    internal bool Online = true, IgnorarEscrita, Aberto;
    internal int Escritas => Comandos.Count(n => n is 1 or 2 or 6 or 9);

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
        if (n > 24 || pacote.Skip(id is 6 or 9 ? 8 + n : 8).Any(b => b != 0))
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
            Recusa(() => lido.Alterar(local, Parte.Botoes), "impede gravação de " + b.Value);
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
        Recusa(() => lido.Alterar(alto, Parte.Dpi), "45000 DPI ficam locais sem ampliar o limite de gravação");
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

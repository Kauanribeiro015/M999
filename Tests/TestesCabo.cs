using M999;

// Relatórios sintéticos, sem abrir hidraw. O rádio do simulador fica desligado.
static class TestesCabo
{
    internal static void Executar(string temp, Action<bool, string> check)
    {
        var radio = TestesBateria.Receptor();
        var cabo = TestesBateria.Cabo(radio);
        var mouse = new MouseTeste { Online = false };
        var confirmado = Vinculo.PeloUsuario;
        var outro = cabo with { Instancia = cabo.Instancia + 1 };
        var canal = cabo.Interfaces[1];
        DispositivoUsb ComCanal(InterfaceHid i) => cabo with { Interfaces = [cabo.Interfaces[0], i, cabo.Interfaces[2]] };
        List<DispositivoUsb> Listar() => [cabo];
        void Recusa(Action acao, string nome)
        {
            try { acao(); }
            catch (Exception e) when (e is InvalidOperationException or InvalidDataException or OperationCanceledException or IOException)
            { check(true, "cabo • " + nome); return; }
            check(false, nome);
        }

        check(HidLinux.CaboApto(cabo) && !HidLinux.ReceptorApto(cabo) && !HidLinux.CaboApto(radio),
            "cabo e receptor são transportes diferentes");
        foreach (var d in new[] { outro, cabo with { RevisaoUsb = "0105" }, cabo with { Produto = "Outro" },
            cabo with { Fabricante = "Telink" }, cabo with { Porta = "3-5" }, cabo with { Interfaces = [..cabo.Interfaces.Take(2)] },
            ComCanal(canal with { Hidraw = ["/dev/hidraw65"] }), ComCanal(canal with { Completo = false }),
            ComCanal(canal with { Relatorios = [new(4, "Input", 64), new(4, "Output", 63)] }), ComCanal(radio.Interfaces[1]) })
            check(!HidLinux.MesmoMouse(cabo, [d]), "cabo • identidade ou descritor divergente");

        Recusa(() => HidLinux.LerPerfil(cabo, Vinculo.Candidato, Listar, default, mouse.Trocar), "exige confirmação");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, () => [cabo, radio], default, mouse.Trocar), "receptor presente");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, () => [cabo, outro], default, mouse.Trocar), "dois cabos");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, Listar, new(true), mouse.Trocar), "cancelado antes de abrir");
        var original = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var destino = original.Carregar(new Profile());
        destino.Rate = 125;
        var pasta = Path.Combine(temp, "backup-cabo");
        var pedido = new Aplicacao(original, destino, Parte.Taxa, pasta);
        Recusa(() => HidLinux.AplicarPerfil(cabo, Vinculo.Candidato, Listar, default,
            pedido, mouse.Trocar), "não grava sem confirmação");
        Recusa(() => HidLinux.AplicarPerfil(cabo, confirmado, () => [radio, cabo], default,
            pedido, mouse.Trocar), "não grava com dois modos USB presentes");
        var carga = HidLinux.ConsultarBateria(cabo, confirmado, Listar, default, (_, _) => throw new Exception());
        check(carga.Carga == null && mouse.Comandos.Count == 0, "cabo • sem bateria via receptor ou pacotes sem autorização");

        var lido = HidLinux.LerPerfil(cabo, confirmado, Listar, default, mouse.Trocar);
        int[] leitura = [3,5,7,5,5,5,5,8,8,8,8,8,8];
        check(lido.Igual(original) && mouse.Comandos.SequenceEqual(leitura.Concat(leitura)),
            "cabo • duas leituras completas, só comandos 03, 05, 07 e 08");
        mouse.Comandos.Clear();
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, () => mouse.Comandos.Count == 0 ? [cabo] : [outro],
            default, mouse.Trocar), "troca de conexão entre blocos");
        check(mouse.Comandos.Count == 1, "cabo • para antes do próximo bloco");
        mouse.Comandos.Clear();
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, Listar, default, pacote =>
        {
            if (mouse.Comandos.Count == leitura.Length) mouse.Botoes[^1]++;
            return mouse.Trocar(pacote);
        }), "mudança no último byte entre leituras");
        mouse.Base[9]++;
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, Listar, default, mouse.Trocar), "outro sensor");
        check(mouse.Escritas == 0, "cabo • nenhuma gravação mesmo em falhas");

        mouse = new MouseTeste { Online = false };
        PerfilMouse Gravar(Aplicacao a) => HidLinux.AplicarPerfil(cabo, confirmado, Listar, default, a, mouse.Trocar);
        var mudado = Gravar(pedido);
        int[] dupla = [.. leitura, .. leitura];
        check(mouse.Comandos.SequenceEqual([.. dupla, 1,6,6,6,6,2, .. dupla]) &&
            mudado.Igual(original.Alterar(destino, Parte.Taxa)) &&
            Directory.GetFiles(Path.Combine(pasta, "antes-de-aplicar", "bytes")).Length == 1,
            "cabo • valida duas vezes, copia, grava o perfil e confirma duas vezes sem consultar o rádio");
        int escritas = mouse.Escritas;
        Recusa(() => Gravar(pedido), "edição concorrente interrompe o envio");
        check(mouse.Escritas == escritas, "cabo • leitura antiga não abre outra gravação");
        var voltar = mudado.Carregar(new Profile());
        voltar.Rate = 1000;
        check(Gravar(new(mudado, voltar, Parte.Taxa, pasta)).Igual(original), "cabo • restaura os 213 bytes");
        var lateral = original.Carregar(new Profile());
        lateral.Keys[4] = new Binding(Mode.Mouse, "Forward");
        var botao = Gravar(new(original, lateral, Parte.Botoes, pasta, 16));
        check(botao.Igual(original.Alterar(lateral, Parte.Botoes, 16)) &&
            !mouse.Comandos.Contains(0x15), "cabo • alteração de um botão preserva a memória de macros");
        var perfilMacro = botao.Carregar(new Profile());
        perfilMacro.Macros.Add(new Sequence { Name = "Teste", Steps = [new("10", Stroke.MoveRight, 40)] });
        perfilMacro.Keys[4] = new Binding(Mode.Macro, "Teste") { Count = 1, Release = ReleaseMode.Counted };
        var macro = new Aplicacao(botao, perfilMacro, Parte.Botoes, pasta, 16);
        Recusa(() => Gravar(macro), "exige permissão separada para o banco de macros");
        check(!mouse.Comandos.Contains(0x15) && Gravar(macro with { ConfirmarBanco = true }).VinculoMacro(4) &&
            mouse.Comandos.Contains(0x15) && !mouse.Comandos.Contains(0xaa), "cabo • macro autorizada apenas no simulador");
        mouse = new MouseTeste { IgnorarEscrita = true, Online = false };
        Recusa(() => Gravar(pedido), "confirmação de pacote com dados antigos não vale como gravação");
        check(mouse.Escritas == 6 && !mouse.Aberto, "cabo • sem nova tentativa automática de gravação");
        mouse = new MouseTeste { Online = false };
        Recusa(() => HidLinux.AplicarPerfil(cabo, confirmado, () => mouse.Aberto ? [outro] : [cabo],
            default, pedido, mouse.Trocar), "interrompe se o cabo mudar depois de abrir a transação");
        check(mouse.Escritas == 1 && mouse.Comandos[^1] == 1, "cabo • nenhum bloco nem encerramento para o novo aparelho");

        if (Environment.GetEnvironmentVariable("M999_TESTE_PADRAO_WINDOWS") is not string caminho) return;
        using var arquivo = File.OpenRead(caminho);
        var padrao = Store.ImportarArquivo<Profile>(arquivo, Path.GetFileName(caminho));
        check(lido.Diferencas(padrao) == Parte.Nenhuma, "Redragon • perfil padrão do Windows compatível com os ajustes simulados");
        var volta = lido.Alterar(padrao, Parte.Dpi | Parte.Taxa | Parte.Botoes | Parte.Desempenho, PerfilMouse.TodosBotoes);
        check(volta.Igual(lido), "Redragon • conversão do padrão preserva os 213 bytes do exemplo");
    }
}

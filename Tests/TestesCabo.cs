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
            check(!HidLinux.MesmoAlvoDeLeitura(cabo, [d]), "cabo • identidade ou descritor divergente");

        Recusa(() => HidLinux.LerPerfil(cabo, Vinculo.Candidato, Listar, default, mouse.Trocar), "exige confirmação");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, () => [cabo, radio], default, mouse.Trocar), "receptor presente");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, () => [cabo, outro], default, mouse.Trocar), "dois cabos");
        Recusa(() => HidLinux.LerPerfil(cabo, confirmado, Listar, new(true), mouse.Trocar), "cancelado antes de abrir");
        var original = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var destino = original.Carregar(new Profile());
        destino.Rate = 125;
        Recusa(() => HidLinux.AplicarPerfil(cabo, confirmado, Listar, default,
            new(original, destino, Parte.Taxa, temp), mouse.Trocar), "não admite gravação");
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

        if (Environment.GetEnvironmentVariable("M999_TESTE_PADRAO_WINDOWS") is not string caminho) return;
        using var arquivo = File.OpenRead(caminho);
        var padrao = Store.ImportarArquivo<Profile>(arquivo, Path.GetFileName(caminho));
        check(lido.Diferencas(padrao) == Parte.Nenhuma, "Redragon • perfil padrão do Windows compatível com os ajustes simulados");
        var volta = lido.Alterar(padrao, Parte.Dpi | Parte.Taxa | Parte.Botoes | Parte.Desempenho, PerfilMouse.TodosBotoes);
        check(volta.Igual(lido), "Redragon • conversão do padrão preserva os 213 bytes do exemplo");
    }
}

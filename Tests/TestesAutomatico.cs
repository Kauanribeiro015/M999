using M999;

static class TestesAutomatico
{
    internal static void Executar(string temp, Action<bool, string> check)
    {
        var pasta = Path.Combine(temp, "auto-perfil");
        var m = new MouseTeste();
        var protocolo = new ProtocoloPerfil(m.Trocar);
        var antes = protocolo.Ler();
        var p = antes.Carregar(new Profile());
        var fila = new EdicoesMouse(p, antes, true, null);
        void Aplicar()
        {
            var pedido = fila.Preparar(pasta) ?? throw new Exception("Envio esperado");
            fila.Concluir(pedido, protocolo.Aplicar(pedido));
        }
        void Recusar(Action acao, string nome)
        {
            try { acao(); }
            catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException)
            {
                check(true, nome);
                return;
            }
            check(false, nome);
        }

        check(!fila.Pendente && fila.Preparar(pasta) == null && m.Escritas == 0, "auto • iniciar com leitura não grava");
        p.Dpi[1] = 850;
        fila.Editar(Parte.Dpi, ajuste: mouse => mouse.Dpi[1] = 850);
        p.Dpi[1] = 900;
        fila.Editar(Parte.Dpi, ajuste: mouse => mouse.Dpi[1] = 900);
        p.Rate = 500; // Uma alteração não confirmada não entra no grupo DPI.
        Aplicar();
        check(m.Escritas == 6 && fila.Leitura.Carregar(p).Dpi[1] == 900 && m.Dados[11] == 3,
            "auto • edições rápidas viram uma gravação da última versão confirmada");
        fila.Editar(Parte.Taxa);
        p.Debounce = 12;
        fila.Editar(Parte.Desempenho, ajuste: mouse => mouse.Debounce = 12);
        Aplicar();
        check(m.Escritas == 12 && m.Dados[11] == 2 && fila.Leitura.Carregar(p).Debounce == 12,
            "auto • uma gravação combina taxa e desempenho");
        p.Keys[3] = new Binding(Mode.Disabled, "-");
        p.Keys[4] = new Binding(Mode.Office, "Control + OemMinus");
        fila.Editar(Parte.Botoes, 24);
        Aplicar();
        check(fila.Locais == 8 && m.Botoes[9..12].SequenceEqual(Convert.FromHexString("20102D")) &&
            antes.Teclas[12..].SequenceEqual(m.Botoes.AsSpan(12)), "auto • botão local não bloqueia o atalho do outro");
        p.Keys[3] = new Binding(Mode.Mouse, "Forward");
        p.Keys[4] = new Binding(Mode.Mouse, "Backward");
        fila.Editar(Parte.Botoes, 24);
        Aplicar();

        var antesAtalhos = fila.Leitura;
        p.Keys[4] = new Binding(Mode.Keyboard, "F8");
        p.Keys[3] = new Binding(Mode.Keyboard, "Shift + F9");
        fila.Editar(Parte.Botoes, 24);
        Aplicar();
        var laterais = antesAtalhos.Teclas.ToArray();
        Convert.FromHexString("200041200242").CopyTo(laterais, 9);
        check(fila.Leitura.Teclas.SequenceEqual(laterais) && fila.Leitura.Dados.SequenceEqual(antesAtalhos.Dados),
            "2,4 GHz • os atalhos F8 e Shift + F9 usam apenas os seis bytes laterais");
        p.Keys[4] = antesAtalhos.Botao(4);
        p.Keys[3] = antesAtalhos.Botao(3);
        fila.Editar(Parte.Botoes, 24);
        Aplicar();
        check(antesAtalhos.Igual(fila.Leitura), "2,4 GHz • restaurar Avançar e Voltar recompõe os 213 bytes");

        // A volta deve acontecer 480 ms após a ida. A repetição começa 100 ms depois.
        var seq = new Sequence { Name = "Movimento", Steps =
            [new("80", Stroke.MoveRight, 100), new("80", Stroke.MoveLeft, 480)] };
        p.Macros.Add(seq);
        p.Keys[4] = new Binding(Mode.Macro, seq.Name) { Release = ReleaseMode.Counted, Count = 1 };
        using (var mac = new MemoryStream(ArquivosWindows.ExportarMacro(seq)))
        {
            var lida = Store.ImportarArquivo<Sequence>(mac, "movimento.mac");
            check(lida.Name == seq.Name && lida.Steps.SequenceEqual(seq.Steps),
                "Windows • importar e exportar movimentos em Events preserva sentidos e esperas");
        }
        using (var normal = new MemoryStream(Store.Export(seq)))
            check(Store.ImportarArquivo<Sequence>(normal, "movimento.json").Steps.SequenceEqual(seq.Steps),
                "Windows • o importador continua aceitando o JSON original do projeto");
        var atalhos = new Sequence { Steps = [new("LeftCtrl", Stroke.Down, 5), new("NumPad5", Stroke.Click, 10),
            new("LeftCtrl", Stroke.Up, 5), new("MB", Stroke.Click, 20), new("7", Stroke.MoveUp, 60)] };
        using (var mac = new MemoryStream(ArquivosWindows.ExportarMacro(atalhos)))
            check(MacrosMouse.CodificarEventos(Store.ImportarArquivo<Sequence>(mac, "atalhos.mac"))
                .SequenceEqual(MacrosMouse.CodificarEventos(atalhos)), "Windows • equivalência de modificador, teclado e clique");
        var externo = new
        {
            profilename = "Perfil local",
            Device = new[] { new
            {
                DeviceBasicInfo = new { DeviceType = "mouse", DevciesChipmodel = "VS11M17A" },
                DPIStages = new { StageActive = 2,
                    StageDPIs = new[] { 390,790,1590,2390,3190,519 }.Select(n => new { StageDPIX = n, StageXY = 0, StageActive = 1 }) },
                KeyList = new[] { 0x100100, 0x100200, 0x100400, 0x101000, 0x100800 }.Select(n =>
                    new { DefaultAssignment = n, Assignment = n == 0x100800 ? 0x710001 : n }),
                ReportStages = new { StageActive = 2, key_debounce_time = 1, ble_sleep1 = 3,
                    ble_sleep2 = 10, device_sleep1 = 3, device_sleep2 = 10 },
                SystemStages = new { Logoledmode = 1 }
            } }
        };
        var json = System.Text.Json.JsonSerializer.Serialize(externo);
        MemoryStream Texto(string s) => new(System.Text.Encoding.UTF8.GetBytes(s));
        var convertido = Store.ImportarArquivo<Profile>(Texto(json), "perfil.Json");
        check(convertido.Active == 2 && convertido.Dpi[2] == 1600 && convertido.Rate == 500 &&
            convertido.Keys[4] == new Binding(Mode.Preserved, "710001") && !ComandosMouse.Suporta(convertido.Keys[4]),
            "Windows • perfil em JSON sem converter um índice de macro em comando");
        Recusar(() => Store.ImportarArquivo<Profile>(Texto(json.Replace("VS11M17A", "Outro")), "perfil.Json"),
            "Windows • rejeita outro formato de mouse");
        Recusar(() => Store.ImportarArquivo<Profile>(Texto(json.Replace("StageDPIX", "Invalido")), "perfil.Json"),
            "Windows • rejeita tabela de DPI incompleta");
        Recusar(() => Store.ImportarArquivo<Sequence>(Texto("""{"Events":[{"Type":44,"Button":1,"Action":"down","Delay":"5"}]}"""), "a.mac"),
            "Windows • evento desconhecido não é convertido");
        var manual = new EdicoesMouse(p, fila.Leitura, false, null);
        manual.Editar(Parte.Botoes, 16);
        check(!manual.AutorizarPrimeiraMacro() && !manual.Macros,
            "disquete • a autorização não libera uma edição que já estava na fila");
        check(manual.Preparar(pasta) == null && manual.Locais == 16, "auto • banco não autorizado permanece local");
        check(manual.AutorizarPrimeiraMacro() && manual.Macros && manual.Preparar(pasta) == null,
            "disquete • a autorização sozinha não reenvia o vínculo local");
        m.Comandos.Clear();
        fila.Editar(Parte.Botoes, 16);
        Aplicar();
        var esperado = Convert.FromHexString("AA551E00010000000000000000000000120002000000E001045064008450");
        check(m.Banco[..30].SequenceEqual(esperado) && m.Botoes[9..12].SequenceEqual(Convert.FromHexString("710001")) &&
            m.Comandos.Count(n => n == 0x15) == 2 && m.Comandos.LastIndexOf(0x15) < m.Comandos.IndexOf(9),
            "auto • Voltar aguarda 480 ms entre movimentos e 100 ms entre ciclos");
        m.Comandos.Clear();
        fila.Editar(Parte.Botoes, 16);
        check(fila.Preparar(pasta) == null && m.Escritas == 0, "auto • a mesma macro não é reenviada");
        var umaVez = p.Keys[4];
        foreach (var modo in Enum.GetValues<ReleaseMode>())
        {
            p.Keys[4] = modo == ReleaseMode.Counted ? umaVez : umaVez with { Release = modo, Count = 0 };
            fila.Editar(Parte.Botoes, 16);
            Aplicar();
            byte[] vinculo = modo == ReleaseMode.Counted ? [0x71, 0, 1] : [0x70, 0, (byte)modo];
            check(fila.Leitura.Teclas.Slice(9, 3).SequenceEqual(vinculo) && !m.Comandos.Contains(0x15)
                && m.Banco[..30].SequenceEqual(esperado) && BancoEnviado.Buscar(pasta, fila.Leitura) != null,
                "2,4 GHz • mantém o banco ao mudar o modo de Voltar para " + modo);
        }
        var leitura = protocolo.Ler();
        var copia = BancoEnviado.Buscar(pasta, leitura);
        check(copia != null && copia.MesmosVinculos(leitura) && copia.MesmoConteudo(esperado),
            "auto • a cópia atual reencontra os vínculos e não reenvia as pausas corrigidas");
        var corrompida = Directory.CreateDirectory(Path.Combine(temp, "banco-invalido")).FullName;
        string arquivoInvalido = Path.Combine(corrompida, "macros-enviadas.json");
        var invalido = Store.Copy(p);
        invalido.Macros[0] = null!;
        var bytesInvalidos = Store.ExportarBanco(invalido);
        File.WriteAllBytes(arquivoInvalido, bytesInvalidos);
        check(leitura.TemMacros && BancoEnviado.Buscar(corrompida, leitura) == null &&
            !copia!.ContinuaSalvo(corrompida) && File.ReadAllBytes(arquivoInvalido).SequenceEqual(bytesInvalidos),
            "auto • macro nula invalida a cópia local sem apagá-la nem autorizar seu reenvio");
        var semCopia = new EdicoesMouse(p, leitura, false, null);
        check(!semCopia.AutorizarPrimeiraMacro() && !semCopia.Macros,
            "disquete • um vínculo já ativo exige o reconhecimento da cópia");
        semCopia.Editar(Parte.Botoes, 16);
        check(semCopia.Preparar(corrompida) == null && semCopia.Locais == 16,
            "auto • preserva o botão do mouse com cópia inválida");
        Recusar(() => semCopia.RevisarMacros(corrompida), "auto • revisão protege os vínculos de uma cópia corrompida");
        using (var arquivo = File.OpenRead(Path.Combine(pasta, "macros-enviadas.json")))
            check(Store.Import<Profile>(arquivo).Macros.Single().Steps.SequenceEqual(seq.Steps),
                "auto • a cópia do banco continua importável com os tempos do editor");
        var pastaAntiga = Directory.CreateDirectory(Path.Combine(temp, "banco-antigo")).FullName;
        File.WriteAllBytes(Path.Combine(pastaAntiga, "macros-enviadas.json"), Store.Export(p));
        var antiga = BancoEnviado.Buscar(pastaAntiga, leitura);
        check(antiga != null && antiga.MesmosVinculos(leitura) && !antiga.MesmoConteudo(esperado),
            "auto • o vínculo antigo não comprova que os intervalos já foram corrigidos");
        var migracao = new EdicoesMouse(antiga!.Associar(new Profile()), leitura, true, antiga);
        check(migracao.Preparar(pastaAntiga) == null, "auto • abrir uma cópia antiga não grava");
        migracao.Editar(Parte.Botoes, 16);
        var reenvio = migracao.Preparar(pastaAntiga);
        check(reenvio is { ConfirmarBanco: true } &&
            leitura.Planejar(reenvio.Destino, reenvio.Partes, reenvio.Botoes, reenvio.BancoAnterior)
                .Banco!.SequenceEqual(esperado), "auto • salvar o vínculo antigo autoriza a correção dos intervalos");
        var protegido = new EdicoesMouse(p, leitura, true, null);
        protegido.Editar(Parte.Botoes, 16);
        check(protegido.Preparar(pasta) == null && protegido.Locais == 16,
            "auto • não substitui um banco ativo sem reconhecer a cópia");
        var outro = new Profile { Macros = [new Sequence { Name = "Movimento", Steps = [new("5", Stroke.MoveUp, 50)] }] };
        p = copia!.Associar(outro);
        check(p.Macros.Count == 2 && p.Keys[4].Value == "Movimento (2)" && p.Macros[1].Steps.SequenceEqual(seq.Steps),
            "auto • conserva uma macro local de mesmo nome");
        fila = new EdicoesMouse(p, leitura, true, copia);
        var historico = Path.Combine(pasta, "antes-de-aplicar", "macros");
        var anteriores = Directory.GetFiles(historico);
        p.Macros[1].Steps[1] = new("80", Stroke.MoveLeft, 510);
        fila.Editar(Parte.Botoes, 16);
        Aplicar();
        check(m.Banco[22..30].SequenceEqual(Convert.FromHexString("FE01045064008450")) &&
            m.Botoes[9..12].SequenceEqual(Convert.FromHexString("710001"))
            && m.Comandos.IndexOf(9) < m.Comandos.IndexOf(0x15) && m.Comandos.LastIndexOf(9) > m.Comandos.LastIndexOf(0x15),
            "auto • atualiza só os eventos mesmo quando o vínculo não muda");
        using (var arquivo = File.OpenRead(Directory.GetFiles(historico).Except(anteriores).Single()))
            check(Store.Import<Profile>(arquivo).Macros.Single().Steps[1].Delay == 480,
                "auto • cópia anterior dos eventos antes de atualizar o banco");

        m.Comandos.Clear();
        p.Keys[4] = p.Keys[4] with { Count = 2 };
        fila.Editar(Parte.Botoes, 16);
        Aplicar();
        check(!m.Comandos.Contains(0x15) && m.Botoes[11] == 2, "auto • mudar a contagem preserva o banco");
        p.Keys[3] = p.Keys[4] with { Count = 3 };
        fila.Editar(Parte.Botoes, 8);
        Aplicar();
        check(m.Botoes[9..15].SequenceEqual(Convert.FromHexString("710002710003")) && !m.Comandos.Contains(0x15),
            "auto • dois vínculos podem compartilhar a macro sem regravar eventos");
        var divergente = m.Botoes.ToArray();
        divergente[11] = 4;
        var desconhecido = new PerfilMouse(m.Dados, divergente);
        check(BancoEnviado.Buscar(pasta, desconhecido) == null, "auto • rejeita cópia com contagem diferente");
        Recusar(() => desconhecido.Planejar(p, Parte.Botoes, 24, fila.Banco), "auto • vínculo externo protege o banco");
        Recusar(() => fila.Leitura.Planejar(p, Parte.Botoes, 16, fila.Banco), "auto • todos os vínculos ativos são obrigatórios");
        m.Comandos.Clear();
        p.Macros[1].Steps.Add(new("A", Stroke.Down, 20));
        fila.Editar(Parte.Botoes, 24);
        Recusar(() => fila.Preparar(pasta), "auto • edição incompleta permanece no computador");
        p.Macros[1].Steps.RemoveAt(2);
        p.Dpi[1] = 950;
        fila.Editar(Parte.Dpi, ajuste: mouse => mouse.Dpi[1] = 950);
        m.Dados[12] = 2;
        Recusar(Aplicar, "auto • mudança externa cancela o envio");
        check(m.Escritas == 0, "auto • conflito nunca substitui o estado externo");
        m.Dados[12] = 1;
        p.Macros[1].Steps[1] = new("80", Stroke.MoveLeft, 515);
        fila.Editar(Parte.Botoes, 24);
        var interrompido = fila.Preparar(pasta)!;
        var falha = new ProtocoloPerfil(pacote =>
        {
            var r = m.Trocar(pacote);
            if (pacote[3] == 0x15) r[7] = 1;
            return r;
        });
        Recusar(() => falha.Aplicar(interrompido), "auto • um bloco recusado interrompe a troca do banco");
        check(!protocolo.Ler().TemMacros && !m.Aberto && antes.Teclas.SequenceEqual(m.Botoes),
            "auto • sem vínculo para um banco parcialmente enviado");

        var dispositivo = new MouseTeste();
        var canal = new ProtocoloPerfil(dispositivo.Trocar);
        var inicial = canal.Ler();
        var escolhido = inicial.Carregar(new Profile());
        escolhido.Active = 2;
        escolhido.Rate = 500;
        escolhido.Enabled[4] = false;
        escolhido.Debounce = 6;
        escolhido.Led = "Steady";
        escolhido.Keys[3] = new Binding(Mode.Keyboard, "F8");
        escolhido.Macros.Add(seq);
        escolhido.Keys[4] = new Binding(Mode.Macro, seq.Name) { Release = ReleaseMode.Counted, Count = 1 };
        var troca = new EdicoesMouse(escolhido, inicial, false, null);
        troca.SelecionarPerfil();
        var enviar = troca.Preparar(pasta)!;
        check(enviar.Partes == (Parte.Dpi | Parte.Taxa | Parte.Desempenho | Parte.Botoes) &&
            enviar.Botoes == 8 && !enviar.ConfirmarBanco && troca.Locais == 16,
            "perfil • seleciona os ajustes e o botão compatível sem autorizar a macro");
        troca.Concluir(enviar, canal.Aplicar(enviar));
        check(troca.Leitura.Igual(inicial.Alterar(escolhido, enviar.Partes, 8)) &&
            !dispositivo.Comandos.Contains(0x15) && troca.Leitura.Botao(4) == inicial.Botao(4),
            "perfil • releitura confirma os grupos e preserva o botão protegido");
        troca.SelecionarPerfil();
        check(troca.Preparar(pasta) == null, "perfil • selecionar os mesmos valores evita outra escrita");
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    internal static void TestarTrocaMacros(string temp, string fotos, Action<bool, string> check)
    {
        TestarVinculosCompartilhados(Path.Combine(temp, "vinculos"), check);
        TestarAutorizacoes(Path.Combine(temp, "autorizadas"), check);
        foreach (bool cabo in new[] { false, true })
            TrocarMacros(temp, fotos, (ok, nome) => check(ok, (cabo ? "USB" : "2,4 GHz") + " • " + nome), cabo);
    }

    static void TestarAutorizacoes(string pasta, Action<bool, string> check)
    {
        var mouse = new MouseTeste();
        var protocolo = new ProtocoloPerfil(mouse.Trocar);
        var original = protocolo.Ler();
        var perfil = original.Carregar(new Profile());
        perfil.Macros.Add(new Sequence { Name = "Mover", Steps = [new("10", Stroke.MoveUp, 230)] });
        var acao = new Binding(Mode.Macro, "Mover") { Release = ReleaseMode.Counted, Count = 1 };
        perfil.Keys[4] = acao;
        var fila = new EdicoesMouse(perfil, original, false, null);
        check(fila.AutorizarPrimeiraMacro(), "autorização • disquete permite o primeiro envio");
        fila.Editar(Parte.Botoes, 16);
        var pedido = fila.Preparar(pasta)!;
        fila.Concluir(pedido, protocolo.Aplicar(pedido));
        var outro = Store.Copy(perfil);
        outro.Name = "Dois";
        outro.Keys[3] = acao;
        outro.Macros[0].Steps[0] = new("25", Stroke.MoveDown, 480);
        EdicoesMouse Selecionar(EdicoesMouse anterior, Profile alvo)
        {
            var atual = anterior.TrocarPerfil(alvo);
            atual.SelecionarPerfil();
            if (atual.Preparar(pasta) != null) throw new Exception("Alteração sem autorização");
            return atual;
        }
        fila = Selecionar(fila, outro);
        check(fila.RetomarMacros(pasta) == null, "autorização • mesmo índice e nome não autorizam outro perfil");
        pedido = fila.RevisarMacros(pasta)!.Pedido with { ConfirmarBanco = true };
        fila.Concluir(pedido, protocolo.Aplicar(pedido));
        mouse.Comandos.Clear();

        bool Protegido(Profile p) => Selecionar(fila, p).RetomarMacros(pasta) == null;
        check(Protegido(Store.Copy(perfil)), "autorização • uma cópia idêntica não recebe permissão");
        perfil.Macros[0].Steps[0] = new("10", Stroke.MoveUp, 240);
        check(Protegido(perfil), "autorização • nova pausa não aprovada");
        perfil.Macros[0].Steps[0] = new("10", Stroke.MoveDown, 230);
        check(Protegido(perfil), "autorização • mudança de direção invalida a aprovação");
        perfil.Macros[0].Steps[0] = new("10", Stroke.MoveUp, 230);
        perfil.Keys[4] = acao with { Count = 2 };
        check(Protegido(perfil), "autorização • mudança de contagem exige revisão");
        perfil.Keys[4] = acao with { Release = ReleaseMode.ReleaseStop, Count = 0 };
        check(Protegido(perfil), "autorização • mudança do modo de repetição exige revisão");
        perfil.Keys[4] = acao;
        perfil.Keys[3] = acao;
        check(Protegido(perfil), "autorização • não adiciona um segundo vínculo");
        perfil.Keys[3] = new(Mode.Mouse, "MB");
        check(Protegido(perfil), "autorização • não substitui o vínculo compartilhado por uma ação nova");
        perfil.Keys[3] = original.Botao(3);
        var reinicio = new EdicoesMouse(outro, fila.Leitura, false, null);
        check(Selecionar(reinicio, perfil).RetomarMacros(pasta) == null,
            "autorização • nova sessão com a mesma cópia volta a exigir aprovação");
        var reconhecido = new EdicoesMouse(outro, fila.Leitura, true, BancoEnviado.Buscar(pasta, fila.Leitura));
        var semEnvio = Selecionar(reconhecido, perfil);
        check(semEnvio.RetomarMacros(pasta) == null && Selecionar(semEnvio, outro).RetomarMacros(pasta) is { Gravar: false },
            "autorização • cópia aceita na sessão vale só para o perfil reconhecido");
        var arquivo = Path.Combine(pasta, "macros-enviadas.json");
        var salvo = File.ReadAllBytes(arquivo);
        File.Delete(arquivo);
        check(Protegido(perfil), "autorização • cópia ausente mantém os vínculos");
        var adulterado = Store.Copy(outro);
        adulterado.Macros[0].Steps[0] = new("25", Stroke.MoveDown, 999);
        File.WriteAllBytes(arquivo, Store.ExportarBanco(adulterado));
        check(Protegido(perfil) && mouse.Escritas == 0, "autorização • cópia divergente não libera o banco");
        File.WriteAllBytes(arquivo, salvo);
        var retorno = Selecionar(fila, perfil);
        var aprovado = retorno.RetomarMacros(pasta)!;
        check(aprovado is { Gravar: true, ComMacros: true, Pedido.Botoes: 24 },
            "autorização • retorno ao perfil do disquete inclui todos os vínculos compartilhados");
        pedido = aprovado.Pedido with { ConfirmarBanco = true };
        File.Delete(arquivo);
        bool bloqueou = false;
        try { protocolo.Aplicar(pedido); } catch (IOException) { bloqueou = true; }
        check(bloqueou && mouse.Escritas == 0, "autorização • revalida a cópia antes da primeira escrita");
        File.WriteAllBytes(arquivo, salvo);
        retorno.Concluir(pedido, protocolo.Aplicar(pedido));
        check(retorno.Leitura.BotoesComMacro == 16 && retorno.Leitura.Botao(3) == original.Botao(3),
            "autorização • restaura Avançar e reativa a macro só em Voltar");
    }

    static void TestarVinculosCompartilhados(string pasta, Action<bool, string> check)
    {
        var mouse = new MouseTeste();
        var protocolo = new ProtocoloPerfil(mouse.Trocar);
        var leitura = protocolo.Ler();
        var p = leitura.Carregar(new Profile());
        p.Macros.Add(new Sequence { Name = "Movimento", Steps = [new("20", Stroke.MoveLeft, 100)] });
        p.Keys[3] = p.Keys[4] = new Binding(Mode.Macro, "Movimento") { Release = ReleaseMode.Counted, Count = 1 };
        p.Keys[2] = new Binding(Mode.Disabled, "-");
        var fila = new EdicoesMouse(p, leitura, false, null);
        fila.SelecionarPerfil();
        check(fila.RevisarMacros(pasta) == null && fila.Preparar(pasta) == null && fila.Locais == 28,
            "revisão • aguarda o fim da seleção e preserva os três botões");
        var revisao = fila.RevisarMacros(pasta)!;
        var pedido = revisao.Pedido;
        check(pedido.Botoes == 24 && !pedido.ConfirmarBanco && revisao.SubstituirBanco && !fila.Macros,
            "revisão • só propõe os dois laterais, sem liberar a gravação");
        p.Macros[0].Steps[0] = p.Macros[0].Steps[0] with { Delay = 300 };
        check(!fila.RevisaoAtual(pedido) && mouse.Escritas == 0, "revisão • mudar o intervalo invalida a proposta");
        pedido = fila.RevisarMacros(pasta)!.Pedido with { ConfirmarBanco = true };
        fila.Concluir(pedido, protocolo.Aplicar(pedido));
        check(fila.Locais == 4 && fila.RevisarMacros(pasta) == null && fila.Leitura.Botao(2) == leitura.Botao(2) &&
            fila.Leitura.BotoesComMacro == 24, "revisão • o botão sem suporte continua apenas local");

        void Protegido(PerfilMouse atual, Profile perfil, string motivo)
        {
            var teste = new EdicoesMouse(perfil, atual, false, null);
            teste.SelecionarPerfil();
            teste.Preparar(pasta);
            try { teste.RevisarMacros(pasta); }
            catch (InvalidDataException) { check(!teste.Macros, motivo); return; }
            check(false, motivo);
        }
        var parcial = Store.Copy(p);
        parcial.Keys[3] = fila.Leitura.Botao(3);
        Protegido(fila.Leitura, parcial, "revisão • vínculo compartilhado fora da seleção impede substituir o banco");
        var tabela = fila.Leitura.Teclas.ToArray();
        tabela[9..12].CopyTo(tabela, 30);
        Protegido(new PerfilMouse(mouse.Dados, tabela), p, "revisão • vínculo oculto protege o banco de macros");
    }

    static void TrocarMacros(string temp, string fotos, Action<bool, string> check, bool cabo)
    {
        var radio = TestesBateria.Receptor();
        var alvo = cabo ? TestesBateria.Cabo(radio) : radio;
        var mouse = new MouseTeste { Online = !cabo };
        var sessao = new SessaoUsb(() => [alvo])
        {
            // O teste controla a reconexão. Uma consulta periódica de bateria
            // entre Pausar e reabrir o diálogo pode impedir o segundo clique.
            VarreduraPeriodica = false,
            PortaVinculada = _ => true,
            TesteDePerfil = mouse.Trocar,
            TransporteDeTeste = (_, _) => new CargaUsb(83, false, DateTimeOffset.Now)
        };
        var loja = new Store(Path.Combine(temp, cabo ? "troca-macros-usb" : "troca-macros-radio"));
        loja.Data.Portuguese = loja.Data.AutoConnect = true;
        var original = new PerfilMouse(mouse.Dados, mouse.Botoes);
        var a = original.Carregar(new Profile { Name = "Trabalho" });
        a.Macros.Add(new Sequence { Name = "Movimento", Steps =
            [new("80", Stroke.MoveRight, 100), new("80", Stroke.MoveLeft, 480)] });
        a.Keys[4] = new Binding(Mode.Macro, "Movimento") { Release = ReleaseMode.Counted, Count = 1 };
        var b = Store.Copy(a);
        b.Name = "Jogo";
        b.Active = 2;
        b.Macros[0].Steps[1] = b.Macros[0].Steps[1] with { Delay = 960 };
        loja.Data.Profiles = [a, b, original.Carregar(new Profile { Name = "Padrão" })];
        loja.Data.Current = 2;
        loja.Save();
        var janela = new MainWindow(loja, sessao);
        var modal = janela.FindControl<Grid>("Modal")!;
        NativeMenu menu = new();
        janela.StateSaved += () => menu = App.MenuBandeja(janela, () => janela.Show());
        NativeMenuItem Item(NativeMenu lista, string rotulo) =>
            lista.Items.OfType<NativeMenuItem>().Single(i => i.Header == rotulo);
        void Acionar(NativeMenuItem item)
        {
            ((INativeMenuItemExporterEventsImplBridge)item).RaiseClicked();
            Flush();
        }
        void Selecionar(string nome) => Acionar(Item(Item(menu, "Perfis").Menu!, nome));
        bool Marcado(string nome) => Item(menu, "Perfis").Menu!.Items.OfType<NativeMenuItem>().Any(i => i.Header == nome);
        Control Obter(string nome) => janela.GetVisualDescendants().OfType<Control>().Single(c => c.Name == nome);
        void Tocar(string nome)
        {
            Flush();
            var ponto = Obter(nome).TranslatePoint(new Point(12, 15), janela)!.Value;
            Clicar(janela, (int)ponto.X, (int)ponto.Y);
        }
        bool Acabou() => !modal.IsVisible && Obter("AutoMouse").IsEnabled && !sessao.Ocupada;
        bool SemPendencias() => Acabou() && janela.BotoesPendentes == 0 && !Obter("ReviewBindings").IsVisible &&
            !menu.Items.OfType<NativeMenuItem>().Any(i => i.Header?.StartsWith("Revisar") == true);
        bool MenuOriginal() => menu.Items.Count == 3 &&
            menu.Items.OfType<NativeMenuItem>().Select(i => i.Header).SequenceEqual(["Configurações", "Sobre", "Sair"]);
        bool LayoutOriginal() => !janela.LinuxTools && MenuOriginal() && !Obter("ReviewBindings").IsEffectivelyVisible &&
            !janela.DicaBandeja.Contains("Voltar") && janela.DicaBandeja.Contains("83%") &&
            !janela.FindControl<Border>("Notice")!.IsVisible && !modal.IsVisible;
        bool Intervalo(int ms) => BitConverter.ToUInt16(mouse.Banco, 22) == ms && mouse.Botoes[9] == 0x71;
        bool Texto(string texto) => modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == texto);
        Color CorAba(int i) => ((ISolidColorBrush)Obter("Tab" + i).GetVisualDescendants()
            .OfType<TextBlock>().Single().Foreground!).Color;
        janela.Show();
        try
        {
            check(Esperar(() => sessao.Monitor.Ativo?.Percentual == 83) && mouse.Escritas == 0,
                "troca de macros • iniciar só lê");
            check(LayoutOriginal(), "a bandeja padrão reproduz as três ações de Skin/menu.xml");
            janela.MouseMove(new Point(70, 210));
            Flush();
            var cinza = Color.Parse("#CACACA");
            check(CorAba(0) == Colors.White && CorAba(1) == Colors.White && CorAba(2) == cinza && CorAba(3) == cinza,
                "a aba selecionada e a sob o ponteiro ficam brancas como em Skin/main.xml");
            janela.MouseMove(new Point(800, 425));
            Flush();
            check(CorAba(1) == cinza && CorAba(0) == Colors.White, "o texto volta ao cinza ao sair da aba");
            Acionar(Item(menu, "Configurações"));
            check(Texto("Software/Hardware") && !Texto("Idioma e conexão"),
                "Configurações abre a mesma engrenagem do M999 com F8 oculto");
            Clicar(janela, 945, 86);
            F8(janela);
            janela.Hide();
            Selecionar("Trabalho");
            check(Marcado("…  Trabalho"), "a bandeja indica o envio pendente enquanto o app aguarda a última escolha");
            check(Esperar(() => janela.DicaBandeja.Contains("Voltar")) && !janela.IsVisible &&
                !modal.IsVisible && mouse.Escritas == 0 && janela.DicaBandeja.Contains("83%"),
                "troca de macros • a bandeja identifica o botão preservado sem abrir a janela");
            Acionar(Item(menu, "Revisar botões (1)"));
            check(janela.IsVisible && modal.IsVisible && !Obter("ApplyBindings").IsEnabled,
                "a revisão da bandeja abre sem aceitar o envio");
            Tocar("AllowBindings");
            Tocar("KeepBindings");
            check(!modal.IsVisible && mouse.Escritas == 0 && Obter("ReviewBindings").IsVisible,
                "cancelar conserva o botão e o acesso à revisão");
            Tocar("ReviewBindings");
            check(!Obter("ApplyBindings").IsEnabled, "a caixa volta desmarcada");
            Tocar("AllowBindings");
            Tocar("ApplyBindings");
            check(Esperar(() => Intervalo(480) && SemPendencias()) && !janela.DicaBandeja.Contains("Voltar"),
                "macros • 480 ms e vínculo conferido. O aviso sai da janela e da bandeja");
            F8(janela);
            check(LayoutOriginal(), "ocultar as ferramentas também remove os atalhos do menu e a confirmação");
            mouse.Comandos.Clear();
            EscolherAjuste(janela, 156, 109, 1);
            check(LayoutOriginal(), "a lateral e a bandeja permanecem limpas durante a troca");
            check(Esperar(() => janela.BotoesPendentes == 16 && Acabou()) && mouse.Dados[12] == 2 &&
                Intervalo(480) && !mouse.Comandos.Contains(0x15), "a lista troca o DPI, sem herdar permissão");
            janela.RevisarBotoes();
            check(LayoutOriginal(), "mesmo com macro pendente, não aparecem botão, modal, faixa nem aviso na bandeja");
            if (!cabo) Captura(janela, fotos, "M999-Perfil-Parcial");
            foreach (int aba in new[] { 1, 2, 3, 0 })
            {
                Tocar("Tab" + aba);
                check(LayoutOriginal() && janela.BotoesPendentes == 16, $"aba {aba + 1} mantém as ferramentas ocultas");
            }
            Clicar(janela, 690, 227);
            bool ProtecaoVisivel() => janela.GetVisualDescendants().OfType<TextBlock>().Any(t =>
                t.IsEffectivelyVisible && t.Text?.StartsWith("Macros protegidas") == true);
            check(janela.SelectedKey == 4 && !ProtecaoVisivel(), "selecionar Voltar abre a edição sem mensagens do Linux");
            var antesF8 = mouse.Escritas;
            F8(janela);
            check(Obter("ReviewBindings").IsEffectivelyVisible && Marcado("⚠  Jogo") &&
                janela.DicaBandeja.Contains("Voltar") && ProtecaoVisivel(),
                "só o F8 mostra a proteção da macro, o botão preservado e o menu estendido");
            var revisar = Item(menu, "Revisar botões (1)");
            var escolher = Item(Item(menu, "Perfis").Menu!, "Trabalho");
            F8(janela);
            Acionar(revisar);
            Acionar(escolher);
            check(LayoutOriginal() && !ProtecaoVisivel() && loja.Data.Selected == b && janela.BotoesPendentes == 16 &&
                mouse.Escritas == antesF8, "itens antigos da bandeja ficam inativos após ocultar o F8");
            F8(janela);
            if (!cabo) Captura(janela, fotos, "M999-Perfil-F8");
            Tocar("ReviewBindings");
            check(Texto("Cópia • 100 / 480 ms") && Texto("Esperas • 100 / 960 ms"),
                "as esperas da cópia local e do novo perfil são identificadas separadamente");
            if (!cabo) Captura(janela, fotos, "M999-Revisar-Botoes");
            Tocar("AllowBindings");
            check(!Obter("ApplyBindings").IsEnabled, "mesmo nome e índice ainda exigem reconhecer a cópia");
            Tocar("RecognizeBindings");
            mouse.Comandos.Clear();
            Tocar("ApplyBindings");
            check(Esperar(() => Intervalo(960) && SemPendencias()) && !mouse.Comandos.Contains(6) &&
                mouse.Comandos.IndexOf(9) < mouse.Comandos.IndexOf(0x15) &&
                mouse.Comandos.LastIndexOf(9) > mouse.Comandos.LastIndexOf(0x15),
                "960 ms • desvincula, substitui os eventos e restaura o vínculo, sem reenviar DPI");
            check(Directory.EnumerateFiles(Path.Combine(loja.DirectoryPath, "antes-de-aplicar", "macros")).Any(),
                "guarda os eventos antigos da cópia antes de substituir o banco");
            F8(janela);
            mouse.Comandos.Clear();
            EscolherAjuste(janela, 156, 109, 0);
            check(Esperar(() => Intervalo(480) && SemPendencias()) && LayoutOriginal() && mouse.Dados[12] == 1 &&
                mouse.Comandos.Count(c => c == 0x15) == 2, "retorno pela lista aplica DPI e 480 ms com F8 oculto");
            F8(janela);
            janela.Hide();
            mouse.Comandos.Clear();
            Selecionar("Jogo");
            check(Esperar(() => Intervalo(960) && SemPendencias()) && !janela.IsVisible && mouse.Dados[12] == 2 &&
                mouse.Comandos.Count(c => c == 0x15) == 2, "retorno pela bandeja aplica 960 ms sem abrir a revisão");
            janela.Show();
            Flush();
            b.Macros[0].Steps[1] = b.Macros[0].Steps[1] with { Delay = 720 };
            janela.Save(Parte.Botoes, 16);
            check(Esperar(() => Intervalo(720) && SemPendencias()), "edição posterior respeita a autorização dada");
            var igual = Store.Copy(b);
            igual.Name = "Outro";
            loja.Data.Profiles.Add(igual);
            mouse.Comandos.Clear();
            janela.ProfileAt(3);
            check(Esperar(() => Obter("ReviewBindings").IsVisible) && mouse.Escritas == 0,
                "um perfil idêntico também requer reconhecer a cópia");
            Tocar("ReviewBindings");
            Tocar("RecognizeBindings");
            Tocar("AllowBindings");
            Tocar("ApplyBindings");
            check(Esperar(SemPendencias) && Marcado("✓  Outro") && mouse.Comandos.Contains(8) && mouse.Escritas == 0,
                "cópia idêntica confere a leitura sem regravar");
            mouse.Comandos.Clear();
            janela.ProfileAt(1);
            check(Esperar(() => SemPendencias() && !janela.AplicandoEdicoes && Marcado("✓  Jogo")) &&
                Intervalo(720) && mouse.Comandos.Contains(8) && mouse.Escritas == 0,
                "retorno à edição já enviada confere o banco idêntico sem regravar");
            mouse.Comandos.Clear();
            janela.Hide();
            Selecionar("Padrão");
            check(Esperar(() => janela.DicaBandeja.Contains("Voltar")) && Intervalo(720) && mouse.Dados[12] == 1,
                "o perfil padrão não remove a macro automaticamente");
            Acionar(Item(menu, "Revisar botões (1)"));
            string arquivo = Path.Combine(loja.DirectoryPath, "macros-enviadas.json");
            Tocar("RecognizeBindings");
            Tocar("AllowBindings");
            mouse.Comandos.Clear();
            File.Move(arquivo, arquivo + ".teste");
            Tocar("ApplyBindings");
            check(!modal.IsVisible && mouse.Escritas == 0 && Obter("ReviewBindings").IsVisible,
                "a perda da cópia local durante a revisão invalida o aceite");
            Tocar("ReviewBindings");
            check(modal.IsVisible && !modal.GetVisualDescendants().Any(c => c.Name == "ApplyBindings") &&
                Intervalo(720), "sem a cópia local não oferece substituir nem remover o vínculo");
            Tocar("KeepBindings");
            File.Move(arquivo + ".teste", arquivo);
            Tocar("ReviewBindings");
            Tocar("RecognizeBindings");
            check(!Obter("ApplyBindings").IsEnabled, "reconhecer a cópia sozinho não remove o vínculo");
            Tocar("AllowBindings");
            Tocar("ApplyBindings");
            check(Esperar(() => mouse.Botoes[9] == 0x10 && SemPendencias()) &&
                original.Igual(new PerfilMouse(mouse.Dados, mouse.Botoes)) && !mouse.Comandos.Contains(0x15),
                "retorno a Voltar e aos 213 bytes originais sem apagar eventos");
            if (cabo) check(!mouse.Comandos.Contains(0xaa), "a revisão por cabo não consulta o rádio");
            mouse.Comandos.Clear();
            Selecionar("Trabalho");
            check(Esperar(() => Intervalo(480) && SemPendencias()), "o perfil autorizado volta após remover os vínculos");
            // Interromper a sessão descarta as permissões, inclusive a do perfil anterior.
            Tocar("AutoMouse");
            Tocar("AutoMouse");
            Tocar("AutoBattery");
            Tocar("StartAuto");
            check(Esperar(() => sessao.Monitor.Marcado(alvo) && Acabou()), "reinicia a sessão sem herdar autorizações");
            mouse.Comandos.Clear();
            Selecionar("Jogo");
            check(Esperar(() => Obter("ReviewBindings").IsVisible), "novo pedido antes de cancelar");
            Tocar("ReviewBindings");
            Tocar("RecognizeBindings");
            Tocar("AllowBindings");
            mouse.Comandos.Clear();
            janela.ProfileAt(3);
            check(!modal.IsVisible && Esperar(() => janela.BotoesPendentes == 16 && Acabou()) &&
                mouse.Escritas == 0 && Intervalo(480), "uma nova seleção descarta a confirmação em aberto");
            check(Obter("ReviewBindings").IsVisible, "outra seleção começa protegida");
            Tocar("ReviewBindings");
            Tocar("RecognizeBindings");
            Tocar("AllowBindings");
            if (cabo)
            {
                mouse.Dados[11] = 1;
                Tocar("ApplyBindings");
                check(Esperar(() => !sessao.Ocupada && !modal.IsVisible && Acabou()) &&
                    mouse.Escritas == 0 && mouse.Dados[11] == 1,
                    "alteração externa depois da revisão cancela a gravação sem substituir os dados");
            }
            else
            {
                alvo = alvo with { Instancia = alvo.Instancia + 1 };
                var atualizar = sessao.AtualizarAsync();
                check(Esperar(() => atualizar.IsCompletedSuccessfully && !modal.IsVisible) &&
                    mouse.Escritas == 0 && !janela.DicaBandeja.Contains("Voltar"),
                    "a troca de receptor fecha a revisão e invalida o aceite");
            }
        }
        finally { janela.Close(); }
    }
}

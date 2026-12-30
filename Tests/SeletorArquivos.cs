using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using M999;

static partial class TestesConexao
{
    // Só o seletor de arquivos do sistema é substituído. O restante passa pela janela.
    sealed class JanelaArquivos(Store loja) : MainWindow(loja)
    {
        internal string? Nome;
        internal byte[]? Dados;
        internal bool Cancelar;

        internal override Task<bool> GravarArquivo(FilePickerSaveOptions opcoes, byte[] dados)
        {
            if (Cancelar) return Task.FromResult(false);
            Nome = opcoes.SuggestedFileName;
            Dados = dados;
            return Task.FromResult(true);
        }

        internal override Task<T?> LerArquivo<T>(FilePickerOpenOptions opcoes) where T : class =>
            Task.FromResult<T?>(Cancelar ? null : Store.ImportarArquivo<T>(new MemoryStream(Dados!), Nome!));
    }

    internal static void TestarArquivos(string temp, string fotos, Action<bool, string> check)
    {
        var loja = new Store(Path.Combine(temp, "arquivos"));
        loja.Data.Real = false;
        loja.Data.Portuguese = true;
        var p = loja.Data.Selected;
        p.Name = "TesteM999";
        p.Rate = 500;
        p.Macros.Add(new Sequence { Name = "Movimento", Steps =
            [new("80", Stroke.MoveRight, 100), new("80", Stroke.MoveLeft, 480)] });
        p.Keys[4] = new Binding(Mode.Macro, "Movimento") { Release = ReleaseMode.Counted, Count = 2 };
        loja.Save();
        var anterior = File.ReadAllBytes(loja.FilePath);
        var janela = new JanelaArquivos(loja);
        var modal = janela.FindControl<Grid>("Modal")!;
        Button Botao(string nome) => modal.GetVisualDescendants().OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == nome);
        void Apertar(Control alvo)
        {
            var pt = alvo.TranslatePoint(new Point(15, alvo.Bounds.Height / 2), janela)!.Value;
            Clicar(janela, (int)pt.X, (int)pt.Y);
        }

        janela.Show();
        try
        {
            Flush();
            Clicar(janela, 188, 602);
            check(!modal.IsVisible && janela.Nome == "TesteM999.json" && janela.Dados!.SequenceEqual(Store.Export(p)),
                "perfil • exportação direta inclui macro e vínculo com o F8 oculto");
            Clicar(janela, 115, 211);
            Clicar(janela, 386, 590);
            var movimento = p.Macros[0];
            var reaberta = Store.ImportarArquivo<Sequence>(new MemoryStream(janela.Dados!), janela.Nome!);
            check(!modal.IsVisible && janela.Nome == "Movimento.mac" && reaberta.Name == movimento.Name &&
                reaberta.Steps.SequenceEqual(movimento.Steps), "macro • exportação direta em .mac mantém nome, ações e esperas");
            movimento.Steps.Insert(0, new Step("Wait", Stroke.Wait, 15));
            Clicar(janela, 386, 590);
            check(!modal.IsVisible && janela.Nome == "Movimento.json" && janela.Dados!.SequenceEqual(Store.Export(movimento)),
                "macro • JSON preserva a pausa avulsa que o .mac incorporaria à ação");
            movimento.Steps.RemoveAt(0);
            movimento.Steps.Add(new Step("A", Stroke.Down, 10));
            Clicar(janela, 386, 590);
            check(janela.Nome == "Movimento.json" && janela.Dados!.SequenceEqual(Store.Export(movimento)),
                "macro • JSON preserva também um rascunho sem soltura");
            movimento.Steps.RemoveAt(2);
            F8(janela);
            Clicar(janela, 188, 602);
            var aceitar = modal.GetVisualDescendants().OfType<CheckBox>().Single();
            check(modal.IsVisible && Botao("Linux (.json)").IsEnabled && !Botao("Windows (.json)").IsEnabled &&
                modal.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text!.Contains("Voltar")),
                "perfil • a tela identifica o botão que voltaria ao padrão só no arquivo");
            Captura(janela, fotos, "Preview5-Exportar-Perfil");
            Apertar(aceitar);
            check(Botao("Windows (.json)").IsEnabled, "perfil • exige concordância para substituir o vínculo só na cópia");
            Apertar(Botao("Windows (.json)"));
            var windows = janela.Dados!;
            check(!modal.IsVisible && janela.Nome == "TesteM999.windows.json" && windows != null &&
                File.ReadAllBytes(loja.FilePath).SequenceEqual(anterior), "perfil • exporta Windows sem alterar o original");
            Clicar(janela, 188, 602);
            Apertar(Botao("Linux (.json)"));
            check(janela.Nome == "TesteM999.json" && janela.Dados!.SequenceEqual(Store.Export(p)),
                "perfil • a cópia nativa conserva os vínculos sem confirmação extra");
            janela.Cancelar = true;
            Clicar(janela, 188, 602);
            Apertar(Botao("Linux (.json)"));
            check(!modal.IsVisible && File.ReadAllBytes(loja.FilePath).SequenceEqual(anterior),
                "perfil • cancelar no seletor não grava nem edita");
            janela.Cancelar = false;
            Clicar(janela, 115, 211);
            Clicar(janela, 386, 590);
            check(modal.IsVisible && Botao("Windows (.mac)").IsEnabled, "macro • exportação .mac sem renomear a extensão");
            Captura(janela, fotos, "Preview5-Exportar-Macro");
            Apertar(Botao("Windows (.mac)"));
            var mac = janela.Dados!;
            check(janela.Nome == "Movimento.mac" && mac != null, "macro • sugere o nome do arquivo para Windows");
            janela.Dados = windows;
            janela.Nome = "TesteM999.windows.json";
            Clicar(janela, 32, 602);
            var importado = loja.Data.Selected;
            check(importado.Name == "TesteM999 (2)" && importado.Rate == 500 && importado.Macros.Count == 0 &&
                importado.Keys[4].Value == "Backward" && p.Keys[4].Type == Mode.Macro,
                "perfil • reimportar pela janela cria uma cópia sem vínculo incorreto");
            janela.Dados = mac;
            janela.Nome = "Movimento.mac";
            Clicar(janela, 245, 590);
            Clicar(janela, 245, 590);
            check(importado.Macros.Count == 2 && importado.Macros[0].Steps.SequenceEqual(p.Macros[0].Steps)
                && importado.Macros[1].Name == "Movimento (2)" && importado.Keys[4].Value == "Backward",
                "macro • importa duas vezes sem colidir com o nome nem atribuir o botão");

            var salvo = File.ReadAllBytes(loja.FilePath);
            void TestarSemEscrita()
            {
                var aviso = janela.FindControl<TextBlock>("NoticeText")!;
                bool Falhou() => aviso.IsEffectivelyVisible &&
                    aviso.Text?.Contains("Falha ao salvar no computador") == true;
                Clicar(janela, 245, 590);
                check(Falhou() && importado.Macros.Count == 2,
                    "macro • falha ao salvar cancela a importação e mantém a mensagem de erro");
                janela.Dados = windows;
                janela.Nome = "TesteM999.windows.json";
                aviso.Text = "";
                Clicar(janela, 32, 602);
                check(Falhou() && loja.Data.Selected == importado && loja.Data.Profiles.Count == 2,
                    "perfil • falha ao salvar preserva a seleção anterior sem anunciar sucesso");
            }
            if (OperatingSystem.IsLinux() && Environment.UserName != "root")
            {
                var modo = File.GetUnixFileMode(loja.DirectoryPath);
                File.SetUnixFileMode(loja.DirectoryPath, UnixFileMode.UserRead | UnixFileMode.UserExecute);
                try { TestarSemEscrita(); }
                finally { File.SetUnixFileMode(loja.DirectoryPath, modo); }
            }
            else
            {
                // Mesmo com privilégios para ignorar o modo da pasta, a troca deve falhar.
                File.Move(loja.FilePath, loja.FilePath + ".salvo");
                Directory.CreateDirectory(loja.FilePath);
                try { TestarSemEscrita(); }
                finally
                {
                    Directory.Delete(loja.FilePath);
                    File.Move(loja.FilePath + ".salvo", loja.FilePath);
                }
            }
            check(File.ReadAllBytes(loja.FilePath).SequenceEqual(salvo),
                "importação • as duas falhas preservam o arquivo anterior");
            TestarExportacaoLocal(janela, temp, check);
        }
        finally { janela.Close(); }
    }

    static void TestarExportacaoLocal(MainWindow janela, string temp, Action<bool, string> check)
    {
        var pasta = Directory.CreateDirectory(Path.Combine(temp, "exportacao-local")).FullName;
        string caminho = Path.Combine(pasta, "cópia de segurança.mac");
        byte[] original = [0x00, 0xFF, 0x34, 0xAA];
        void Gravar(Action<Stream> escrever) => janela.ExportarLocal(caminho, escrever).GetAwaiter().GetResult();
        Gravar(f => f.Write(original));
        bool falhou = false;
        try
        {
            Gravar(f =>
            {
                f.WriteByte(1);
                f.Flush();
                throw new IOException("Falha de escrita simulada.");
            });
        }
        catch (IOException e) when (e.Message == "Falha de escrita simulada.") { falhou = true; }
        check(falhou && File.ReadAllBytes(caminho).SequenceEqual(original) &&
            Directory.EnumerateFiles(pasta).Single() == caminho,
            "exportação • falha após escrita parcial mantém o backup sem deixar temporário");
        Gravar(f => f.WriteByte(2));
        check(File.ReadAllBytes(caminho) is [2] &&
            (!OperatingSystem.IsLinux() || File.GetUnixFileMode(caminho) == (UnixFileMode.UserRead | UnixFileMode.UserWrite)),
            "exportação • substitui o arquivo inteiro em modo privado ao concluir");
        if (!OperatingSystem.IsLinux()) return;
        bool Recusou()
        {
            try { Gravar(f => f.WriteByte(3)); }
            catch (UnauthorizedAccessException) { return true; }
            return false;
        }
        File.SetUnixFileMode(caminho, UnixFileMode.UserRead);
        check(Recusou() && File.ReadAllBytes(caminho) is [2],
            "exportação • pasta gravável não autoriza substituir arquivo somente leitura");
        File.SetUnixFileMode(caminho, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var anterior = caminho;
        caminho = Path.Combine(pasta, "link.mac");
        File.CreateSymbolicLink(caminho, anterior);
        check(Recusou() && File.ResolveLinkTarget(caminho, false)?.FullName == anterior && File.ReadAllBytes(anterior) is [2],
            "exportação • preserva o link simbólico e o conteúdo do destino");
    }
}

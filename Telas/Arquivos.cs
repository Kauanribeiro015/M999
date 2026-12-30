using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace M999;

public partial class MainWindow
{
    static readonly FilePickerFileType JsonKind = new("M999 • JSON")
    {
        Patterns = ["*.json", "*.Json", "*.JSON"],
        MimeTypes = ["application/json"]
    };
    static readonly FilePickerFileType MacroWindows = new("Macro Files (*.mac)")
    {
        Patterns = ["*.mac", "*.MAC"]
    };
    static readonly FilePickerFileType TiposMacro = new("M999 • MAC / JSON")
    {
        Patterns = [.. MacroWindows.Patterns!, .. JsonKind.Patterns!]
    };

    internal virtual async Task<T?> LerArquivo<T>(FilePickerOpenOptions opcoes) where T : class
    {
        var selected = await StorageProvider.OpenFilePickerAsync(opcoes);
        if (selected.Count == 0) return null;
        using var item = selected[0];
        await using var input = await item.OpenReadAsync();
        return Store.ImportarArquivo<T>(input, item.Name);
    }

    async Task ImportarArquivo(bool perfil)
    {
        StopInteractions();
        var destino = P;
        try
        {
            var opcoes = new FilePickerOpenOptions
            {
                Title = perfil ? T("Import profile", "Importar perfil") : T("Import macro", "Importar macro"),
                FileTypeFilter = perfil ? [JsonKind] : [TiposMacro, MacroWindows, JsonKind],
                AllowMultiple = false
            };
            var p = perfil ? await LerArquivo<Profile>(opcoes) : null;
            var m = perfil ? null : await LerArquivo<Sequence>(opcoes);
            if (p == null && m == null) return;

            // A seleção pode ter mudado enquanto o seletor estava aberto.
            var anterior = (Data.Current, macroIndex, rowIndex);
            if (p != null)
            {
                foreach (var seq in p.Macros) seq.Shared = false;
                store.Add(p, Store.Unique(p.Name, Data.Profiles.Select(x => x.Name)));
                macroIndex = rowIndex = -1;
            }
            else if (m != null)
            {
                if (P != destino)
                {
                    Toast(T("Profile changed. Import the macro again.", "O perfil mudou. Importe a macro novamente."));
                    return;
                }
                m.Name = Store.Unique(m.Name, P.Macros.Select(x => x.Name));
                m.Shared = false;
                AddMacro(m);
            }
            // Importar só altera os dados locais. Não equivale a selecionar o perfil para aplicação.
            if (!Save())
            {
                if (p != null) Data.Profiles.Remove(p);
                if (m != null) destino.Macros.Remove(m);
                (Data.Current, macroIndex, rowIndex) = anterior;
                Draw();
                return;
            }
            Draw();
            if (perfil && P.Keys.Any(b => b.Type == Mode.Preserved))
                Toast(T("Imported. Unknown assignments and macro indices are protected.",
                    "Perfil importado. Atribuições desconhecidas e índices de macro ficaram protegidos."));
            else Toast(T("Imported.", "Importação concluída."));
        }
        catch (Exception e)
        {
            Toast(T("File error. ", "Erro no arquivo. ") + e.Message);
        }
    }

    // O formato .mac agrupa esperas e pode desdobrar um clique em duas linhas.
    // Só o ofereça por padrão se o editor puder recuperar exatamente o que foi salvo.
    static (string Extensao, byte[] Dados) ExportarSequencia(Sequence macro)
    {
        try
        {
            var bytes = ArquivosWindows.ExportarMacro(macro);
            using var fluxo = new MemoryStream(bytes);
            var lida = Store.ImportarArquivo<Sequence>(fluxo, macro.Name + ".mac");
            if (macro.Name == lida.Name && macro.MesmosEventos(lida))
                return ("mac", bytes);
        }
        catch (InvalidDataException)
        {
            // Uma sequência local pode exceder os limites do formato do mouse.
        }
        return ("json", Store.Export(macro));
    }

    // Os dois formatos de perfil usam .json. Defina o conteúdo antes do seletor
    // de destino, pois vários portais do Linux não devolvem o filtro escolhido.
    void EscolherExportacao(bool perfil)
    {
        StopInteractions();
        if (!perfil && CurrentMacro == null)
        {
            Toast(T("Select a macro.", "Selecione uma macro."));
            return;
        }

        var copia = Store.Copy(P);
        var macro = perfil ? null : copia.Macros[macroIndex];
        var nome = macro?.Name ?? copia.Name;
        string titulo = perfil ? T("Export profile", "Exportar perfil") : T("Export macro", "Exportar macro");
        if (!LinuxTools)
        {
            Guard(() =>
            {
                var (extensao, dados) = macro == null ? ("json", Store.Export(copia)) : ExportarSequencia(macro);
                _ = SalvarArquivo(titulo, nome + "." + extensao, extensao, dados);
            });
            return;
        }
        var padroes = perfil ? ArquivosWindows.BotoesSemEquivalente(copia) : [];
        bool avisar = padroes.Length > 0;
        var painel = Dialog(titulo + "  •  " + nome, 554, avisar ? 300 : 234);
        Put(painel, T("M999 for Linux", "M999 para Linux"), 20, 54, 490, 24, 15);
        Put(painel, perfil ? T("Full backup with macros and assignments.", "Backup completo com macros e atribuições.")
            : T("Keeps every step as edited.", "Preserva os passos como foram editados."), 20, 80, 510);
        At(painel, Rule(), 20, 113, 512, 1);
        Put(painel, T("Redragon for Windows", "Redragon para Windows"), 20, 124, 500, 24, 15);
        Put(painel, perfil
            ? T("Settings and buttons. Export macros separately as .mac.", "Ajustes e botões. Exporte as macros separadamente em .mac.")
            : T("Up to 60 events. Each click uses two events.", "Até 60 eventos. Cada clique ocupa dois eventos."), 20, 150, 512);

        void Escolher(bool windows)
        {
            Guard(() =>
            {
                byte[] dados = (windows, macro) switch
                {
                    (true, null) => ArquivosWindows.ExportarPerfil(copia, permitirPadroes: avisar),
                    (true, _) => ArquivosWindows.ExportarMacro(macro),
                    (false, null) => Store.Export(copia),
                    (false, _) => Store.Export(macro)
                };
                string extensao = windows && !perfil ? "mac" : "json";
                string arquivo = nome + (windows && perfil ? ".windows" : "") + "." + extensao;
                EndDialog();
                _ = SalvarArquivo(titulo, arquivo, extensao, dados);
            });
        }

        int y = avisar ? 248 : 183;
        At(painel, Btn("Linux (.json)", () => Escolher(false)), 20, y, 155, 32);
        var win = At(painel, Btn(perfil ? "Windows (.json)" : "Windows (.mac)", () => Escolher(true)), 186, y, 180, 32);
        At(painel, Btn(T("Cancel", "Cancelar"), EndDialog), 377, y, 155, 32);
        if (avisar)
        {
            var botoes = string.Join(", ", padroes.Select(NomeBotao));
            Put(painel, T("No portable assignment • ", "Sem atribuição compatível • ") + botoes, 20, 178, 512);
            win.IsEnabled = false;
            At(painel, Check(T("Use the default for these buttons in the Windows copy only",
                "Usar o padrão nesses botões só na cópia para Windows"), false, ok => win.IsEnabled = ok),
                20, 206, 512, 30);
        }
    }

    async Task SalvarArquivo(string titulo, string arquivo, string extensao, byte[] dados)
    {
        try
        {
            var opcoes = new FilePickerSaveOptions
            {
                Title = titulo, DefaultExtension = extensao, ShowOverwritePrompt = true,
                SuggestedFileName = arquivo, FileTypeChoices = [extensao == "mac" ? MacroWindows : JsonKind]
            };
            if (await GravarArquivo(opcoes, dados))
                Toast(T("Exported.", "Exportação concluída."));
        }
        catch (Exception e)
        {
            Toast(T("File error. ", "Erro no arquivo. ") + e.Message);
        }
    }

    internal virtual async Task<bool> GravarArquivo(FilePickerSaveOptions opcoes, byte[] dados)
    {
        using var output = await StorageProvider.SaveFilePickerAsync(opcoes);
        if (output == null) return false;
        if (!output.Name.EndsWith("." + opcoes.DefaultExtension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(T("Use the file extension .", "Use a extensão .") + opcoes.DefaultExtension);
        if (output.TryGetLocalPath() is { } caminho && Path.IsPathFullyQualified(caminho))
            await ExportarLocal(caminho, f => f.Write(dados));
        else
        {
            // Um portal sem caminho local pode truncar o destino já ao abri-lo.
            // Sem troca atômica, aceite apenas um arquivo comprovadamente vazio.
            if ((await output.GetBasicPropertiesAsync()).Size != 0)
                throw new IOException(T("Choose a new file or a local folder.",
                    "Escolha um arquivo novo ou uma pasta local."));
            await using var stream = await output.OpenWriteAsync();
            await stream.WriteAsync(dados);
            await stream.FlushAsync();
        }
        return true;
    }

    internal Task ExportarLocal(string caminho, Action<Stream> escrever)
    {
        var destino = new FileInfo(caminho);
        bool existe = destino.Exists;
        // Renomear em uma pasta gravável poderia substituir até um arquivo protegido.
        if (destino.LinkTarget != null || (existe && destino.IsReadOnly))
            throw new UnauthorizedAccessException(T("Choose a writable file that is not a link.",
                "Escolha um arquivo gravável que não seja um link."));
        return Task.Run(() => ArquivoAtomico.Gravar(caminho, escrever, substituir: existe));
    }
}

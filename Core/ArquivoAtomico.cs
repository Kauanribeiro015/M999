namespace M999;

internal static class ArquivoAtomico
{
    internal static void Gravar(string caminho, Action<Stream> escrever, bool substituir = true)
    {
        var destino = Path.GetFullPath(caminho);
        var temporario = Path.Combine(Path.GetDirectoryName(destino)!, $".m999-{Guid.NewGuid():N}.tmp");
        var opcoes = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (OperatingSystem.IsLinux())
            opcoes.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        // Só remova o temporário se foi esta operação que o criou.
        var arquivo = new FileStream(temporario, opcoes);
        try
        {
            using (arquivo)
            {
                escrever(arquivo);
                arquivo.Flush(true);
            }
            File.Move(temporario, destino, overwrite: substituir);
        }
        catch
        {
            File.Delete(temporario);
            throw;
        }
    }
}

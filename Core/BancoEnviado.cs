using System.Text;

namespace M999;

// A tabela do dispositivo contém índices, mas não os nomes ou as ações.
// Uma cópia local nunca é prova de que o conteúdo do banco ainda seja o mesmo.
internal sealed class BancoEnviado
{
    readonly PerfilMouse leitura;
    readonly Profile fonte;
    readonly byte[]? eventos;
    internal string Nomes => string.Join(", ", fonte.Macros.Select(m => m.Name));
    internal IReadOnlyList<Step>? PassosDaCopia(int botao) =>
        fonte.Keys[botao] is { Type: Mode.Macro } b
            ? fonte.Macros.Single(m => m.Name == b.Value).Steps.AsReadOnly() : null;
    internal bool MesmoConteudo(byte[]? banco) => eventos != null && banco != null && eventos.AsSpan().SequenceEqual(banco);
    internal bool MesmaCopia(BancoEnviado? outra) => outra != null &&
        (eventos == null) == (outra.eventos == null) &&
        Store.Export(fonte).AsSpan().SequenceEqual(Store.Export(outra.fonte));

    // Uma mudança de DPI não altera as macros. Confira a cópia com a leitura
    // usada ao salvá-la e os vínculos atuais separadamente.
    internal bool ContinuaSalvo(string pasta) =>
        eventos != null && MesmaCopia(Buscar(pasta, leitura));

    internal bool Autoriza(Profile perfil, int afetados)
    {
        if (eventos == null) return false;
        for (int i = 0; i < 5; i++)
        {
            var anterior = fonte.Keys[i];
            var atual = perfil.Keys[i];
            // Inclui a função comum que substituiria uma macro do outro perfil.
            if ((anterior.Type == Mode.Macro || atual.Type == Mode.Macro || (afetados & (1 << i)) != 0)
                && atual != anterior) return false;
        }
        return fonte.Macros.All(m => perfil.Macros.Any(s => s.Name == m.Name && s.MesmosEventos(m)));
    }

    BancoEnviado(PerfilMouse mouse, Profile perfil, byte[]? banco)
    {
        leitura = mouse;
        fonte = perfil;
        eventos = banco;
    }

    internal bool MesmosVinculos(PerfilMouse mouse)
    {
        for (int pos = 0; pos < PerfilMouse.Tabela; pos += 3)
        {
            if (leitura.Teclas[pos] is not (0x70 or 0x71) && mouse.Teclas[pos] is not (0x70 or 0x71)) continue;
            if (!leitura.Teclas.Slice(pos, 3).SequenceEqual(mouse.Teclas.Slice(pos, 3))) return false;
        }
        return true;
    }

    internal static BancoEnviado Criar(PerfilMouse mouse, Profile origem, bool formatoAtual = true)
    {
        int ativos = mouse.BotoesComMacro;
        if (ativos == 0) throw new InvalidDataException("Não há macros atribuídas aos cinco botões.");
        var copia = mouse.Carregar(origem);
        for (int i = 0; i < 5; i++)
        {
            if (!mouse.VinculoMacro(i)) continue;
            if (origem.Keys[i].Type != Mode.Macro)
                throw new InvalidDataException("Falta a cópia da macro vinculada.");
            copia.Keys[i] = origem.Keys[i];
        }
        copia.Macros.RemoveAll(m => !copia.Keys.Any(b => b.Type == Mode.Macro && b.Value == m.Name));
        // Só reconhecer a cópia se ela reproduzir todos os índices e modos,
        // inclusive quando a mesma sequência é compartilhada por vários botões.
        var limpo = mouse.Alterar(new Profile(), Parte.Botoes, ativos);
        var plano = limpo.Planejar(copia, Parte.Botoes, ativos);
        if (plano.Banco == null || !plano.Depois.Igual(mouse))
            throw new InvalidDataException("Os vínculos de macro não correspondem à cópia local.");
        // A cópia antiga identifica os vínculos, mas foi enviada com a outra ordem
        // de pausas. Não pule o próximo envio autorizado por igualdade aparente.
        return new(mouse, copia, formatoAtual ? plano.Banco : null);
    }

    internal static BancoEnviado? Buscar(string pasta, PerfilMouse mouse)
    {
        string arquivo = Path.Combine(pasta, "macros-enviadas.json");
        if (!mouse.TemMacros || !File.Exists(arquivo)) return null;
        try
        {
            using var stream = File.OpenRead(arquivo);
            var perfil = Store.ImportarBanco(stream, out bool formatoAtual);
            for (int i = 0; i < 5; i++)
                if (mouse.VinculoMacro(i) != (perfil.Keys[i].Type == Mode.Macro)) return null;
            return Criar(mouse, perfil, formatoAtual);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal void Guardar(string pasta, bool historico = false)
    {
        string arquivo = historico
            ? Path.Combine(pasta, "antes-de-aplicar", "macros", $"M999-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}.json")
            : Path.Combine(pasta, "macros-enviadas.json");
        var bytes = historico || eventos == null ? Store.Export(fonte) : Store.ExportarBanco(fonte);
        Store.AtomicText(arquivo, Encoding.UTF8.GetString(bytes));
    }

    internal Profile Associar(Profile local)
    {
        var perfil = leitura.Carregar(local);
        foreach (var seq in fonte.Macros)
        {
            var existente = perfil.Macros.Find(m => m.Name == seq.Name && m.MesmosEventos(seq));
            if (existente == null)
            {
                existente = new Sequence
                {
                    Name = Store.Unique(seq.Name, perfil.Macros.Select(m => m.Name)),
                    DelayAfter = seq.DelayAfter, Steps = [..seq.Steps]
                };
                perfil.Macros.Add(existente);
            }
            for (int i = 0; i < 5; i++)
                if (fonte.Keys[i] is { Type: Mode.Macro } b && b.Value == seq.Name)
                    perfil.Keys[i] = b with { Value = existente.Name };
        }
        Store.Validate(perfil);
        return perfil;
    }
}

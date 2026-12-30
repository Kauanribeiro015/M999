namespace M999;

// A aba Macros do aplicativo original usa a mesma lista ao trocar de perfil.
// Só itens criados neste editor participam da biblioteca. Macros mais antigas
// e perfis importados continuam independentes, mesmo que tenham o mesmo nome.
public sealed partial class Settings
{
    internal IEnumerable<Sequence> Biblioteca => Profiles.SelectMany(p => p.Macros)
        .Where(m => m.Shared).Distinct();

    internal void ReligarBiblioteca()
    {
        var grupos = Biblioteca.GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var grupo in grupos)
        {
            var primeira = grupo.First();
            if (grupo.Any(m => m.Name != primeira.Name || !m.MesmosEventos(primeira)))
            {
                // Um arquivo modificado por fora não pode substituir o conteúdo dos outros.
                foreach (var m in grupo) m.Shared = false;
                continue;
            }
            foreach (Profile p in Profiles)
            {
                int i = p.Macros.FindIndex(m => m.Shared && m.Name == primeira.Name);
                if (i >= 0) p.Macros[i] = primeira;
            }
        }
    }

    internal void IncluirBiblioteca(Profile destino)
    {
        foreach (var seq in Biblioteca.ToArray())
        {
            int i = destino.Macros.FindIndex(m => string.Equals(m.Name, seq.Name, StringComparison.OrdinalIgnoreCase));
            if (i < 0 && destino.Macros.Count < Store.MaxMacros) destino.Macros.Add(seq);
            else if (i >= 0 && destino.Macros[i].Shared && destino.Macros[i].MesmosEventos(seq))
                destino.Macros[i] = seq;
        }
    }

    internal void AdicionarCompartilhada(Sequence nova)
    {
        nova.Name = Store.Title(nova.Name, Profiles.SelectMany(p => p.Macros).Select(m => m.Name));
        if (Profiles.Any(p => p.Macros.Count >= Store.MaxMacros))
            throw new InvalidDataException("Um perfil já atingiu o limite de 40 macros.");
        Store.Validate(nova);
        nova.Shared = true;
        foreach (var perfil in Profiles) perfil.Macros.Add(nova);
    }

    internal void Renomear(Sequence macro, string nome)
    {
        if (!macro.Shared) { Selected.RenameMacro(macro, nome); return; }
        var novo = Store.Title(nome, Profiles.SelectMany(p => p.Macros).Where(m => m != macro).Select(m => m.Name));
        foreach (var perfil in Profiles.Where(p => p.Macros.Contains(macro)))
            for (int i = 0; i < perfil.Keys.Length; i++)
                if (perfil.Keys[i] is { Type: Mode.Macro } vinculo && vinculo.Value == macro.Name)
                    perfil.Keys[i] = vinculo with { Value = novo };
        macro.Name = novo;
    }

    internal void Remover(Sequence macro)
    {
        foreach (var perfil in Profiles.Where(p => p.Macros.Contains(macro)))
            perfil.RemoveMacro(macro);
    }
}

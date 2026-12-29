namespace M999;

internal sealed record Aplicacao(PerfilMouse Anterior, Profile Destino, Parte Partes, string Pasta,
    int? Botoes = null, bool ConfirmarBanco = false, BancoEnviado? BancoAnterior = null,
    BancoEnviado? RevalidarCopia = null);

// O mesmo índice pode apontar para sequências diferentes em dois perfis.
// A revisão descreve o que será enviado e ainda não autoriza a gravação.
internal sealed record RevisaoMacros(Aplicacao Pedido, bool Gravar, bool SubstituirBanco, bool ComMacros);

// Iniciar a sessão apenas lê o mouse. A seleção explícita usa o perfil
// inteiro. Depois disso, cada edição volta a enviar só o controle alterado.
internal sealed class EdicoesMouse(Profile perfil, PerfilMouse leitura, bool incluirMacros, BancoEnviado? banco)
{
    // Só as filas da mesma sessão compartilham as aprovações. Um perfil
    // importado ou duplicado é outro objeto, mesmo com nome e ações iguais.
    sealed class Autorizacoes
    {
        internal readonly System.Runtime.CompilerServices.ConditionalWeakTable<Profile, BancoEnviado> Perfis = new();
        internal BancoEnviado? UltimoEnvio;
    }
    Autorizacoes? aprovadas;
    internal EdicoesMouse TrocarPerfil(Profile proximo)
    {
        // O banco vem da última gravação conferida ou de "Usar cópia local"
        // após autorização explícita. Nunca memorizar uma edição ainda na fila.
        if (Macros && Banco != null)
        {
            aprovadas ??= new();
            aprovadas.Perfis.AddOrUpdate(Perfil, Banco);
            aprovadas.UltimoEnvio = Banco;
        }
        return new(proximo, Leitura, false, null) { aprovadas = this.aprovadas };
    }

    internal Profile Perfil { get; } = perfil;
    internal PerfilMouse Leitura { get; private set; } = leitura;
    internal BancoEnviado? Banco { get; private set; } = banco;
    internal bool Macros { get; private set; } = incluirMacros;
    internal bool Pendente => destino != null;
    internal bool PerfilCompleto { get; private set; }
    internal int Locais { get; private set; }
    Profile? destino;
    Action<Profile>? ajustes;
    Parte grupos;
    int botoes;

    // Uma autorização no disquete não pode liberar uma edição anterior nem
    // substituir vínculos que exigem reconhecer a cópia local em separado.
    internal bool AutorizarPrimeiraMacro()
    {
        if (Pendente || Leitura.TemMacros || Macros) return false;
        Macros = true;
        return true;
    }

    internal RevisaoMacros? RevisarMacros(string pasta) => RevisarMacros(pasta, Banco);

    internal RevisaoMacros? RetomarMacros(string pasta)
    {
        if (Macros || Pendente || Locais == 0 || aprovadas?.UltimoEnvio is not { } ultima ||
            !aprovadas.Perfis.TryGetValue(Perfil, out var autorizada) ||
            !autorizada.Autoriza(Perfil, Locais & Leitura.BotoesComMacro) || !ultima.ContinuaSalvo(pasta))
            return null;

        // A troca usa a mesma validação de todos os vínculos da revisão manual.
        // Um banco desconhecido ou alterado continua pendente para o usuário.
        var revisao = RevisarMacros(pasta, Leitura.TemMacros ? ultima : null);
        if (revisao is not { ComMacros: true }) return null;
        return revisao with { Pedido = revisao.Pedido with { RevalidarCopia = ultima } };
    }

    RevisaoMacros? RevisarMacros(string pasta, BancoEnviado? reconhecida)
    {
        if (Pendente || Locais == 0) return null;
        int marcados = 0;
        for (int i = 0; i < 5; i++)
            if ((Locais & (1 << i)) != 0 && (Perfil.Keys[i].Type == Mode.Macro || Leitura.VinculoMacro(i)))
                marcados |= 1 << i;
        if (marcados == 0) return null;

        // Nunca desvincular uma macro desconhecida ou enviar outra edição local
        // apenas porque os eventos dos cinco botões dividem o mesmo banco.
        var copia = reconhecida ?? BancoEnviado.Buscar(pasta, Leitura);
        if (Leitura.TemMacros && (copia == null || !copia.MesmosVinculos(Leitura) ||
            (marcados & Leitura.BotoesComMacro) != Leitura.BotoesComMacro))
            throw new InvalidDataException("Macros protegidas. Não há uma cópia reconhecível de todos os vínculos do mouse.");
        var proposta = Store.Copy(Perfil);
        var plano = Leitura.Planejar(proposta, Parte.Botoes, marcados, copia);
        var pedido = new Aplicacao(Leitura, proposta, Parte.Botoes, pasta, marcados, BancoAnterior: copia);
        return new(pedido, plano.Banco != null || !plano.Depois.Igual(Leitura), plano.Banco != null,
            plano.Depois.TemMacros);
    }

    internal bool RevisaoAtual(Aplicacao pedido)
    {
        if (Pendente || pedido.Anterior != Leitura ||
            !Store.Export(Perfil).AsSpan().SequenceEqual(Store.Export(pedido.Destino))) return false;
        // Outra instância pode ter trocado a cópia enquanto o diálogo estava aberto.
        return pedido.BancoAnterior == null ||
            pedido.BancoAnterior.MesmaCopia(Banco ?? BancoEnviado.Buscar(pedido.Pasta, Leitura));
    }

    internal void SelecionarPerfil()
    {
        PerfilCompleto = true;
        grupos = Parte.Dpi | Parte.Taxa | Parte.Desempenho | Parte.Botoes;
        botoes = PerfilMouse.TodosBotoes;
        ajustes = null;
        destino = Store.Copy(Perfil);
    }

    internal void Editar(Parte partes, int selecao = 0, Action<Profile>? ajuste = null)
    {
        if (partes == Parte.Nenhuma) return;
        if (partes.HasFlag(Parte.Botoes) && selecao == 0) return;
        if ((partes & (Parte.Dpi | Parte.Desempenho)) != 0 && ajuste == null)
            throw new ArgumentException("Informe o controle alterado.", nameof(ajuste));
        grupos |= partes;
        botoes |= selecao;
        // Uma edição dentro dos 650 ms já está na nova cópia completa.
        if (!PerfilCompleto) ajustes += ajuste;
        destino = Store.Copy(Perfil);
    }

    internal Aplicacao? Preparar(string pasta)
    {
        if (destino == null) return null;
        var p = destino;
        var itens = grupos;
        var aplicar = ajustes;
        int selecao = botoes;
        destino = null;
        PerfilCompleto = false;
        ajustes = null;
        grupos = Parte.Nenhuma;
        botoes = 0;
        var antes = Leitura;
        // A tabela do perfil selecionado pode divergir do mouse. Reproduza
        // apenas os controles editados sobre a última leitura já conferida.
        if (aplicar != null)
        {
            var alvo = antes.Carregar(new Profile());
            aplicar(alvo);
            alvo.Rate = p.Rate;
            alvo.Keys = p.Keys;
            alvo.Macros = p.Macros;
            p = alvo;
        }
        var partes = itens & antes.Diferencas(p) & ~Parte.Botoes;
        int marcar = 0;
        bool trocarBanco = false;
        for (int i = 0; i < 5; i++)
        {
            int bit = 1 << i;
            if ((selecao & bit) == 0) continue;
            Locais &= ~bit;
            var novo = p.Keys[i];
            if (!antes.Diferente(i, novo)) continue;
            bool macro = novo.Type == Mode.Macro || antes.VinculoMacro(i);
            if ((macro && (!Macros || (antes.TemMacros && Banco == null))) ||
                (antes.Botao(i).Type == Mode.Preserved && !antes.VinculoMacro(i)) ||
                (novo.Type != Mode.Macro && !ComandosMouse.Suporta(novo)))
            {
                Locais |= bit;
                continue;
            }
            trocarBanco |= macro;
            marcar |= bit;
        }
        if (trocarBanco) marcar |= antes.BotoesComMacro;
        if (marcar != 0) partes |= Parte.Botoes;
        if (partes == Parte.Nenhuma) return null;
        try
        {
            var plano = antes.Planejar(p, partes, marcar, Banco);
            if (plano.Banco == null && plano.Depois.Igual(antes)) return null;
            return new(antes, p, partes, pasta, marcar, trocarBanco && Macros, Banco);
        }
        catch (InvalidDataException)
        {
            Locais |= marcar;
            throw;
        }
    }

    internal void Concluir(Aplicacao pedido, PerfilMouse resultado)
    {
        Leitura = resultado;
        Locais &= ~(pedido.Botoes ?? 0);
        if (!resultado.TemMacros)
        {
            if (pedido.Anterior.TemMacros && aprovadas != null)
            {
                aprovadas.Perfis.Remove(Perfil);
                if (Banco != null) aprovadas.UltimoEnvio = Banco;
            }
            Banco = null;
        }
        else if (pedido.ConfirmarBanco)
        {
            Banco = BancoEnviado.Criar(resultado, pedido.Destino);
            Banco.Guardar(pedido.Pasta);
            Macros = true;
        }
    }
}

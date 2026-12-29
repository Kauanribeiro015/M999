namespace M999;

internal sealed record Aplicacao(PerfilMouse Anterior, Profile Destino, Parte Partes, string Pasta,
    int? Botoes = null, bool ConfirmarBanco = false, BancoEnviado? BancoAnterior = null);

// Iniciar a sessão apenas lê o mouse. A seleção explícita usa o perfil
// inteiro. Depois disso, cada edição volta a enviar só o controle alterado.
internal sealed class EdicoesMouse(Profile perfil, PerfilMouse leitura, bool incluirMacros, BancoEnviado? banco)
{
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
            Locais |= selecao;
            throw;
        }
    }

    internal void Concluir(Aplicacao pedido, PerfilMouse resultado)
    {
        Leitura = resultado;
        if (!resultado.TemMacros) Banco = null;
        else if (pedido.ConfirmarBanco)
        {
            Banco = BancoEnviado.Criar(resultado, pedido.Destino);
            Banco.Guardar(pedido.Pasta);
        }
    }
}

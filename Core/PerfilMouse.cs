using System.Buffers.Binary;

namespace M999;

[Flags]
internal enum Parte { Nenhuma = 0, Dpi = 1, Taxa = 2, Desempenho = 4, Botoes = 8 }

// Uma leitura inclui campos que a interface não edita. A gravação parte da
// imagem recebida nessa conexão, nunca de uma tabela de valores padrão.
internal sealed class PerfilMouse
{
    internal const int Tamanho = 87, Tabela = 42 * 3;
    internal static readonly byte[] Fabrica = [0x10,1,0, 0x10,4,0, 0x10,2,0, 0x10,8,0, 0x10,16,0, 0x13,3,0];
    private static readonly int[] Posicao = [0, 6, 3, 12, 9]; // ordem da arte e da memória diferem
    private static readonly int[] Hertz = [125, 250, 500, 1000];
    private static readonly byte[] Luz = [1, 0, 4];
    private readonly byte[] dados, tabela;
    internal ReadOnlySpan<byte> Dados => dados;
    internal ReadOnlySpan<byte> Teclas => tabela;
    internal bool BotoesConhecidos => Posicao.All(i => ComandosMouse.Decodificar(tabela.AsSpan(i, 3)) != null);

    internal const int TodosBotoes = 0b11111;
    internal bool TemMacros => Enumerable.Range(0, Tabela / 3).Any(i => tabela[i * 3] is 0x70 or 0x71);
    internal bool VinculoMacro(int i) => tabela[Posicao[i]] is 0x70 or 0x71;
    internal int BotoesComMacro => Enumerable.Range(0, 5).Where(VinculoMacro).Sum(i => 1 << i);

    internal Binding Botao(int i)
    {
        var tripla = tabela.AsSpan(Posicao[i], 3);
        return ComandosMouse.Decodificar(tripla) ?? new Binding(Mode.Preserved, Convert.ToHexString(tripla));
    }

    internal bool Diferente(int i, Binding destino)
    {
        if (ComandosMouse.Suporta(destino))
            return !tabela.AsSpan(Posicao[i], 3).SequenceEqual(ComandosMouse.Codificar(destino));
        return Botao(i) != destino;
    }

    internal PerfilMouse(byte[] perfil, byte[] teclas)
    {
        if (perfil.Length != Tamanho || teclas.Length != Tabela || perfil[0] != 0 ||
            perfil[11] >= Hertz.Length || perfil[12] >= 5 || perfil[81] >= Profile.DebounceOptions.Length ||
            perfil[1] != perfil[86] || !Luz.Contains(perfil[1]))
            throw new InvalidDataException("O formato do perfil não corresponde ao M999 compatível.");
        dados = [.. perfil];
        tabela = [.. teclas];
        _ = Carregar(new Profile());
    }

    internal Profile Carregar(Profile local)
    {
        var p = Store.Copy(local);
        p.Rate = Hertz[dados[11]];
        p.Active = dados[12];
        for (int i = 0; i < 5; i++)
        {
            int n = 14 + 9 * i;
            if (dados[n] > 1 || dados[n + 1] != 0)
                throw new InvalidDataException("O perfil usa níveis ou eixos de DPI ainda incompatíveis.");
            p.Enabled[i] = dados[n] == 1;
            // No sensor 0070 o valor do eixo compartilhado tem deslocamento de 10.
            int sensor = BinaryPrimitives.ReadUInt16LittleEndian(dados.AsSpan(n + 2));
            if (sensor > Profile.MaxDpi) throw new InvalidDataException("DPI inválido na memória do sensor.");
            p.Dpi[i] = Math.Min(Profile.MaxDpi, Profile.DpiEfetivo(sensor + 10));
        }
        for (int i = 0; i < 4; i++) p.Sleep[i] = dados[77 + i];
        p.Debounce = Profile.DebounceOptions[dados[81]];
        p.Led = Profile.Lights[Array.IndexOf(Luz, dados[1])];
        for (int i = 0; i < 5; i++) p.Keys[i] = Botao(i);
        Store.Validate(p);
        return p;
    }

    internal bool Igual(PerfilMouse outro) => Dados.SequenceEqual(outro.Dados) && Teclas.SequenceEqual(outro.Teclas);

    internal Parte Diferencas(Profile destino)
    {
        var atual = Carregar(new Profile());
        Parte partes = Parte.Nenhuma;
        if (!atual.Dpi.SequenceEqual(destino.Dpi.Select(Profile.DpiEfetivo)) || atual.Active != destino.Active ||
            !atual.Enabled.SequenceEqual(destino.Enabled)) partes |= Parte.Dpi;
        if (atual.Rate != destino.Rate) partes |= Parte.Taxa;
        if (!atual.Sleep.SequenceEqual(destino.Sleep) || atual.Debounce != destino.Debounce ||
            atual.Led != destino.Led) partes |= Parte.Desempenho;
        if (Enumerable.Range(0, 5).Any(i => Diferente(i, destino.Keys[i]))) partes |= Parte.Botoes;
        return partes;
    }

    internal PerfilMouse Alterar(Profile p, Parte partes, int? botoes = null) => Planejar(p, partes, botoes).Depois;

    internal (PerfilMouse Depois, byte[]? Banco) Planejar(Profile p, Parte partes, int? botoes, BancoEnviado? anteriorBanco = null)
    {
        var macros = new MacrosMouse();
        if (botoes is < 0 or > TodosBotoes ||
            (botoes.HasValue && partes.HasFlag(Parte.Botoes) != (botoes.Value != 0)))
            throw new InvalidDataException("Seleção de botões inválida.");
        Store.Validate(p);
        if ((partes & ~(Parte.Dpi | Parte.Taxa | Parte.Desempenho | Parte.Botoes)) != 0)
            throw new InvalidDataException("Grupo desconhecido.");
        byte[] novo = [.. dados], teclas = [.. tabela];
        if (partes.HasFlag(Parte.Dpi))
        {
            var anterior = Carregar(new Profile());
            novo[12] = (byte)p.Active;
            for (int i = 0; i < 5; i++)
            {
                int n = 14 + 9 * i;
                novo[n] = (byte)(p.Enabled[i] ? 1 : 0);
                // Preservar inclusive um valor bruto que o driver arredonda na tela.
                int valor = Profile.DpiEfetivo(p.Dpi[i]);
                if (valor != anterior.Dpi[i])
                    BinaryPrimitives.WriteUInt16LittleEndian(novo.AsSpan(n + 2), checked((ushort)(valor - 10)));
            }
        }
        if (partes.HasFlag(Parte.Taxa))
            novo[11] = (byte)Array.IndexOf(Hertz, p.Rate);
        if (partes.HasFlag(Parte.Desempenho))
        {
            if (p.Sleep[0] > 15 || p.Sleep[2] > 15)
                throw new InvalidDataException("O primeiro tempo de suspensão vai até 15 minutos.");
            for (int i = 0; i < 4; i++) novo[77 + i] = (byte)p.Sleep[i];
            novo[81] = (byte)Array.IndexOf(Profile.DebounceOptions, p.Debounce);
            novo[1] = novo[86] = Luz[Array.IndexOf(Profile.Lights, p.Led)];
        }
        if (partes.HasFlag(Parte.Botoes))
        {
            int mascara = botoes ?? TodosBotoes;
            foreach (int i in new[] { 0, 2, 1, 4, 3 })
            {
                if ((mascara & (1 << i)) == 0) continue;
                var funcao = p.Keys[i];
                if (Botao(i).Type == Mode.Preserved && !(botoes.HasValue && VinculoMacro(i)))
                    throw new InvalidDataException("Função desconhecida protegida. Marque outro botão.");
                if (funcao.Type == Mode.Macro)
                {
                    // O banco é compartilhado pelas 42 posições, inclusive as não desenhadas.
                    if (TemMacros && (anteriorBanco == null || !anteriorBanco.MesmosVinculos(this)
                        || !botoes.HasValue || (mascara & BotoesComMacro) != BotoesComMacro))
                        throw new InvalidDataException("O banco tem vínculos protegidos. Confira a cópia das macros.");
                    if (Enumerable.Range(0, 5).Any(j => !VinculoMacro(j) && Botao(j).Type == Mode.Preserved))
                        throw new InvalidDataException("O mouse tem uma função desconhecida. Banco de macros protegido.");
                    macros.Vincular(p, funcao).CopyTo(teclas, Posicao[i]);
                }
                else
                    ComandosMouse.Codificar(funcao).CopyTo(teclas, Posicao[i]);
            }
            if (!Posicao.Any(pos => ComandosMouse.Decodificar(teclas.AsSpan(pos, 3)) == new Binding(Mode.Mouse, "LB")))
                throw new InvalidDataException("Mantenha o clique esquerdo em pelo menos um botão.");
        }
        var banco = macros.Montar();
        if (anteriorBanco != null && anteriorBanco.MesmosVinculos(this) && anteriorBanco.MesmoConteudo(banco))
            banco = null;
        return (new PerfilMouse(novo, teclas), banco);
    }

    internal void SalvarCopia(string pasta)
    {
        string nome = $"M999-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}.json";
        string caminho = Path.Combine(pasta, "antes-de-aplicar", nome);
        // Preservar também os bytes que o perfil editável não conhece.
        var bruto = System.Text.Json.JsonSerializer.Serialize(new
        {
            Modelo = "M999-0104", Dados = Convert.ToHexString(dados), Botoes = Convert.ToHexString(tabela)
        });
        Store.AtomicText(Path.Combine(pasta, "antes-de-aplicar", "bytes", nome), bruto);
        // JSON de perfil comum, importável pelo botão da lateral.
        Store.AtomicText(caminho, System.Text.Encoding.UTF8.GetString(Store.Export(Carregar(new Profile { Name = "M999 backup" }))));
    }
}

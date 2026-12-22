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
            p.Dpi[i] = BinaryPrimitives.ReadUInt16LittleEndian(dados.AsSpan(n + 2)) + 10;
        }
        for (int i = 0; i < 4; i++) p.Sleep[i] = dados[77 + i];
        p.Debounce = Profile.DebounceOptions[dados[81]];
        p.Led = Profile.Lights[Array.IndexOf(Luz, dados[1])];
        if (BotoesConhecidos)
            for (int i = 0; i < 5; i++)
                p.Keys[i] = ComandosMouse.Decodificar(tabela.AsSpan(Posicao[i], 3))!;
        Store.Validate(p);
        return p;
    }

    internal bool Igual(PerfilMouse outro) => Dados.SequenceEqual(outro.Dados) && Teclas.SequenceEqual(outro.Teclas);

    internal Parte Diferencas(Profile destino)
    {
        var atual = Carregar(new Profile());
        Parte partes = Parte.Nenhuma;
        if (!atual.Dpi.SequenceEqual(destino.Dpi) || atual.Active != destino.Active ||
            !atual.Enabled.SequenceEqual(destino.Enabled)) partes |= Parte.Dpi;
        if (atual.Rate != destino.Rate) partes |= Parte.Taxa;
        if (!atual.Sleep.SequenceEqual(destino.Sleep) || atual.Debounce != destino.Debounce ||
            atual.Led != destino.Led) partes |= Parte.Desempenho;
        if (BotoesConhecidos && !atual.Keys.SequenceEqual(destino.Keys)) partes |= Parte.Botoes;
        return partes;
    }

    internal PerfilMouse Alterar(Profile p, Parte partes)
    {
        Store.Validate(p);
        if ((partes & ~(Parte.Dpi | Parte.Taxa | Parte.Desempenho | Parte.Botoes)) != 0)
            throw new InvalidDataException("Grupo desconhecido.");
        byte[] novo = [.. dados], teclas = [.. tabela];
        if (partes.HasFlag(Parte.Dpi))
        {
            novo[12] = (byte)p.Active;
            for (int i = 0; i < 5; i++)
            {
                int n = 14 + 9 * i;
                novo[n] = (byte)(p.Enabled[i] ? 1 : 0);
                // Podemos exibir valores acima do limite de escrita sem reconfigurar o sensor.
                if (p.Dpi[i] > Profile.MaxDpiGravavel &&
                    p.Dpi[i] != BinaryPrimitives.ReadUInt16LittleEndian(dados.AsSpan(n + 2)) + 10)
                    throw new InvalidDataException($"Acima de {Profile.MaxDpiGravavel} DPI, o ajuste fica no perfil local.");
                if (p.Dpi[i] > 30000 && p.Dpi[i] % 2 != 0)
                    throw new InvalidDataException("Acima de 30000 DPI, escolha um número par.");
                BinaryPrimitives.WriteUInt16LittleEndian(novo.AsSpan(n + 2), (ushort)(p.Dpi[i] - 10));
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
            if (!BotoesConhecidos)
                throw new InvalidDataException("O mouse contém funções de botão que o aplicativo ainda não reconhece.");
            if (!p.Keys.Contains(new Binding(Mode.Mouse, "LB")))
                throw new InvalidDataException("Mantenha o clique esquerdo em pelo menos um botão.");
            for (int i = 0; i < 5; i++)
                ComandosMouse.Codificar(p.Keys[i]).CopyTo(teclas, Posicao[i]);
        }
        return new(novo, teclas);
    }

    internal void SalvarCopia(string pasta)
    {
        string nome = $"M999-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}.json";
        string caminho = Path.Combine(pasta, "antes-de-aplicar", nome);
        // JSON de perfil comum, importável pelo botão da lateral.
        Store.AtomicText(caminho, System.Text.Encoding.UTF8.GetString(Store.Export(Carregar(new Profile { Name = "M999 backup" }))));
    }
}

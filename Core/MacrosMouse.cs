using System.Buffers.Binary;

namespace M999;

// M999 0104. Apenas sequências atribuídas entram no banco.
// Dois botões podem compartilhar um índice e ter modos diferentes.
internal sealed class MacrosMouse
{
    internal const int Capacidade = 24 * 128, MaxEventos = 60;
    readonly List<(string Nome, byte[] Eventos, bool Depois)> itens = [];

    internal byte[] Vincular(Profile perfil, Binding comando)
    {
        if (comando.Type != Mode.Macro || !Enum.IsDefined(comando.Release))
            throw new InvalidDataException("Tipo de macro inválido.");
        int indice = itens.FindIndex(i => i.Nome == comando.Value);
        if (indice < 0)
        {
            var macro = perfil.Macros.SingleOrDefault(m => m.Name == comando.Value)
                ?? throw new InvalidDataException("A macro atribuída não existe.");
            indice = itens.Count;
            itens.Add((macro.Name, CodificarEventos(macro), macro.DelayAfter));
        }
        if (comando.Release == ReleaseMode.Counted)
        {
            if (comando.Count is < 1 or > 255) throw new InvalidDataException("Repetições de 1 a 255.");
            return [0x71, checked((byte)indice), (byte)comando.Count];
        }
        return [0x70, checked((byte)indice), (byte)comando.Release];
    }

    internal byte[]? Montar()
    {
        if (itens.Count == 0) return null;
        int tamanho = 16 + itens.Sum(i => 6 + i.Eventos.Length);
        if (tamanho > Capacidade)
            throw new InvalidDataException("As macros não cabem na memória do M999.");
        var banco = new byte[tamanho];
        void Numero(int pos, int valor) =>
            BinaryPrimitives.WriteUInt16LittleEndian(banco.AsSpan(pos), checked((ushort)valor));
        Numero(0, 0x55aa);
        Numero(2, tamanho);
        Numero(4, itens.Count);
        int inicio = 16 + 2 * itens.Count;
        for (int i = 0; i < itens.Count; i++)
        {
            Numero(16 + i * 2, inicio);
            byte[] eventos = itens[i].Eventos;
            Numero(inicio, eventos.Length / 4);
            // O M999 espera depois da ação. Só os arquivos antigos precisam
            // do deslocamento circular que conserva a pausa entre repetições.
            var destino = banco.AsSpan(inicio + 4, eventos.Length);
            eventos.CopyTo(destino);
            for (int pos = 0; !itens[i].Depois && pos < eventos.Length; pos += 4)
            {
                int proxima = (pos + 4) % eventos.Length;
                eventos.AsSpan(proxima, 2).CopyTo(destino[pos..]);
            }
            inicio += 4 + eventos.Length;
        }
        return banco;
    }

    static (int Tipo, int Valor) Botao(string nome)
    {
        int mouse = nome switch { "LB" => 1, "RB" => 2, "MB" => 4, "Backward" => 8, "Forward" => 16, _ => 0 };
        if (mouse != 0) return (1, mouse);
        int modificador = nome switch
        {
            "LeftCtrl" or "LeftControl" => 1, "LeftShift" => 2, "LeftAlt" => 4, "LWin" => 8,
            "RightCtrl" or "RightControl" => 16, "RightShift" => 32, "RightAlt" => 64, "RWin" => 128, _ => 0
        };
        if (modificador != 0) return (9, modificador);
        if (ComandosMouse.Tecla(nome, out int uso)) return (10, uso);
        throw new InvalidDataException($"Tecla sem código de macro no M999 • {nome}");
    }

    internal static string NomeBotao(int tipo, int valor)
    {
        string? nome = tipo switch
        {
            1 => valor switch { 1 => "LB", 2 => "RB", 4 => "MB", 8 => "Backward", 16 => "Forward", _ => null },
            9 => valor switch
            {
                1 => "LeftCtrl", 2 => "LeftShift", 4 => "LeftAlt", 8 => "LWin",
                16 => "RightCtrl", 32 => "RightShift", 64 => "RightAlt", 128 => "RWin", _ => null
            },
            10 => ComandosMouse.NomeTecla(valor),
            _ => null
        };
        return nome ?? throw new InvalidDataException("Evento do Windows sem equivalente no M999.");
    }

    internal static byte[] CodificarEventos(Sequence macro)
    {
        Store.Validate(macro);
        List<byte> saida = [];
        HashSet<(int, int)> pressionadas = [];
        int espera = 0;
        void Emitir(int tipo, int valor, bool pressionar)
        {
            if (espera > ushort.MaxValue) throw new InvalidDataException("Uma espera excede 65535 ms.");
            if (saida.Count >= 4 * MaxEventos)
                throw new InvalidDataException($"Máximo de {MaxEventos} eventos por macro no mouse.");
            saida.Add((byte)espera);
            saida.Add((byte)(espera >> 8));
            saida.Add((byte)(tipo | (pressionar ? 0x80 : 0)));
            saida.Add(checked((byte)valor));
            espera = 0;
        }

        foreach (var passo in macro.Steps)
        {
            if (macro.DelayAfter && passo.Event == Stroke.Wait)
            {
                if (saida.Count == 0) throw new InvalidDataException("Insira a primeira pausa após uma ação.");
                int pos = saida.Count - 4;
                int total = saida[pos] + 256 * saida[pos + 1] + passo.Delay;
                if (total > ushort.MaxValue) throw new InvalidDataException("Uma espera excede 65535 ms.");
                saida[pos] = (byte)total;
                saida[pos + 1] = (byte)(total >> 8);
                continue;
            }
            bool clique = macro.DelayAfter && passo.Event == Stroke.Click;
            espera += clique ? 0 : passo.Delay;
            if (passo.Event == Stroke.Wait) continue;
            if (passo.Event is >= Stroke.MoveLeft and <= Stroke.MoveDown)
            {
                int eixo = passo.Event is Stroke.MoveLeft or Stroke.MoveRight ? 4 : 5;
                Emitir(eixo, int.Parse(passo.Key), passo.Event is Stroke.MoveLeft or Stroke.MoveUp);
                continue;
            }
            var tecla = Botao(passo.Key);
            if (passo.Event is Stroke.Down or Stroke.Click)
            {
                if (!pressionadas.Add(tecla)) throw new InvalidDataException("A macro pressiona duas vezes sem soltar.");
                Emitir(tecla.Tipo, tecla.Valor, true);
            }
            if (passo.Event is Stroke.Up or Stroke.Click)
            {
                if (!pressionadas.Remove(tecla)) throw new InvalidDataException("A macro solta um botão sem pressionar.");
                if (clique) espera = passo.Delay;
                Emitir(tecla.Tipo, tecla.Valor, false);
            }
        }
        if (pressionadas.Count != 0) throw new InvalidDataException("A macro termina com uma tecla ou botão preso.");
        if (saida.Count == 0 || espera > 0) throw new InvalidDataException("Termine a macro com uma ação, sem espera avulsa.");
        return [.. saida];
    }
}

namespace M999;
// Lemos o mapa de dados que o kernel já tem. Ele não contém os eventos do mouse.
// https://docs.kernel.org/hid/hidintro.html
public sealed record FormatoHid(int Id, string Tipo, int BytesComId);
public sealed record MapaHid(List<string> Usos, List<FormatoHid> Relatorios, bool Completo);
public static class DescritorHid
{
    // Campos globais do descritor. Push e Pop preservam todos juntos.
    private record struct Globais(uint Pagina, uint Bits, uint Quantidade, int Id);
    public static MapaHid Analisar(byte[] dados)
    {
        var usos = new SortedSet<string>(StringComparer.Ordinal);
        var campos = new Dictionary<(int Id, string Tipo), long>();
        var pilha = new Stack<Globais>();
        var g = new Globais();
        string? uso = null;
        int pos = 0, nivel = 0;
        bool completo = dados.Length > 0;
        while (pos < dados.Length)
        {
            byte prefixo = dados[pos++];
            if (prefixo == 0xfe)
            {
                if (pos + 2 > dados.Length)
                {
                    completo = false;
                    break;
                }

                int n = dados[pos];
                pos += 2 + n;
                if (pos > dados.Length)
                    completo = false;
                continue;
            }

            int tamanho = prefixo & 3;
            if (tamanho == 3)
                tamanho = 4;
            if (pos + tamanho > dados.Length)
            {
                completo = false;
                break;
            }

            uint valor = 0;
            for (int i = 0; i < tamanho; i++)
                valor |= (uint)dados[pos++] << (i * 8);
            int item = prefixo & 0xfc;
            switch (item)
            {
                case 0x04:
                    g.Pagina = valor & 0xffff;
                    break;
                case 0x74:
                    g.Bits = valor;
                    break;
                case 0x94:
                    g.Quantidade = valor;
                    break;
                case 0x84:
                    if (valor is 0 or > 255)
                        completo = false;
                    else
                        g.Id = (int)valor;
                    break;
                case 0xa4:
                    pilha.Push(g);
                    break;
                case 0xb4:
                    if (!pilha.TryPop(out g))
                        completo = false;
                    break;
                case 0x08 when uso == null:
                    uint pagina = tamanho == 4 ? valor >> 16 : g.Pagina;
                    uso = $"{pagina:x4}:{valor & 0xffff:x4}";
                    break;
                case 0xa0:
                    if (valor == 1 && uso != null)
                        usos.Add(uso);
                    nivel++;
                    break;
                case 0xc0:
                    if (--nivel < 0)
                        completo = false;
                    break;
                case 0x80:
                case 0x90:
                case 0xb0:
                    // Inclui padding. Soma os bits antes de arredondar para bytes.
                    string tipo = item switch
                    {
                        0x80 => "Input",
                        0x90 => "Output",
                        _ => "Feature"
                    };
                    var chave = (g.Id, tipo);
                    ulong bits = (ulong)g.Bits * g.Quantidade;
                    if (bits is 0 or > 8388608)
                    {
                        completo = false;
                        break;
                    }

                    long total = campos.GetValueOrDefault(chave) + (long)bits;
                    if (total > 8388608)
                    {
                        completo = false;
                        break;
                    }

                    campos[chave] = total;
                    break;
            }

            if ((prefixo & 0x0c) == 0)
                uso = null;
        }

        completo &= nivel == 0 && pilha.Count == 0;
        if (campos.Keys.Any(k => k.Id == 0) && campos.Keys.Any(k => k.Id != 0))
            completo = false;
        var formatos = new List<FormatoHid>();
        if (completo)
            foreach (var campo in campos.OrderBy(k => k.Key.Id).ThenBy(k => k.Key.Tipo, StringComparer.Ordinal))
                formatos.Add(new(campo.Key.Id, campo.Key.Tipo, (int)((campo.Value + 7) / 8) + (campo.Key.Id == 0 ? 0 : 1)));
        return new(usos.ToList(), formatos, completo);
    }
}

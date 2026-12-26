using System.Text.RegularExpressions;

namespace M999;
// O kernel já disponibiliza esses dados. Nenhuma chamada abre os nós de /dev.
public static class LeitorUsb
{
    public const string RaizLinux = "/sys/bus/usb/devices";
    // Os testes passam uma pasta temporária no lugar da árvore real do Linux.
    public static List<DispositivoUsb> Listar(string raiz = RaizLinux, Func<string, PermissaoHid>? acesso = null)
    {
        if (!Directory.Exists(raiz))
            throw new DirectoryNotFoundException("A lista USB do Linux está indisponível. Abra a prévia na sessão local.");
        acesso ??= HidLinux.Permissoes;
        var resultado = new List<DispositivoUsb>();
        foreach (string pasta in Directory.GetDirectories(raiz).Order(StringComparer.Ordinal))
        {
            string porta = Path.GetFileName(pasta);
            // Exemplo de porta em um hub USB: 1-2.3. A entrada 1-2.3:1.0 é uma interface.
            if (!Regex.IsMatch(porta, @"^\d+-\d+(\.\d+)*$"))
                continue;
            string vid = Texto(pasta, "idVendor");
            string pid = Texto(pasta, "idProduct");
            string codigo = $"{vid}:{pid}".ToLowerInvariant();
            if (!Identificacao.FormatoValido(codigo))
                continue;
            if (Texto(pasta, "bDeviceClass") == "09") // hub
                continue;
            // A filtragem ocorre antes de consultar descritores, bateria ou permissões.
            string produto = Texto(pasta, "product");
            if (!Identificacao.Candidato(codigo, produto))
                continue;
            string fabricante = Texto(pasta, "manufacturer");
            int.TryParse(Texto(pasta, "devnum"), out int instancia);
            var interfaces = new List<InterfaceHid>();
            if (Identificacao.Avaliar(new(porta, codigo, fabricante, produto, "", interfaces)) == Vinculo.Ignorado)
                continue;
            var cargas = new HashSet<(int Valor, bool? Carregando)>();
            LerCarga(pasta, cargas);
            foreach (string subpasta in Pastas(pasta, porta + ":*"))
            {
                if (Texto(subpasta, "bInterfaceClass") == "03") // classe HID
                    interfaces.Add(LerInterface(subpasta, cargas, acesso));
            }

            // Contador agregado da porta. Não precisamos abrir dispositivos de entrada.
            uint? transferencias = codigo == "320f:226f" && uint.TryParse(Texto(pasta, "urbnum"), out uint n) ? n : null;
            // Uma troca de dispositivo durante a leitura invalida esta amostra.
            if (!Directory.Exists(pasta) || (instancia > 0 && Texto(pasta, "devnum") != instancia.ToString()))
                continue;
            var carga = cargas.Count == 1 ? cargas.Single() : ((int Valor, bool? Carregando)? )null;
            resultado.Add(new DispositivoUsb(porta, codigo, fabricante, produto, Texto(pasta, "bcdDevice"), interfaces, carga?.Valor, instancia, carga?.Carregando)
            {
                Transferencias = transferencias
            });
        }

        return resultado;
    }

    // Somente fontes vinculadas a esta porta. Nunca usamos a bateria do computador.
    private static void LerCarga(string pasta, HashSet<(int Valor, bool? Carregando)> cargas)
    {
        foreach (string fonte in Pastas(Path.Combine(pasta, "power_supply"), "*"))
        {
            if (Texto(fonte, "type") != "Battery" || Texto(fonte, "present") == "0")
                continue;
            if (int.TryParse(Texto(fonte, "capacity"), out int n) && n is >= 0 and <= 100)
            {
                bool? carregando = Texto(fonte, "status") switch
                {
                    "Charging" => true,
                    "Discharging" or "Full" or "Not charging" => false,
                    _ => null
                };
                cargas.Add((n, carregando));
            }
        }
    }

    private static InterfaceHid LerInterface(string pasta, HashSet<(int Valor, bool? Carregando)> cargas, Func<string, PermissaoHid> acesso)
    {
        string numero = Texto(pasta, "bInterfaceNumber").ToLowerInvariant();
        var nos = new SortedSet<string>(StringComparer.Ordinal);
        var usos = new SortedSet<string>(StringComparer.Ordinal);
        bool mouse = Texto(pasta, "bInterfaceProtocol") == "02";
        bool lido = false, completo = true;
        List<FormatoHid> formatos = [];
        LerCarga(pasta, cargas);
        foreach (string hid in Pastas(pasta, "0003:*"))
        {
            foreach (string no in Pastas(Path.Combine(hid, "hidraw"), "hidraw*"))
            {
                string nome = Path.GetFileName(no);
                if (Regex.IsMatch(nome, @"^hidraw\d+$"))
                    nos.Add("/dev/" + nome);
            }

            foreach (string entrada in Pastas(Path.Combine(hid, "input"), "input*"))
                mouse |= Pastas(entrada, "mouse*").Length > 0;
            byte[] dados = LerDescritor(Path.Combine(hid, "report_descriptor"));
            lido |= dados.Length > 0;
            var mapa = DescritorHid.Analisar(dados);
            usos.UnionWith(mapa.Usos);
            completo &= mapa.Completo;
            formatos.AddRange(mapa.Relatorios);
            LerCarga(hid, cargas);
        }

        mouse |= usos.Contains(Identificacao.UsoMouse);
        return new InterfaceHid(numero.Length == 0 ? "?" : numero, nos.ToList(), usos.ToList(), lido, mouse, formatos, lido && completo, nos.Select(acesso).ToList());
    }

    // Arquivos virtuais em sysfs podem anunciar um tamanho maior que o conteúdo.
    // Lemos até o final real, com um limite, para tolerar esse comportamento.
    private static byte[] LerDescritor(string caminho)
    {
        try
        {
            using var arquivo = File.OpenRead(caminho);
            byte[] dados = new byte[16385];
            int total = arquivo.ReadAtLeast(dados, dados.Length, throwOnEndOfStream: false);
            return total == dados.Length ? [] : dados[..total];
        }
        catch (Exception erro)when (erro is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<byte>();
        }
    }

    // Uma desconexão pode remover arquivos e subpastas durante a leitura.
    private static string[] Pastas(string pasta, string padrao)
    {
        // Apenas a árvore fictícia dos testes no Windows precisa desta adaptação.
        if (OperatingSystem.IsWindows()) padrao = padrao.Replace(':', '_');
        try
        {
            return Directory.GetDirectories(pasta, padrao).Order(StringComparer.Ordinal).ToArray();
        }
        catch (Exception erro)when (erro is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }

    private static string Texto(string pasta, string nome)
    {
        try
        {
            string bruto = File.ReadAllText(Path.Combine(pasta, nome));
            // Remova controles, quebras de linha e marcas de direção antes de exibir.
            return Regex.Replace(bruto, @"[\p{C}\s]+", " ").Trim();
        }
        catch (Exception erro)when (erro is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }
}

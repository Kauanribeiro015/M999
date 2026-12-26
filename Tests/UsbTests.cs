using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using M999;
using System.Text.Json;

static class UsbTests
{
    // Todos os dispositivos e números de porta são fictícios. Não simula cliques no sistema.
    public static void Run(string temp, string fotos, Action<bool, string> check)
    {
        string raiz = Path.Combine(temp, "teste-sys", "bus", "usb", "devices");
        string pasta = Path.Combine(temp, "exportacoes");
        Directory.CreateDirectory(raiz);
        void Texto(string baseDir, string nome, string dado)
        {
            Directory.CreateDirectory(baseDir);
            File.WriteAllText(Path.Combine(baseDir, nome), dado + "\n");
        }

        string Inserir(string porta, string id, string nome, string fabricante = "Exemplo", string classe = "00")
        {
            string path = Path.Combine(raiz, porta);
            Texto(path, "idVendor", id[..4]);
            Texto(path, "idProduct", id[5..]);
            Texto(path, "product", nome);
            Texto(path, "manufacturer", fabricante);
            Texto(path, "devnum", "7");
            Texto(path, "serial", "NUNCA-INCLUIR");
            Texto(path, "bcdDevice", "0111");
            Texto(path, "bDeviceClass", classe);
            return path;
        }

        string Funcao(string port, int n, string protocolo, byte[]? dados, int node = 0)
        {
            // O NTFS não aceita dois-pontos nos nomes da árvore sysfs fictícia.
            static string Pasta(string nome) => OperatingSystem.IsWindows() ? nome.Replace(':', '_') : nome;
            var f = Path.Combine(raiz, port, Pasta(port + ":1." + n));
            Texto(f, "bInterfaceNumber", n.ToString("x2"));
            Texto(f, "bInterfaceClass", "03");
            Texto(f, "bInterfaceProtocol", protocolo);
            string hid = Path.Combine(f, Pasta("0003:0000:0000.000" + node));
            Directory.CreateDirectory(Path.Combine(hid, "hidraw", "hidraw" + node));
            if (dados != null)
                File.WriteAllBytes(Path.Combine(hid, "report_descriptor"), dados);
            return hid;
        }

        int consultados = 0;
        PermissaoHid Acesso(string no)
        {
            consultados++;
            return no switch
            {
                "/dev/hidraw4" => new(no, true, true, "Ler e gravar"),
                "/dev/hidraw3" => new(no, true, false, "Só leitura"),
                _ => new(no, false, false, "Sem acesso")};
        }

        List<DispositivoUsb> Ler() => LeitorUsb.Listar(raiz, Acesso);
        byte[] mouse = [0x05, 0x01, 0x09, 0x02, 0xa1, 1, 0x85, 1, 0x75, 1, 0x95, 3, 0x81, 2, 0x95, 5, 0x81, 1, 0xc0];
        byte[] fornecedor = [0x06, 0x1c, 0xff, 0x09, 0x92, 0xa1, 1, 0x85, 4, 0x75, 8, 0x95, 0x1f, 0xb1, 2, 0xc0];
        byte[] teclado = [0x05, 1, 0x09, 6, 0xa1, 1, 0x75, 8, 0x95, 8, 0x81, 2, 0xc0];
        var mapa = DescritorHid.Analisar(mouse);
        check(mapa.Completo && mapa.Usos.Single() == "0001:0002" && mapa.Relatorios.Single() == new FormatoHid(1, "Input", 2), "HID • agrupamento de bits, padding e ID");
        check(DescritorHid.Analisar(fornecedor).Relatorios.Single() == new FormatoHid(4, "Feature", 32), "HID • formato de Feature fictício");
        check(DescritorHid.Analisar(teclado).Relatorios.Single().BytesComId == 8, "HID • sem byte de ID");
        check(!DescritorHid.Analisar(mouse[..^1]).Completo && !DescritorHid.Analisar([0xfe, 0x20, 0x01]).Completo, "HID • leitura parcial");
        check(!DescritorHid.Analisar([0x75, 16, 0x97, 255, 255, 255, 255, 0x81, 0]).Completo, "HID • contagem absurda");
        check(!Identificacao.NomeDoModelo("M9999") && Identificacao.NomeDoModelo("KING M999"), "limite de nome");
        check(Identificacao.NomeDoModelo("K1NG ULTRA") && Identificacao.Candidato("320f:22a4", "M999Ultra") && !Identificacao.Candidato("320f:226f", "M999 Plus"), "variações de grafia do King Ultra");
        check(Ler().Count == 0, "lista vazia");
        Inserir("1-1", "abc1:0001", "Hub", "Test", "09");
        Inserir("1-2", "abcd:0011", "Teclado reservado");
        Funcao("1-2", 0, "01", teclado, 5);
        var basePc = Path.Combine(raiz, "outro", "power_supply", "BAT0");
        Texto(basePc, "type", "Battery");
        Texto(basePc, "capacity", "99");
        var monitor = new MonitorUsb();
        monitor.Atualizar(Ler());
        check(monitor.Visiveis.Count == 0, "ignora hub e filtra teclado");
        Inserir("4-1", "04d9:fc30", "USB Gaming Mouse", "");
        Funcao("4-1", 0, "02", mouse, 0);
        Funcao("4-1", 1, "01", teclado, 1);
        Funcao("4-1", 2, "00", fornecedor, 2);
        check(Ler().Count == 0 && consultados == 0, "outro mouse ignorado antes da consulta de permissões");
        if (Environment.GetEnvironmentVariable("M999_TESTE_EXCLUIDO")is string arquivo)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(arquivo));
            var usb = doc.RootElement.GetProperty("etapas_indicadas_pelo_usuario")[0].GetProperty("dispositivo");
            var item = usb.Deserialize<DispositivoUsb>(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!;
            monitor.Atualizar([item]);
            check(item.Interfaces.Count > 0 && monitor.Visiveis.Count == 0 && monitor.Ativo == null && HidLinux.Preparar(item) == null, "amostra USB externa rejeitada como esperado");
        }

        check(Identificacao.Catalogo.Modelo == "Redragon King Ultra M999" && Identificacao.Catalogo.Codigos.Length == 2, "catálogo de um único modelo");
        check(!Identificacao.Candidato("320f:226f", "M9999") && !Identificacao.Candidato("320f:226f", "Redragon M888") && !Identificacao.Candidato("320f:226f", "M999 Pro") && !Identificacao.Candidato("1234:2222", "Gaming Mouse"), "exclusão por modelo e variante");
        var porta = Inserir("1-3.1", "320f:22a4", "K1NG Ultra M999", "Redragon");
        var fisico = Funcao("1-3.1", 0, "00", mouse, 3);
        Funcao("1-3.1", 1, "00", fornecedor, 4);
        string fonte = Path.Combine(fisico, "power_supply", "hid-usb");
        var entrou = monitor.Atualizar(Ler());
        var king = monitor.Visiveis.Single();
        check(entrou.Count == 1 && entrou.Single().Chegou && monitor.Ativo == king && monitor.Estado == EstadoUsb.Mouse, "conexão por nome e HID de mouse");
        check(king.BateriaLinux == null && king.CarregandoLinux == null, "sem bateria do computador");
        check(monitor.Atualizar(Ler()).Count == 0, "varredura sem eventos duplicados");
        Texto(fonte, "type", "Battery");
        Texto(fonte, "capacity", "76");
        Texto(fonte, "status", "Charging");
        check(Ler().Single()is { BateriaLinux: 76, CarregandoLinux: true }, "carga publicada na interface correta");
        Texto(fonte, "capacity", "130");
        check(Ler().Single().BateriaLinux == null, "rejeita carga inválida");
        Texto(fonte, "capacity", "60");
        Texto(fonte, "present", "0");
        check(Ler().Single().BateriaLinux == null, "bateria ausente");
        Texto(fonte, "present", "1");
        Texto(fonte, "status", "Discharging");
        check(Ler().Single().CarregandoLinux == false, "descarga");
        check(king.Interfaces.Count == 2 && king.Interfaces[1].Usos.Contains("ff1c:0092") && PermissaoHid.Resumir(king.Interfaces[0]) == "Só leitura" && PermissaoHid.Resumir(king.Interfaces[1]) == "Ler e gravar", "permissões por interface");
        check(HidLinux.Permissoes("arquivo").Leitura == null && !HidLinux.NoValido("/dev/hidraw0/../x") && HidLinux.Permissoes("/dev/hidraw999999").Leitura == null, "caminho inválido e nó ausente");
        check(HidLinux.Preparar(king)is { No: "/dev/hidraw4", Interface: "01" } canal && canal.Formatos.Single().BytesComId == 32, "seleção da interface do fabricante, sem fixar número");
        var varias = king with
        {
            Interfaces = [..king.Interfaces, king.Interfaces[1] with
            {
                Numero = "02"
            }

            ]
        };
        check(HidLinux.Preparar(varias) == null && HidLinux.Preparar(king with { Interfaces = [king.Interfaces[0]] }) == null, "evita canal ambíguo ou sem Feature");
        int sondagens = 0;
        IdentidadeHid Sondar(string no)
        {
            if (no != "/dev/hidraw4")
                throw new Exception("Interface incorreta");
            sondagens++;
            return new(3, "320f:22a4", 102);
        }

        check(HidLinux.Conferir(king, Vinculo.PeloNome, Ler, Sondar).Contains("HID verificado") && sondagens == 1, "conferência de identidade com transporte de teste");
        check(HidLinux.Conferir(king, Vinculo.PeloNome, Ler, _ => new(3, "0000:0001", 1)).Contains("divergem"), "identidade HID divergente");
        check(HidLinux.Conferir(king, Vinculo.PeloNome, Ler, _ => throw new UnauthorizedAccessException()).Contains("negou"), "negação de acesso tratada");
        check(HidLinux.Conferir(king, Vinculo.PeloNome, () => [], Sondar).Contains("mudou") && sondagens == 1, "remoção cancela antes de abrir HID");
        int chamadas = 0;
        check(HidLinux.Conferir(king, Vinculo.PeloNome, () => ++chamadas == 1 ? [king] : [], Sondar).Contains("mudou"), "remoção durante confirmação");
        var semMapa = Inserir("2-1", "320f:22a4", "M999\u0001 USB\u202e");
        Funcao("2-1", 0, "02", null, 7);
        var parcial = Ler().Single(d => d.Porta == "2-1");
        check(parcial.Produto == "M999 USB" && parcial.Interfaces.Single().Mouse && !parcial.Interfaces.Single().DescritorLido && HidLinux.Preparar(parcial) == null, "sem permissão de descritor, nome limpo e protocolo de mouse");
        Directory.Delete(semMapa, true);
        var pastaReceptor = Inserir("2-2", "320f:226f", "USB Receiver", "Exemplo");
        Texto(pastaReceptor, "urbnum", "987654");
        Funcao("2-2", 0, "02", mouse, 6);
        Funcao("2-2", 1, "00", fornecedor, 7);
        var leitura = Ler();
        var receptor = leitura.Single(d => d.Porta == "2-2");
        check(receptor.Transferencias == 987654 && king.Transferencias == null &&
            !JsonSerializer.Serialize(receptor).Contains("987654"), "atividade USB • contador local fora do relatório");
        Texto(pastaReceptor, "urbnum", "-1");
        check(Ler().Single(d => d.Porta == "2-2").Transferencias == null,
            "atividade USB • contador inválido não fornece sinal de uso");
        monitor.Atualizar(leitura);
        check(monitor.Origem(receptor) == Vinculo.Candidato && monitor.Ativo!.Porta == "1-3.1", "receptor genérico não rouba a seleção");
        monitor.Atualizar([receptor]);
        check(monitor.Ativo == null && monitor.Estado == EstadoUsb.AConfirmar && HidLinux.Conferir(receptor, monitor.Origem(receptor), Ler, Sondar).Contains("exige"), "um ID compartilhado exige confirmação");
        check(monitor.Confirmar(MonitorUsb.Chave(receptor), true) && monitor.Estado == EstadoUsb.Receptor, "confirmação só desta conexão");
        monitor.Atualizar([receptor with { Produto = "Outro USB" }]);
        check(monitor.Ativo == null, "mudança de identidade invalida a confirmação mesmo sem mudar a porta");
        monitor.Atualizar([receptor]);
        monitor.Confirmar(MonitorUsb.Chave(receptor), true);
        var religado = receptor with
        {
            Instancia = 14
        };
        check(monitor.Atualizar([religado]).Count == 2 && monitor.Ativo == null, "replugue rápido na mesma porta invalida a escolha");
        check(!monitor.Confirmar(MonitorUsb.Chave(receptor), true), "não confirma item antigo");
        var igual = receptor with
        {
            Porta = "2-3"
        };
        monitor.Atualizar([receptor, igual]);
        check(monitor.Visiveis.Count == 2 && monitor.Estado == EstadoUsb.Varios && monitor.Ativo == null, "IDs iguais em portas distintas");
        monitor.Confirmar(MonitorUsb.Chave(igual), true);
        check(monitor.Ativo == igual, "seleção explícita entre duas portas");
        monitor.Interromper(true);
        check(monitor.Estado == EstadoUsb.Indisponivel && monitor.Ativo == null, "falha limpa a confirmação");
        monitor.Atualizar([receptor]);
        check(monitor.Ativo == null && monitor.Estado == EstadoUsb.AConfirmar, "recuperação não herda confirmação");
        monitor.Atualizar(leitura);
        var rel = new RelatorioUsb(monitor);
        rel.Guardar(2, MonitorUsb.Chave(king));
        monitor.Atualizar([receptor]);
        bool bloqueou = false;
        try
        {
            rel.Guardar(0, MonitorUsb.Chave(king));
        }
        catch (InvalidOperationException)
        {
            bloqueou = true;
        }

        check(bloqueou, "bloqueia leitura de item removido");
        var json = rel.Json();
        using var resultado = JsonDocument.Parse(json);
        check(resultado.RootElement.GetProperty("eventos_usb").GetArrayLength() >= 2 && json.Contains("nome_usb") && json.Contains("Feature") && json.Contains("acessos") && !json.Contains("NUNCA-INCLUIR") && !json.Contains("320f:226f") && !json.Contains("04d9:fc30"), "histórico e permissões somente do USB selecionado");
        var salvo = rel.Exportar(pasta);
        check(File.ReadAllText(salvo).TrimEnd() == json && (!OperatingSystem.IsLinux() || File.GetUnixFileMode(salvo) == (UnixFileMode.UserRead | UnixFileMode.UserWrite)), "exportação privada do JSON");
        monitor.LimparHistorico();
        check(!rel.Json().Contains("removido"), "histórico omitido após limpar");
        Directory.Delete(pastaReceptor, true);
        Texto(fonte, "capacity", "78");
        var alvo = Path.Combine(temp, "aparelho-ligado");
        Directory.Move(porta, alvo);
        // A simulação no Windows não exige permissão para criar links simbólicos.
        void Ligar()
        {
            if (OperatingSystem.IsWindows()) Directory.Move(alvo, porta);
            else Directory.CreateSymbolicLink(porta, alvo);
        }
        void Desligar()
        {
            if (OperatingSystem.IsWindows()) Directory.Move(porta, alvo);
            else Directory.Delete(porta);
        }
        TestesConexao.Executar(temp, fotos, check, Ler, Ligar, Desligar, receptor);
    }
}

using System.Text.Json;
using M999;

// A suíte só utiliza dados sintéticos ou relatórios já salvos.
// Nenhum teste de bateria tem acesso ao transporte HID real.
static class TestesBateria
{
    internal static DispositivoUsb Receptor()
    {
        var mouse = new InterfaceHid("00", ["/dev/hidraw60"], ["0001:0002", "ff01:0000"],
            true, true, [new(4, "Feature", 8)], true, [new("/dev/hidraw60", false, false, "Sem acesso")]);
        var canal = new InterfaceHid("01", ["/dev/hidraw61"], ["0001:0006", "000c:0001", "ff1c:0092"],
            true, false, [new(1, "Input", 9), new(1, "Output", 2), new(2, "Input", 3),
                new(4, "Input", 64), new(4, "Output", 64)], true,
            [new("/dev/hidraw61", true, true, "Ler e gravar")]);
        return new("1-8", "320f:226f", "Telink", "2.4G Wireless Receiver", "0104", [mouse, canal], null, 7);
    }

    internal static DispositivoUsb Cabo(DispositivoUsb r) => r with
    {
        Porta = "1-9", VidPid = "320f:22a4", Fabricante = "EVISION", Produto = "3-mode mouse",
        Interfaces = [r.Interfaces[0] with
            {
                Usos = ["0001:0000", "0001:0002", "0001:0006", "0001:0080", "000c:0001"],
                Relatorios = [new(1, "Input", 8), new(2, "Input", 3), new(3, "Input", 2),
                    new(5, "Feature", 8), new(6, "Input", 8)]
            },
            r.Interfaces[1] with
            {
                Usos = ["000c:0001", "ff1c:0092"],
                Relatorios = [new(2, "Input", 3), new(4, "Input", 64), new(4, "Output", 64)]
            },
            new("02", ["/dev/hidraw62"], ["ffef:0000"], true, false,
                [new(5, "Feature", 64), new(5, "Input", 64), new(5, "Output", 64)], true)]
    };

    public static void Executar(Action<bool, string> check)
    {
        var radio = Receptor();
        var cabo = Cabo(radio);
        foreach (var (variavel, esperado) in new[] { ("M999_TESTE_RADIO", radio), ("M999_TESTE_CABO", cabo) })
        {
            if (Environment.GetEnvironmentVariable(variavel) is not string arquivo) continue;
            using var doc = JsonDocument.Parse(File.ReadAllText(arquivo));
            var etapa = doc.RootElement.GetProperty("etapas_indicadas_pelo_usuario")[0];
            var d = etapa.GetProperty("dispositivo").Deserialize<DispositivoUsb>(new JsonSerializerOptions
                { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!;
            check(d.VidPid == esperado.VidPid && HidLinux.Preparar(d) is { Interface: "01" } canal &&
                canal.No == d.Interfaces.Single(i => i.Numero == "01").Hidraw.Single() &&
                canal.Formatos.Count == 2 && canal.Formatos.All(f => f.Id == 4 && f.BytesComId == 64),
                "JSON externo " + d.VidPid + " • interface 01 • relatório 04");
            check(Identificacao.Avaliar(d) == Vinculo.Candidato && HidLinux.ReceptorApto(d) == (d.VidPid == radio.VidPid),
                "JSON externo " + d.VidPid + " • confirmação obrigatória e transporte correto");
            // Os relatórios antigos podem não ter uma consulta HID.
            if (d.BateriaHid is { } leituraSalva)
            {
                string campo = d.VidPid == radio.VidPid ? "bateria_receptor" : "bateria_cabo";
                var amostra = etapa.GetProperty("dispositivo").GetProperty(campo);
                check(HidLinux.MouseApto(d) && etapa.GetProperty("identificacao").GetString() == "confirmado_pelo_usuario" &&
                    etapa.GetProperty("interface_hid_candidata").GetString() == "01" &&
                    leituraSalva.Percentual is >= 0 and <= 100 && d.Percentual == amostra.GetProperty("percentual").GetInt32() &&
                    d.Carregando == amostra.GetProperty("carregando").GetBoolean() &&
                    leituraSalva.Hora == amostra.GetProperty("hora").GetDateTimeOffset(),
                    "JSON externo • confirmação, percentual, recarga e horário de " + campo);
            }
            else
                check(d.BateriaLinux == null && d.Percentual == null && d.Interfaces[1].Acessos?.Single() is { Leitura: false, Escrita: false },
                    "JSON externo " + d.VidPid + " • sem carga e sem acesso HID");
        }

        check(HidLinux.Preparar(radio)?.Interface == "01" && HidLinux.Preparar(cabo)?.Interface == "01",
            "prioriza 01 nos dois modos em vez dos Feature de 00 e 02");
        var i = radio.Interfaces[1];
        foreach (var ruim in new[] { i with { Completo = false }, i with { Numero = "03" }, i with { Usos = [] },
            i with { Hidraw = ["/dev/tty"] }, i with { Hidraw = [] }, i with { Hidraw = ["/dev/hidraw6", "/dev/hidraw7"] },
            i with { Relatorios = [new(4, "Input", 64), new(4, "Output", 32)] } })
        {
            var alterado = radio with { Interfaces = [radio.Interfaces[0], ruim] };
            check(!HidLinux.ReceptorApto(alterado) && HidLinux.Preparar(alterado) == null,
                "bloqueia canal divergente sem recorrer à 00");
        }

        check(!HidLinux.ReceptorApto(radio with { Interfaces =
            [radio.Interfaces[0], i with { Usos = ["ff1c:0092"] }] }), "exige mapa completo da revisão testada");
        var pedido = HidLinux.PedidoBateria(cabo: false);
        var pedidoCabo = HidLinux.PedidoBateria(cabo: true);
        check(pedido.Length == 64 && pedido.AsSpan(0, 5).SequenceEqual(new byte[] { 4, 0x20, 0, 0x1a, 6 }) &&
            pedido.Skip(5).All(b => b == 0), "receptor • estado completo com soma 0x20 e deslocamento zero");
        check(pedidoCabo.Length == 64 && pedidoCabo.AsSpan(0, 5).SequenceEqual(new byte[] { 4, 0x1c, 0, 0x1a, 2 }) &&
            pedidoCabo.Skip(5).All(b => b == 0), "cabo • consulta de dois bytes com soma 0x1c");
        byte[] resposta = [4, 0x20, 0, 0x1a, 6, 0, 0, 0, 97, 0, 0, 1, 2, 0];
        byte[] respostaCabo = [4, 0x1c, 0, 0x1a, 2, 0, 0, 0, 93, 1];
        CargaUsb? Decodificar(byte[] r) => HidLinux.InterpretarBateria(r, cabo: false);
        check(Decodificar(resposta) is { Percentual: 97, Carregando: false } &&
            HidLinux.InterpretarBateria(respostaCabo, cabo: true) is { Percentual: 93, Carregando: true },
            "bateria • cada conexão aceita seu próprio bloco completo");
        check(Decodificar(respostaCabo) == null && HidLinux.InterpretarBateria(resposta, cabo: true) == null &&
            !HidLinux.RespostaEsperada(pedido, respostaCabo) && !HidLinux.RespostaEsperada(pedidoCabo, resposta),
            "bateria • a resposta tardia do modo anterior não vale após a troca");
        check(Decodificar(resposta[..13]) == null && !HidLinux.RespostaEsperada(pedido, resposta[..13]) &&
            !HidLinux.RespostaEsperada(pedidoCabo, pedidoCabo), "bateria • recusa estado incompleto e eco do cabo");
        byte[] semNivel = [..resposta];
        semNivel[8] = 0;
        check(Decodificar(semNivel) == null && !HidLinux.RespostaEsperada(pedido, semNivel),
            "bateria • dados extras do receptor não confirmam um nível com os dois campos zerados");
        check(Decodificar(pedido) == null && Decodificar(pedido[..10]) == null &&
              !HidLinux.RespostaEsperada(pedido, pedido),
            "receptor 0104 • cópia do pedido com 00 00 não confirma 0% de bateria");
        byte[] pacote = [..pedido];
        pacote[8] = 89;
        byte[] outra = [..pacote];
        outra[1]++;
        byte[][] recebidas = [pedido, outra, pacote];
        var valida = recebidas.FirstOrDefault(r => HidLinux.RespostaEsperada(pedido, r));
        check(valida != null && Decodificar(valida) is { Percentual: 89, Carregando: false },
            "ignora o eco e respostas de outra consulta até receber a leitura solicitada");
        pacote[7] = 1;
        check(!HidLinux.RespostaEsperada(pedido, pacote) && Decodificar(pacote) == null,
            "resposta com erro no byte de estado não informa a bateria");
        pacote[7] = 0;
        pacote[8] = 1;
        check(HidLinux.RespostaEsperada(pedido, pacote) &&
              Decodificar(pacote) is { Percentual: 1, Carregando: false }, "preserva 1% sem recarga");
        byte[] perfil = [4, 2, 0, 2, 0, 0, 0, 0];
        check(HidLinux.RespostaEsperada(perfil, perfil),
            "a filtragem do eco de bateria não interfere em confirmações de perfil");
        check(Decodificar(resposta[..9]) == null && Decodificar([]) == null &&
            Decodificar(new byte[65]) == null, "descarta leituras truncadas ou longas");
        foreach (var (pos, erro) in new[] { (0,1), (1,1), (2,4), (3,0), (4,3), (5,2), (6,1), (8,101), (9,3) })
        {
            byte[] invalida = [..resposta];
            invalida[pos] = (byte)erro;
            check(Decodificar(invalida) == null, "descarta resposta incorreta no byte " + pos);
        }
        byte[] completa = new byte[64];
        resposta.CopyTo(completa, 0);
        completa[8] = 0;
        completa[9] = 1;
        check(HidLinux.RespostaEsperada(pedido, completa) &&
            Decodificar(completa) is { Percentual: 0, Carregando: true }, "0% com recarga é diferente de ausência de leitura");
        completa[8] = 100;
        completa[9] = 2;
        check(Decodificar(completa) is { Percentual: 100, Carregando: true }, "100% e segundo estado de carga");

        int envios = 0;
        CargaUsb? Ensaio(DispositivoUsb d, CancellationToken token) { envios++; return Decodificar(resposta); }
        ResultadoBateria Testar(DispositivoUsb alvo, Func<List<DispositivoUsb>> ler, Vinculo v = Vinculo.PeloUsuario) =>
            HidLinux.ConsultarBateria(alvo, v, ler, default, Ensaio);
        check(Testar(radio, () => [radio], Vinculo.Candidato).Carga == null &&
              Testar(radio, () => [radio], Vinculo.PeloNome).Carga == null && envios == 0, "sem F7 por identidade presumida");
        check(Testar(cabo, () => [cabo], Vinculo.Candidato).Carga == null &&
              Testar(cabo, () => [cabo], Vinculo.PeloNome).Carga == null && envios == 0,
              "cabo • sem F7 por identidade presumida");
        check(Testar(cabo, () => [cabo, radio]).Carga == null && Testar(radio, () => [radio, cabo]).Carga == null &&
              envios == 0, "bloqueia bateria nos dois modos quando cabo e receptor estão conectados juntos");
        check(Testar(cabo, () => [cabo, cabo with { Porta = "2-4" }]).Carga == null &&
              Testar(cabo, () => [cabo with { RevisaoUsb = "0200" }]).Carga == null && envios == 0,
              "cabo • bloqueia duplicação ou revisão divergente");
        check(Testar(radio, () => [radio, radio with { Porta = "1-2" }]).Carga == null &&
              Testar(radio, () => []).Carga == null && envios == 0, "sem envio na remoção ou duplicação");
        foreach (var troca in new[] { radio with { Instancia = 8 }, radio with { Produto = "Desconhecido" },
            radio with { RevisaoUsb = "0200" }, radio with { Fabricante = "Outro" }, radio with { Porta = "3-6" },
            radio with { Interfaces = [radio.Interfaces[0], i with { Hidraw = ["/dev/hidraw3"] }] } })
            check(Testar(radio, () => [troca]).Carga == null && envios == 0, "troca de identificador, porta, revisão ou nó");
        check(HidLinux.ConsultarBateria(radio, Vinculo.PeloUsuario, () => [radio], new CancellationToken(true), Ensaio).Carga == null &&
              envios == 0, "janela fechada cancela a consulta");
        check(Testar(radio, () => [radio]).Carga?.Percentual == 97 && envios == 1, "um único envio sob confirmação, com transporte fictício");
        int n = 0;
        check(Testar(radio, () => ++n == 1 ? [radio] : []).Carga == null && envios == 2, "descarta resposta após remoção");
        var viaCabo = Testar(cabo, () => [cabo]);
        check(viaCabo.Carga?.Percentual == 97 && viaCabo.Mensagem.StartsWith("Cabo USB") && envios == 3,
            "cabo • uma única consulta confirmada identifica a origem da resposta");
        n = 0;
        check(Testar(cabo, () => ++n == 1 ? [cabo] : [radio]).Carga == null && envios == 4,
            "cabo • descarta a resposta se o receptor assumir a conexão");
        check(HidLinux.ConsultarBateria(radio, Vinculo.PeloUsuario, () => [radio], default,
            (_,_) => throw new UnauthorizedAccessException()).Mensagem.Contains("Sem acesso"), "trata falta de permissão");
        check(HidLinux.ConsultarBateria(radio, Vinculo.PeloUsuario, () => [radio], default, (_,_) => null)
            .Mensagem.Contains("Sem resposta"), "sem resposta não vira 0%");

        var agora = DateTimeOffset.Now;
        var porCabo = new MonitorUsb { Agora = () => agora };
        porCabo.Atualizar([cabo]);
        porCabo.Confirmar(MonitorUsb.Chave(cabo), true);
        porCabo.Anotar(cabo, new CargaUsb(100, true, agora));
        porCabo.Atualizar([cabo]);
        check(porCabo.Ativo is { BateriaCabo.Percentual: 100, BateriaReceptor: null, BateriaLinux: null,
            Percentual: 100, Carregando: true }, "cabo • mantém a origem, o percentual e a recarga");
        var relatorioCabo = new RelatorioUsb(porCabo);
        relatorioCabo.Guardar(2, MonitorUsb.Chave(cabo));
        using var jsonCabo = JsonDocument.Parse(relatorioCabo.Json());
        var dispositivo = jsonCabo.RootElement.GetProperty("etapas_indicadas_pelo_usuario")[0].GetProperty("dispositivo");
        check(dispositivo.GetProperty("bateria_cabo").GetProperty("percentual").GetInt32() == 100 &&
            !dispositivo.TryGetProperty("bateria_receptor", out _) && !dispositivo.TryGetProperty("bateria_hid", out _),
            "cabo • relatório exporta apenas a fonte que respondeu");
        porCabo.Anotar(cabo, new CargaUsb(0, true, agora));
        check(porCabo.Ativo is { NivelPendente: true, Percentual: null, Carregando: true } && porCabo.FaltaNivelUsb,
            "cabo • zero provisório mantém apenas o sinal de recarga");
        agora = agora.AddMinutes(2);
        porCabo.Atualizar([cabo]);
        check(porCabo.Ativo is { BateriaCabo: null, NivelPendente: false, Carregando: null },
            "cabo • expira em dois minutos sem nova leitura");
        var monitor = new MonitorUsb { Agora = () => agora };
        monitor.Atualizar([radio]);
        var carga = new CargaUsb(53, true, agora);
        check(!monitor.Anotar(radio, carga), "não anota valor sem confirmação");
        monitor.Confirmar(MonitorUsb.Chave(radio), true);
        monitor.Anotar(radio, carga);
        monitor.Atualizar([radio]);
        check(monitor.Ativo is { Percentual: 53, Carregando: true, BateriaLinux: null }, "fonte do receptor separada da carga Linux");
        var relatorio = new RelatorioUsb(monitor);
        relatorio.Guardar(1, MonitorUsb.Chave(radio));
        using var dados = JsonDocument.Parse(relatorio.Json());
        var leitura = dados.RootElement.GetProperty("etapas_indicadas_pelo_usuario")[0];
        check(leitura.GetProperty("interface_hid_candidata").GetString() == "01" &&
              leitura.GetProperty("dispositivo").GetProperty("bateria_receptor").GetProperty("percentual").GetInt32() == 53,
            "exporta interface correta, origem e leitura opcional");
        check(carga.Resumo(false) == "53% • Charging" &&
            (carga with { Carregando = false }).Resumo(false) == "53% • Not charging", "estado de recarga em inglês");
        var comLinux = radio with { BateriaLinux = 50, CarregandoLinux = false };
        agora = agora.AddSeconds(119);
        monitor.Atualizar([comLinux]);
        check(monitor.Ativo is { Percentual: 53, Carregando: true, BateriaLinux: 50 },
            "mantém a leitura do receptor por 119 segundos sem misturar fontes");
        agora = agora.AddSeconds(1);
        monitor.Atualizar([comLinux]);
        check(monitor.Ativo is { BateriaReceptor: null, Percentual: 50, Carregando: false } && monitor.FaltaNivelUsb,
            "aos dois minutos volta à leitura do Linux se disponível");
        monitor.Atualizar([radio]);
        check(monitor.Ativo?.Percentual == null, "sem nenhuma fonte disponível o valor é desconhecido");
        check(monitor.UltimaCargaReceptor == carga && MonitorUsb.Carga(monitor.Ativo!) == "Não informada",
            "bandeja • o histórico não se torna uma leitura atual no diagnóstico");
        monitor.Atualizar([radio, cabo]);
        check(monitor.UltimaCargaReceptor == null, "bandeja • o cabo invalida o histórico do rádio");
        monitor.Atualizar([radio with { BateriaLinux = 0, CarregandoLinux = false }]);
        monitor.Anotar(radio, Decodificar(pedido));
        check(monitor.Ativo is { Percentual: 0, Carregando: false, BateriaReceptor: null },
            "um eco não apaga a indicação de 0% da fonte independente do Linux");
        monitor.Atualizar([radio]);
        monitor.Anotar(radio, carga with { Hora = agora });
        monitor.Atualizar([radio, cabo]);
        check(monitor.Ativo?.Percentual == null, "esquece leitura ao conectar o cabo");
        monitor.Atualizar([radio]);
        monitor.Anotar(radio, carga with { Hora = agora });
        monitor.Confirmar(MonitorUsb.Chave(radio), false);
        check(monitor.Visiveis.Single().Percentual == null, "esquece leitura ao revogar a confirmação");

        monitor.Confirmar(MonitorUsb.Chave(radio), true);
        var zero = new CargaUsb(0, true, agora);
        monitor.Anotar(radio, zero);
        monitor.Atualizar([radio]);
        check(monitor.Ativo is { NivelPendente: true, Percentual: null, Carregando: true } pendente &&
              pendente.BateriaReceptor == zero && MonitorUsb.Carga(pendente, false).Contains("Charging"),
            "recarga inicial • preserva o zero original para diagnóstico e só confirma a recarga");
        monitor.Anotar(radio, zero);
        check(monitor.Ativo?.NivelPendente == true, "repetir o mesmo zero não confirma o percentual");
        monitor.Anotar(radio, carga with { Hora = agora });
        check(monitor.Ativo is { Percentual: 53, Carregando: true, NivelPendente: false },
            "uma leitura positiva substitui a indicação provisória");
        monitor.Anotar(radio, zero);
        check(monitor.Ativo?.NivelPendente == true, "queda abrupta para zero ao carregar requer confirmação");
        monitor.Atualizar([radio with { BateriaLinux = 0 }]);
        check(monitor.Ativo is { Percentual: 0, Carregando: true, NivelPendente: false },
            "a leitura independente do Linux confirma o zero");
        monitor.Atualizar([radio]);
        monitor.Anotar(radio, new(1, false, agora));
        monitor.Anotar(radio, zero);
        check(monitor.Ativo is { Percentual: 0, Carregando: true, NivelPendente: false } && !monitor.FaltaNivelUsb,
            "um nível baixo recente permite mostrar 0% ao entrar em recarga");
        monitor.Atualizar([]);
        monitor.Atualizar([radio]);
        monitor.Confirmar(MonitorUsb.Chave(radio), true);
        monitor.Anotar(radio, zero);
        check(monitor.Ativo?.NivelPendente == true, "a confirmação do zero não atravessa desconexões");
        agora = agora.AddMinutes(2);
        monitor.Atualizar([radio]);
        check(monitor.Ativo is { Percentual: null, Carregando: null, NivelPendente: false },
            "um sinal de recarga também expira após dois minutos");
        check(monitor.UltimaCargaReceptor == null, "bandeja • um zero provisório nunca vira histórico");
    }
}

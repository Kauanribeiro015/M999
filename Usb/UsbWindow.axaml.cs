using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace M999;
public sealed record LinhaUsb(string Chave, string Titulo, string Detalhe);
public partial class UsbWindow : Window
{
    private readonly SessaoUsb sessao;
    private MonitorUsb monitor => sessao.Monitor;
    // Só o diagnóstico iniciado pelo terminal acompanha os resultados manuais.
    internal event Action<string>? ConsultaConcluida;

    private readonly RelatorioUsb relatorio;
    private readonly string destino;
    private bool encerrada, ajustando, conferindo;
    private bool f7Pressionado;
    private readonly CancellationTokenSource aberta = new();
    private string? ultimoUsb;
    private string? mensagemDaLeitura;
    private int revisaoLog = -1;
    private LinhaUsb[] linhas = [];
    private const string Inicial = "F5 atualiza. F6 confere o HID. F7 consulta a bateria pelo cabo ou receptor confirmado.";
    private string? Selecao => (ListaUsb.SelectedItem as LinhaUsb)?.Chave;
    private DispositivoUsb? Selecionado => monitor.Visiveis.FirstOrDefault(d => MonitorUsb.Chave(d) == Selecao);

    public UsbWindow() : this(new SessaoUsb())
    {
    }

    public UsbWindow(SessaoUsb origem, string? pasta = null)
    {
        sessao = origem;
        destino = pasta ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "M999-relatorios");
        relatorio = new(monitor);
        InitializeComponent();
        Title = $"M999 • Diagnóstico USB • {Program.Edicao}";
        VersaoApp.Text = $"M999   /   {Program.Edicao.Replace(" Preview ", "   •   PRÉVIA ")}";
        Etapa.ItemsSource = RelatorioUsb.Etapas;
        Etapa.SelectedIndex = 0;
        Feedback.Text = Inicial;
        MostrarMedidas();
        Opened += (_, _) =>
        {
            if (Screens.ScreenFromWindow(this)is { } monitorTela)
            {
                var area = monitorTela.WorkingArea;
                double escala = Math.Min(1, Math.Min(area.Width / (1000 * monitorTela.Scaling), area.Height / (640 * monitorTela.Scaling)));
                if (escala < 1)
                {
                    Width = 1000 * escala;
                    Height = 640 * escala;
                }
            }

            sessao.Acompanhar(Receber);
        };
        Closed += (_, _) =>
        {
            encerrada = true;
            aberta.Cancel();
            aberta.Dispose();
            sessao.Sair(Receber);
        };
        KeyUp += (_, e) => { if (e.Key == Key.F7) f7Pressionado = false; };
        Deactivated += (_, _) => f7Pressionado = false;
        KeyDown += async (_, e) =>
        {
            if (e.Key == Key.F5)
            {
                e.Handled = true;
                await sessao.AtualizarAsync();
            }

            if (e.Key == Key.F6)
            {
                e.Handled = true;
                await ConferirAsync();
            }

            if (e.Key == Key.F7)
            {
                e.Handled = true;
                if (f7Pressionado) return;
                f7Pressionado = true;
                await ConferirAsync(bateria: true);
            }

            if (e.Key == Key.Escape && !Etapa.IsDropDownOpen)
                Close();
        };
    }

    void Arrastar(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    void Minimizar(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Fechar(object? sender, RoutedEventArgs e) => Close();
    async void LerAgora(object? sender, RoutedEventArgs e) => await sessao.AtualizarAsync();
    async void LerBateria(object? sender, RoutedEventArgs e) => await ConferirAsync(bateria: true);

    async Task ConferirAsync(bool bateria = false)
    {
        if (conferindo || Selecionado is not { } d)
            return;
        conferindo = true;
        PedirBateria.IsEnabled = false;
        Feedback.Text = bateria ? "Consultando a bateria uma vez…" : "Conferindo a identidade da interface HID…";
        try
        {
            var resultado = bateria ? await sessao.ConsultarBateriaAsync(d, aberta.Token)
                                    : await sessao.VerificarHidAsync(d);
            if (!encerrada)
            {
                if (Selecao != MonitorUsb.Chave(d))
                    resultado = "A seleção mudou. Confira a interface atual.";
                else if (bateria && Selecionado?.BateriaHid != null)
                    mensagemDaLeitura = resultado;
                Feedback.Text = resultado;
                ConsultaConcluida?.Invoke((bateria ? "F7 • " : "F6 • ") + resultado);
            }
        }
        finally
        {
            conferindo = false;
            if (!encerrada) MostrarDetalhes();
        }
    }

    void Receber()
    {
        if (encerrada)
            return;
        Estado.Text = monitor.Erro ? "USB indisponível" : !monitor.Iniciou ? "Consultando o Linux…" : "USB   •   Atualizado às " + DateTime.Now.ToString("HH:mm:ss");
        Luz.Fill = Brush.Parse(monitor.Erro ? "#FF685F" : !monitor.Iniciou ? "#BBBBBB" : "#7FDEA4");
        ajustando = true;
        try
        {
            var novas = monitor.Visiveis.Select(d => new LinhaUsb(MonitorUsb.Chave(d), monitor.Nome(d), d.VidPid + "    •    Porta " + d.Porta)).ToArray();
            if (!linhas.SequenceEqual(novas))
            {
                var preferida = Selecao;
                if (preferida == null && monitor.Ativo is { } a)
                    preferida = MonitorUsb.Chave(a);
                linhas = novas;
                ListaUsb.ItemsSource = linhas;
                int index = Array.FindIndex(linhas, r => r.Chave == preferida);
                ListaUsb.SelectedIndex = index >= 0 ? index : linhas.Length > 0 ? 0 : -1;
                if (ListaUsb.SelectedIndex >= 0)
                    ListaUsb.ScrollIntoView(ListaUsb.SelectedIndex);
            }

            SemUsb.IsVisible = novas.Length == 0;
            SemUsb.Text = monitor.Erro ? "O Linux não disponibilizou os dados USB nesta sessão." : !monitor.Iniciou ? "Procurando o M999 Ultra…" : "Nenhum M999 Ultra detectado. Outros modelos ficam fora da lista.";
        }
        finally
        {
            ajustando = false;
        }

        MostrarDetalhes();
        if (revisaoLog != monitor.VersaoLog)
            MostrarHistorico();
    }

    void Marcar(object? sender, RoutedEventArgs e)
    {
        if (ajustando || Selecao == null)
            return;
        bool sim = Confirmacao.IsChecked == true;
        sessao.Confirmar(Selecao, sim);
        Feedback.Text = sim && Selecionado is { } alvo && HidLinux.MouseApto(alvo)
            ? "Clique em Consultar ou aperte F7 para ler a bateria uma vez."
            : sim ? "Confirmado nesta conexão. F6 confere os dados HID." : Inicial;
    }

    void Selecionar(object? sender, SelectionChangedEventArgs e)
    {
        if (!ajustando && Dados != null)
            MostrarDetalhes();
    }

    private string? ultimaTabela;
    void MostrarDetalhes()
    {
        var d = Selecionado;
        bool erro = monitor.Erro;
        if (ultimoUsb != Selecao)
        {
            ultimoUsb = Selecao;
            mensagemDaLeitura = null;
            Etapa.SelectedIndex = d?.VidPid switch { "320f:226f" => 1, "320f:22a4" => 2, _ => 0 };
            Feedback.Text = Inicial;
        }
        // A porcentagem no rodapé tem a mesma validade da que aparece no campo Bateria.
        if (mensagemDaLeitura != null && d?.BateriaHid == null)
        {
            if (Feedback.Text == mensagemDaLeitura)
                Feedback.Text = "Leitura anterior descartada. Use Consultar para obter uma nova leitura.";
            mensagemDaLeitura = null;
        }
        PedirBateria.IsVisible = d != null && HidLinux.MouseApto(d);
        PedirBateria.IsEnabled = !conferindo && d != null && monitor.Marcado(d)
            && HidLinux.MesmoMouse(d, monitor.Visiveis);
        ajustando = true;
        Confirmacao.IsChecked = d != null && monitor.Marcado(d);
        Confirmacao.IsEnabled = d != null && Identificacao.PodeConfirmar(d) && (Identificacao.Avaliar(d) == Vinculo.Candidato || monitor.Visiveis.Count > 1 || monitor.Marcado(d));
        ajustando = false;
        Guardar.IsEnabled = Dados.IsVisible = d != null;
        Instrucoes.IsVisible = d == null;
        if (d == null)
        {
            ultimaTabela = null;
            NomeUsb.Text = erro ? "Não foi possível consultar o USB" : "Conecte o King Ultra M999";
            Parecer.Text = erro ? "Verifique se /sys/bus/usb/devices está acessível na sessão local do Linux e clique em Atualizar." : "A lista atualiza a cada segundo. Um dispositivo Bluetooth não aparece como mouse USB.";
            return;
        }

        NomeUsb.Text = monitor.Nome(d);
        Parecer.Text = monitor.Parecer(d);
        ToolTip.SetTip(NomeUsb, d.Produto.Length > 0 ? d.Produto : "Nome USB não informado");
        Fabricante.Text = d.Fabricante.Length == 0 ? "Não informado" : d.Fabricante;
        Porta.Text = d.Porta;
        Codigo.Text = d.VidPid;
        Bateria.Text = d.BateriaHid?.Resumo() ?? MonitorUsb.Carga(d);
        ToolTip.SetTip(Bateria, d.BateriaHid is { } carga
            ? HidLinux.CaboApto(d) ? $"Consulta pelo cabo USB às {carga.Hora:HH:mm:ss}."
                : $"Consulta do receptor às {carga.Hora:HH:mm:ss}. Pode repetir o último valor se o mouse estiver desligado."
            : d.BateriaLinux != null ? "Informada pelo Linux." : "Sem leitura de bateria disponível.");
        var atual = string.Join("|", d.Interfaces.Select(i => i.Numero + ";" + string.Join(",", i.Hidraw) + ";" + string.Join(",", i.Usos) + ";" + i.DescritorLido + ";" + i.Completo + ";" + PermissaoHid.Resumir(i)));
        if (atual == ultimaTabela)
            return;
        ultimaTabela = atual;
        Interfaces.Children.Clear();
        foreach (var i in d.Interfaces)
        {
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("58,200,183,*"),
                Background = Interfaces.Children.Count % 2 == 0 ? Brush.Parse("#181818") : Brush.Parse("#202020"),
                MinHeight = 31
            };
            string usos = i.Usos.Count > 0 ? string.Join(", ", i.Usos) : "—";
            string leitura = !i.DescritorLido ? "Sem leitura" : i.Completo ? "Lido" : "Parcial";
            string[] cells = [i.Numero, i.Hidraw.Count > 0 ? string.Join(", ", i.Hidraw) : "—", usos + " • " + leitura, PermissaoHid.Resumir(i)];
            if (i.Acessos?.Count > 0)
                ToolTip.SetTip(row, string.Join("  •  ", i.Acessos.Select(a => a.No + " " + a.Estado)));
            for (int n = 0; n < cells.Length; n++)
            {
                var c = new TextBlock
                {
                    Text = cells[n],
                    FontSize = 12.5,
                    Margin = new Thickness(10, 6, 4, 6),
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                Grid.SetColumn(c, n);
                row.Children.Add(c);
            }

            Interfaces.Children.Add(row);
        }

        if (d.Interfaces.Count == 0)
            Interfaces.Children.Add(new TextBlock { Text = "Aguardando as interfaces HID do Linux…", Margin = new Thickness(9, 7) });
    }

    void MostrarHistorico()
    {
        revisaoLog = monitor.VersaoLog;
        Historico.Children.Clear();
        foreach (var e in monitor.Historico)
        {
            var l = new StackPanel
            {
                Spacing = 2
            };
            l.Children.Add(new TextBlock { Text = e.Hora.ToString("HH:mm:ss") + "    " + (e.Chegou ? "Conectado" : "Removido") + "   •   " + e.Aparelho.Porta, Foreground = Brush.Parse(e.Chegou ? "#8FEDB4" : "#FF9991"), FontSize = 12.5 });
            l.Children.Add(new TextBlock { Text = (e.Aparelho.Produto.Length > 0 ? e.Aparelho.Produto : e.Aparelho.VidPid), FontSize = 12.5, MaxWidth = 255, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, TextTrimming = TextTrimming.CharacterEllipsis });
            Historico.Children.Add(l);
        }

        if (Historico.Children.Count == 0)
            Historico.Children.Add(new TextBlock { Text = "Desconecte e reconecte um item. As mudanças vão aparecer aqui.", MaxWidth = 245, TextWrapping = TextWrapping.Wrap, LineHeight = 20, FontSize = 13, Foreground = Brush.Parse("#BBBBBB") });
        RolarLog.ScrollToHome();
    }

    void LimparLog(object? sender, RoutedEventArgs e)
    {
        monitor.LimparHistorico();
        MostrarHistorico();
    }

    void MudarEtapa(object? sender, SelectionChangedEventArgs e)
    {
        if (Guardar != null)
            MostrarMedidas();
    }

    void MostrarMedidas()
    {
        Medidas.Text = relatorio.TemLeituras ? relatorio.Resumo : "Escolha o que conectou e guarde uma leitura por etapa.";
        Guardar.Content = relatorio.JaGuardou(Etapa.SelectedIndex) ? "Substituir leitura" : "Guardar leitura";
        Limpar.IsEnabled = Salvar.IsEnabled = relatorio.TemLeituras;
    }

    void Registrar(object? sender, RoutedEventArgs e)
    {
        if (monitor.Erro || Selecao == null)
            return;
        try
        {
            relatorio.Guardar(Etapa.SelectedIndex, Selecao);
            MostrarMedidas();
            Feedback.Text = "Exportar JSON salva as leituras e o histórico das portas escolhidas. Limpe o histórico para omiti-lo.";
        }
        catch (InvalidOperationException ex)
        {
            Feedback.Text = ex.Message;
        }
    }

    void LimparTudo(object? sender, RoutedEventArgs e)
    {
        relatorio.LimparMedidas();
        MostrarMedidas();
        Feedback.Text = Inicial;
    }

    void Exportar(object? sender, RoutedEventArgs e)
    {
        try
        {
            Feedback.Text = "Arquivo salvo em " + relatorio.Exportar(destino);
        }
        catch (Exception ex)when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            Feedback.Text = "Não foi possível salvar o relatório. " + ex.Message;
        }
    }
}

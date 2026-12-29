using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

namespace M999;

public partial class MainWindow
{
    Button? revisaoBotoes;
    (int Botoes, bool Gravando) ultimaRevisao;
    internal bool AplicandoEdicoes => enviandoAuto || automatico?.Pendente == true;
    internal int BotoesPendentes => automatico is { Pendente: false } fila && fila.Perfil == P && !enviandoAuto
        ? fila.Locais : 0;
    IEnumerable<int> Pendentes => Enumerable.Range(0, 5).Where(i => (BotoesPendentes & (1 << i)) != 0);
    string NomesPendentes => string.Join(", ", Pendentes.Select(NomeBotao));
    internal string TituloRevisao => T("Review buttons", "Revisar botões") + $" ({Pendentes.Count()})";

    void AtualizarRevisaoBotoes()
    {
        if (revisaoBotoes != null)
        {
            revisaoBotoes.IsVisible = LinuxTools && BotoesPendentes != 0;
            if (revisaoBotoes.IsVisible)
            {
                ((TextBlock)revisaoBotoes.Content!).Text = TituloRevisao;
                AutomationProperties.SetName(revisaoBotoes, TituloRevisao);
                ToolTip.SetTip(revisaoBotoes, T("Unchanged on mouse • ", "Mantidos no mouse • ") + NomesPendentes);
            }
        }
        // O envio assíncrono termina depois de Save. Atualize a bandeja mesmo
        // com a janela oculta e sem uma nova amostra de bateria.
        var estado = (BotoesPendentes, AplicandoEdicoes);
        if (ultimaRevisao == estado) return;
        ultimaRevisao = estado;
        if (LinuxTools) StateSaved?.Invoke();
    }

    internal void RevisarBotoes()
    {
        if (!LinuxTools || BotoesPendentes == 0 || automatico is not { } fila || perfilLido is not { } leitura ||
            ocupadoPerfil || Modal.IsVisible || Choices.IsVisible || diagnostico != null || recording) return;

        RevisaoMacros? revisao = null;
        string? erro = null;
        try { revisao = fila.RevisarMacros(store.DirectoryPath); }
        catch (InvalidDataException e)
        {
            erro = T("These bindings are protected. Check the assignments and the last local macro copy.", e.Message);
        }

        var indices = Pendentes.ToArray();
        var copia = revisao?.Pedido.BancoAnterior;
        int passo = revisao != null ? 50 : 36;
        int y = 130 + passo * indices.Length;
        int altura = y + (revisao == null ? 122 : 176) + (copia == null ? 0 : 58);
        var painel = Dialog(T("Review buttons", "Revisar botões") + "   •   " + P.Name, 728, altura);
        confirmandoUsb = leitura.Alvo;
        modalCleanup = () => confirmandoUsb = null;
        var atual = leitura.Perfil.Carregar(new Profile());
        string conexao = HidLinux.ReceptorApto(leitura.Alvo) ? T("2.4 GHz", "2,4 GHz") : "USB";
        Put(painel, $"{conexao}   •   {atual.Dpi[atual.Active]} DPI   •   {atual.Rate} Hz   •   " +
            T("These buttons are unchanged.", "Estes botões continuam com a função anterior."), 21, 51, 690, 26);

        TextBlock Celula(string texto, int x, int topo, int largura)
        {
            var item = Put(painel, texto, x, topo, largura, 34);
            ToolTip.SetTip(item, texto);
            return item;
        }
        At(painel, new Border { Background = Brush.Parse("#303030") }, 20, 88, 686, 34);
        Celula(T("Button", "Botão"), 30, 88, 110);
        Celula(T("On mouse", "No mouse"), 145, 88, 164);
        Celula(T("In profile", "No perfil"), 323, 88, 237);
        Celula(T("Action", "Ação"), 572, 88, 125);
        void Esperas(int x, int topo, int largura, IReadOnlyList<Step> passos, bool local)
        {
            string prefixo = local ? T("Copy • ", "Cópia • ") : T("Delays • ", "Esperas • ");
            var resumo = Put(painel, prefixo + string.Join(" / ", passos.Take(4).Select(p => p.Delay)) +
                (passos.Count > 4 ? " …" : "") + " ms", x, topo, largura, 19, 11);
            resumo.Foreground = Brush.Parse("#C6C6C6");
            ToolTip.SetTip(resumo, string.Join("\n", passos.Take(10).Select(s =>
                $"{s.Delay} ms   •   {StepsText[(int)s.Event]}   {s.Key}")) + (passos.Count > 10 ? "\n…" : ""));
        }
        int linha = 124;
        foreach (int i in indices)
        {
            int centro = linha + (passo - 34) / 2;
            var anteriores = copia?.PassosDaCopia(i);
            var destino = revisao != null && P.Keys[i].Type == Mode.Macro ? P.Macros.Find(m => m.Name == P.Keys[i].Value) : null;
            Celula(NomeBotao(i), 30, centro, 110);
            Celula(NomeAtribuicao(leitura.Perfil.Botao(i)), 145, anteriores == null ? centro : linha - 2, 164);
            Celula(NomeAtribuicao(P.Keys[i]), 323, destino == null ? centro : linha - 2, 237);
            if (anteriores != null) Esperas(145, linha + 25, 164, anteriores, true);
            if (destino != null) Esperas(323, linha + 25, 237, destino.Steps, false);
            bool marcado = ((revisao?.Pedido.Botoes ?? 0) & (1 << i)) != 0;
            string acao = !marcado ? T("Local only", "Somente local") :
                revisao!.Gravar ? T("Apply", "Aplicar") : T("Use copy", "Usar cópia");
            Celula(acao, 572, centro, 125).Foreground = marcado ? Brushes.White : Brush.Parse("#FFB39D");
            linha += passo;
            At(painel, Rule(Brush.Parse("#383838")), 20, linha - 1, 686, 1);
        }

        void Aviso(string mensagem)
        {
            var texto = Put(painel, mensagem, 22, y, 682, 46);
            texto.TextWrapping = TextWrapping.Wrap;
            texto.Foreground = Brush.Parse("#FFB39D");
        }
        var manter = Btn(T("Keep unchanged", "Manter como está"), EndDialog);
        manter.Name = "KeepBindings";
        At(painel, manter, revisao == null ? 521 : 320, altura - 56, 185, 34);
        if (revisao == null)
        {
            Aviso(erro ?? T("These assignments are protected or unavailable on the mouse. Check them in Buttons.",
                "Estas funções estão protegidas ou indisponíveis no mouse. Confira a aba Botões."));
            return;
        }

        bool reconhecida = copia == null, aceito = false;
        var gravar = Btn(revisao.Gravar ? T("Apply to mouse", "Aplicar no mouse") : T("Use copy", "Usar cópia"), () =>
        {
            if (!aceito || !reconhecida || !Modal.IsVisible || confirmandoUsb != leitura.Alvo) return;
            if (consultandoBateria || ocupadoPerfil) return;
            EndDialog();
            if (automatico != fila || fila.Perfil != P || perfilLido != leitura || !fila.RevisaoAtual(revisao.Pedido))
            {
                Toast(T("Profile or copy changed. Review again.", "O perfil ou a cópia mudou. Confira os botões novamente."));
                return;
            }
            _ = EnviarEdicoesAsync(revisao);
        });
        gravar.Name = "ApplyBindings";
        gravar.IsEnabled = false;
        At(painel, gravar, 521, altura - 56, 185, 34);
        if (copia != null)
        {
            var nomes = Put(painel, T("Last local copy • ", "Última cópia local • ") + copia.Nomes, 22, y, 682, 22);
            ToolTip.SetTip(nomes, copia.Nomes);
            var reconhecer = Check(T("I recognize this copy. The mouse cannot return the events.",
                "Reconheço esta cópia. O mouse não permite conferir os eventos."), false, valor =>
            {
                reconhecida = valor;
                gravar.IsEnabled = reconhecida && aceito;
            });
            reconhecer.Name = "RecognizeBindings";
            At(painel, reconhecer, 21, y + 22, 682, 32);
            y += 58;
        }
        Aviso(revisao.SubstituirBanco
            ? T("Replacing the macro bank can erase inactive macros. Keep the mouse connected.",
                "Substituir o banco pode apagar macros inativas. Mantenha o mouse conectado.")
            : revisao.Gravar ? T("Only the links will change. The macro bank will not be rewritten.",
                "Só os vínculos serão alterados. O banco de macros será mantido.")
            : T("The profile matches the local copy. Only the assignments will be checked.",
                "O perfil coincide com a cópia local. Os vínculos serão conferidos sem gravar."));
        var permitir = Check(revisao.ComMacros
            ? T("Allow these macros and future edits to assigned macros in this profile.",
                "Permitir estas macros e as próximas edições das macros atribuídas neste perfil.")
            : T("Remove these macro links and restore the listed actions.",
                "Remover estes vínculos de macro e aplicar as funções indicadas."), false, valor =>
        {
            aceito = valor;
            gravar.IsEnabled = reconhecida && aceito;
        });
        permitir.Name = "AllowBindings";
        At(painel, permitir, 21, y + 48, 682, 32);
        if (revisao.ComMacros)
            Put(painel, T("Permission ends on profile change, pause or disconnect.",
                "A autorização termina ao trocar de perfil, pausar ou desconectar."), 23, y + 82, 680, 22, 12);
    }
}

using System.Runtime.InteropServices;

namespace M999;

// Reprodução local de uma sequência revisada. Não lê dispositivos de entrada,
// não registra atalhos globais e não configura a memória de macros do receptor.
internal static class MacroLinux
{
    internal readonly record struct Acao(int Espera, int Tipo, int Codigo, int Valor);
    private const int Tecla = 1, Relativo = 2, Botao = 272;
    private const string Lib = "libevdev.so.2";

    [DllImport(Lib)] private static extern nint libevdev_new();
    [DllImport(Lib)] private static extern void libevdev_free(nint dev);
    [DllImport(Lib)] private static extern void libevdev_set_name(nint dev, string nome);
    [DllImport(Lib)] private static extern int libevdev_enable_event_code(nint dev, int tipo, int codigo, nint dados);
    [DllImport(Lib)] private static extern int libevdev_event_code_from_name(int tipo, string nome);
    [DllImport(Lib)] private static extern int libevdev_uinput_create_from_device(nint dev, int modo, out nint saida);
    [DllImport(Lib)] private static extern int libevdev_uinput_write_event(nint saida, int tipo, int codigo, int valor);
    [DllImport(Lib)] private static extern void libevdev_uinput_destroy(nint saida);

    private static int Codigo(string tecla)
    {
        string nome = tecla.ToUpperInvariant();
        if (nome is "LB" or "RB" or "MB" or "BACKWARD" or "FORWARD")
            return nome switch { "LB" => 272, "RB" => 273, "MB" => 274, "BACKWARD" => 275, _ => 276 };
        string codigo = nome switch
        {
            "RETURN" => "ENTER", "BACK" => "BACKSPACE", "ESCAPE" => "ESC", "PRIOR" => "PAGEUP",
            "NEXT" => "PAGEDOWN", "CAPITAL" => "CAPSLOCK", "LWIN" => "LEFTMETA", "RWIN" => "RIGHTMETA",
            "TAB" or "SPACE" or "ENTER" or "LEFTCTRL" or "RIGHTCTRL" or "LEFTALT" or "RIGHTALT" or
            "LEFTSHIFT" or "RIGHTSHIFT" or "INSERT" or "HOME" or "DELETE" or "END" or "LEFT" or
            "RIGHT" or "UP" or "DOWN" or "PAGEUP" or "PAGEDOWN" or "CAPSLOCK" => nome,
            ['D', >= '0' and <= '9'] => nome[1..],
            [>= 'A' and <= 'Z'] or [>= '0' and <= '9'] => nome,
            ['F', ..] when int.TryParse(nome[1..], out int f) && f is >= 1 and <= 12 => "F" + f,
            _ => throw new InvalidDataException("Tecla não reconhecida na macro • " + tecla)
        };
        int valor = libevdev_event_code_from_name(Tecla, "KEY_" + codigo);
        if (valor <= 0) throw new InvalidDataException("Tecla indisponível no Linux • " + tecla);
        return valor;
    }

    internal static List<Acao> Preparar(Sequence macro)
    {
        Store.Validate(macro);
        List<Acao> acoes = [];
        HashSet<int> pressionadas = [];
        foreach (var passo in macro.Steps)
        {
            int antes = macro.DelayAfter ? 0 : passo.Delay;
            switch (passo.Event)
            {
                case Stroke.Wait:
                    acoes.Add(new(passo.Delay, 0, 0, 0));
                    break;
                case >= Stroke.MoveLeft and <= Stroke.MoveDown:
                    int eixo = passo.Event is Stroke.MoveUp or Stroke.MoveDown ? 1 : 0;
                    int sentido = passo.Event is Stroke.MoveLeft or Stroke.MoveUp ? -1 : 1;
                    acoes.Add(new(antes, Relativo, eixo, sentido * int.Parse(passo.Key)));
                    break;
                default:
                    int codigo = Codigo(passo.Key);
                    bool soltar = passo.Event == Stroke.Up;
                    if (soltar ? !pressionadas.Remove(codigo) : !pressionadas.Add(codigo))
                        throw new InvalidDataException("Confira a ordem de pressionar e soltar • " + passo.Key);
                    acoes.Add(new(antes, Tecla, codigo, soltar ? 0 : 1));
                    if (passo.Event == Stroke.Click)
                    {
                        acoes.Add(new(15, Tecla, codigo, 0));
                        pressionadas.Remove(codigo);
                    }
                    break;
            }
            if (macro.DelayAfter && passo.Event != Stroke.Wait && passo.Delay > 0)
                acoes.Add(new(passo.Delay, 0, 0, 0));
        }
        if (pressionadas.Count > 0) throw new InvalidDataException("Falta soltar uma tecla ou botão no fim da macro.");
        if (!acoes.Any(a => a.Tipo != 0)) throw new InvalidDataException("Inclua pelo menos uma ação.");
        return acoes;
    }

    private sealed class Saida : IDisposable
    {
        private nint saida;
        internal Saida(bool mouse, List<Acao> acoes)
        {
            nint dev = libevdev_new();
            if (dev == 0) throw new IOException("Falha ao preparar a macro no Linux.");
            try
            {
                libevdev_set_name(dev, mouse ? "M999 macro mouse" : "M999 macro keyboard");
                void Incluir(int tipo, int codigo)
                {
                    if (libevdev_enable_event_code(dev, tipo, codigo, 0) < 0)
                        throw new IOException("Ação indisponível no Linux.");
                }
                if (mouse)
                {
                    Incluir(Relativo, 0);
                    Incluir(Relativo, 1);
                    for (int i = Botao; i <= Botao + 4; i++) Incluir(Tecla, i);
                }
                else
                {
                    // O Linux reconhece o teclado virtual pelo conjunto de teclas.
                    foreach (int k in Enumerable.Range(1, 31).Concat(acoes.Where(a => a.Tipo == Tecla &&
                        a.Codigo < Botao).Select(a => a.Codigo)).Distinct()) Incluir(Tecla, k);
                }
                // LIBEVDEV_UINPUT_OPEN_MANAGED encerra o descritor junto com a saída.
                if (libevdev_uinput_create_from_device(dev, -2, out saida) < 0)
                    throw new IOException("Sem acesso à reprodução local em /dev/uinput. A prévia continua disponível.");
            }
            finally { libevdev_free(dev); }
        }

        internal void Emitir(Acao acao)
        {
            if (libevdev_uinput_write_event(saida, acao.Tipo, acao.Codigo, acao.Valor) < 0 ||
                libevdev_uinput_write_event(saida, 0, 0, 0) < 0)
                throw new IOException("O Linux interrompeu a reprodução.");
        }

        public void Dispose()
        {
            if (saida != 0) libevdev_uinput_destroy(saida);
            saida = 0;
        }
    }

    internal static async Task Reproduzir(List<Acao> acoes, CancellationToken parar, Action<int> contagem,
        Action<Acao>? teste = null)
    {
        parar.ThrowIfCancellationRequested();
        bool Mouse(Acao a) => a.Tipo == Relativo || a.Codigo >= Botao;
        using var mouse = teste == null && acoes.Any(Mouse) ? new Saida(true, acoes) : null;
        using var teclado = teste == null && acoes.Any(a => a.Tipo == Tecla && !Mouse(a)) ? new Saida(false, acoes) : null;
        void Emitir(Acao a)
        {
            if (teste != null) teste(a);
            else (Mouse(a) ? mouse : teclado)!.Emitir(a);
        }
        if (teste == null)
            for (int n = 3; n > 0; n--)
            {
                contagem(n);
                await Task.Delay(1000, parar);
            }
        contagem(0);
        HashSet<int> pressionadas = [];
        try
        {
            foreach (var a in acoes)
            {
                await Task.Delay(a.Espera, parar);
                parar.ThrowIfCancellationRequested();
                if (a.Tipo == 0) continue;
                if (a.Tipo == Tecla && a.Valor == 1) pressionadas.Add(a.Codigo);
                Emitir(a);
                if (a.Tipo == Tecla && a.Valor == 0) pressionadas.Remove(a.Codigo);
            }
            if (teste == null) await Task.Delay(75, parar);
        }
        finally
        {
            foreach (var codigo in pressionadas)
                try { Emitir(new(0, Tecla, codigo, 0)); } catch (IOException) { }
        }
    }
}

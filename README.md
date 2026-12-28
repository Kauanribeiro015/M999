<h1 align="center">M999 Ultra para Linux</h1>

<p align="center"><strong>3.0 Preview 5 em desenvolvimento</strong> · Linux x86-64 · USB e 2,4 GHz</p>

<p align="center">
  <a href="#como-executar">Como executar</a> ·
  <a href="#arquivos-do-windows">Arquivos do Windows</a> ·
  <a href="#primeira-conexão">Primeira conexão</a> ·
  <a href="#intervalos-das-macros">Testes no mouse</a> ·
  <a href="GUIA.md">Guia completo</a>
</p>

Ajuste o DPI, personalize os botões e grave macros no **Redragon King Ultra M999** pelo Linux. Na bandeja do KDE, troque de perfil e acompanhe a bateria com o aplicativo minimizado. O aplicativo é desenvolvido em C# com Avalonia e testado no CachyOS com KDE Plasma e Wayland.

[![Aba Botões com o botão lateral destacado e a macro Movimento configurada para duas repetições](Previews/M999-Voltar.png)](GUIA.md#funções-dos-botões)

| [Macros](GUIA.md#salvar-e-editar-macros) | [Outros ajustes](GUIA.md#dpi-do-sensor-0070) | [Desempenho](GUIA.md#recursos-locais-e-desempenho) |
| :---: | :---: | :---: |
| [![Editor da macro Movimento](Previews/M999-Macro-Editor.png)](Previews/M999-Macro-Editor.png) | [![Cinco níveis de DPI e quatro taxas USB](Previews/M999-Niveis.png)](Previews/M999-Niveis.png) | [![Suspensão, debounce e iluminação da base](Previews/M999-Desempenho.png)](Previews/M999-Desempenho.png) |
| Ações, pausas e repetições | DPI e taxa de 125 a 1000 Hz | Suspensão, clique e luz da base |

*As quatro telas mostram o simulador em português. Clique nas miniaturas para ampliar.*

## Arquivos do Windows

A Preview 5 permite [trocar perfis e macros com o aplicativo da Redragon](GUIA.md#importar-do-windows). Use os ícones de importar e exportar que já ficam na barra lateral e na aba **Macros**.

| Quero guardar | Opção ao exportar | Exemplo |
| --- | --- | --- |
| Perfil completo do Linux, com macros e vínculos | **Linux (.json)** na barra lateral | Backup para restaurar no M999 Linux |
| DPI, frequência, desempenho e botões compatíveis | **Windows (.json)** na barra lateral | [Perfil de 800 DPI e 500 Hz](Exemplos/TesteM999.windows.json) |
| Uma sequência para levar ao Windows | **Windows (.mac)** na aba Macros | [Movimento](Exemplos/Movimento.mac) |

As macros vão em arquivos separados. Se um botão precisar voltar à função padrão na cópia para Windows, o aplicativo mostra qual é e pede sua confirmação. O perfil original fica intacto. A importação pela interface da Redragon no Windows ainda precisa ser testada.

## Recursos da Preview 4

- **Perfis no mouse.** Com a gravação automática ativa, selecionar um perfil na janela ou na bandeja aplica os ajustes compatíveis. Ao abrir ou reconectar, o app começa lendo o mouse.
- **Início com o KDE.** Com o [início automático configurado](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde), o M999 pode abrir direto na bandeja. Se o mouse estiver dormindo, mova o ponteiro para retomar a leitura.
- **Bateria na bandeja.** O indicador acompanha a carga na base e a troca entre cabo e receptor. Em 2,4 GHz, as consultas periódicas param quando o mouse está em repouso fora da base.
- **Pausas corrigidas.** A macro de exemplo agora espera cerca de 480 ms antes de voltar e 100 ms para começar a próxima repetição. A correção preserva as sequências salvas no computador.

## Como executar

**Pacote portátil.** Extraia `M999-3.0-preview5-Linux-x64.tar.gz` e execute `./M999` na pasta extraída. O pacote já inclui o .NET. Para experimentar com dados separados, siga o [teste no simulador](GUIA.md#testar-os-exemplos). Para adicionar o aplicativo ao menu do KDE, execute `./instalar.sh` como usuário comum. Quem já tem uma instalação deve seguir as [instruções de reinstalação](LEIA-ME.txt).

Para compilar a partir do código-fonte, use **Git** e o **SDK .NET 10** no Linux x86-64. A primeira execução baixa as dependências do NuGet. O simulador permite conhecer a interface sem enviar comandos ao mouse.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
dotnet run --project M999.csproj -- --simulador
```

Para usar o M999 físico, encerre o simulador, inclusive na bandeja. Na mesma pasta, execute

```bash
dotnet run --project M999.csproj -- --real
```

Para gerar o pacote portátil com o runtime incluído, execute `bash Linux/publicar.sh`. O script cria uma pasta e um arquivo `.tar.gz` em `Pacotes/`. Veja as [instruções do pacote](LEIA-ME.txt).

## Primeira conexão

1. Escolha **uma conexão por vez**. Pelo cabo, ligue o mouse diretamente ao PC. Sem fio, coloque a chave em 2,4 GHz e conecte o receptor ao PC ou à base.
2. Na engrenagem, escolha **Language → Português (Brasil)**. Pressione **F8** para mostrar as ferramentas de conexão. Se aparecer **Sem acesso**, consulte as [permissões USB](GUIA.md#permissão-temporária). Execute o aplicativo como usuário comum.
3. Confirme o dispositivo e use **Ler do mouse** para conferir o perfil. **F7** consulta a bateria. Para enviar as próximas edições, siga o [guia de gravação automática](GUIA.md#gravação-automática-e-memória-do-mouse). Pressione **F8** outra vez para ocultar as ferramentas.

A Preview 4 foi testada na revisão **0104** com o receptor Telink `320f:226f` e o cabo direto EVISION `320f:22a4`. Outros modelos podem compartilhar esses códigos. Esta versão não oferece conexão direta por Bluetooth, pareamento ou atualização de firmware.

## Intervalos das macros

A [macro Movimento](Exemplos/Movimento-M999.json) desloca o ponteiro 80 unidades à direita e depois volta ao ponto de partida. A tabela mostra os tempos entre os movimentos recebidos no KDE Wayland com o **M999 físico**, em uma rodada de uma repetição e outra de duas.

| Intervalo | Configurado | Cabo USB | Receptor 2,4 GHz |
| --- | ---: | ---: | ---: |
| Ida até a volta, uma repetição | 480 ms | 480 ms | 480 ms |
| Primeira ida até a volta, duas repetições | 480 ms | 480 ms | 479,8 ms |
| Entre o fim do primeiro ciclo e o início do segundo | 100 ms | 101,1 ms | 101,1 ms |
| Segunda ida até a volta | 480 ms | 479 ms | 479,9 ms |

Nos dois testes, a janela recebeu a pressão e a soltura de **Voltar** e **Avançar** após a restauração. A releitura confirmou os 213 bytes originais de ajustes e botões. A medição começa no primeiro movimento.

> [!IMPORTANT]
> A gravação de macros exige autorização separada e pode substituir eventos inativos que o aplicativo não consegue recuperar. Para atualizar uma macro enviada antes da correção, confira a cópia local e [salve a atribuição novamente](GUIA.md#salvar-e-editar-macros).

## Projeto

[Guia de uso](GUIA.md) · [Iniciar com o KDE](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde) · [Compilar e testar](GUIA.md#compilar-e-testar) · [Referências técnicas](GUIA.md#referências-técnicas) · [Licenças das bibliotecas](Licencas/)

Projeto independente, sem vínculo com a Redragon. As marcas e artes pertencem aos respectivos titulares.

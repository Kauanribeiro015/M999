<h1 align="center">M999 Ultra para Linux</h1>

<p align="center"><strong>3.0 estável</strong> · Linux x86-64 · USB e 2,4 GHz</p>

<p align="center">
  <a href="https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.0"><strong>Baixar a versão 3.0</strong></a> ·
  <a href="#como-executar">Como executar</a> ·
  <a href="#perfis-e-macros">Perfis e macros</a> ·
  <a href="#primeira-conexão">Primeira conexão</a> ·
  <a href="#intervalos-das-macros">Testes no mouse</a> ·
  <a href="GUIA.md">Guia completo</a>
</p>

Ajuste o DPI, personalize os botões e grave macros no **Redragon King Ultra M999** pelo Linux. Troque de perfil na lista da janela e acompanhe a bateria na bandeja do KDE com o aplicativo minimizado. O aplicativo é desenvolvido em C# com Avalonia e testado no CachyOS com KDE Plasma e Wayland.

[![Aba Botões com o botão lateral destacado e a macro Movimento configurada para duas repetições](Previews/M999-Voltar.png)](GUIA.md#funções-dos-botões)

| [Macros](GUIA.md#salvar-e-editar-macros) | [Outros ajustes](GUIA.md#dpi-do-sensor-0070) | [Desempenho](GUIA.md#recursos-locais-e-desempenho) |
| :---: | :---: | :---: |
| [![Editor da macro Movimento](Previews/M999-Macro-Editor.png)](Previews/M999-Macro-Editor.png) | [![Cinco níveis de DPI e quatro taxas USB](Previews/M999-Niveis.png)](Previews/M999-Niveis.png) | [![Suspensão, debounce e iluminação da base](Previews/M999-Desempenho.png)](Previews/M999-Desempenho.png) |
| Ações, pausas e repetições | DPI e taxa de 125 a 1000 Hz | Suspensão, clique e luz da base |

*As quatro telas mostram o simulador em português. Clique nas miniaturas para ampliar.*

[Ver a 3.0 em uso no CachyOS](Previews/M999-3.0-CachyOS.png) · [Baixar a comparação das quatro abas em HTML](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/Comparacao-M999-3.0.html) · [Consultar os testes](docs/VALIDACAO-3.0.md)

## Perfis e macros

O aplicativo configura o M999 diretamente no Linux. O programa da Redragon para Windows é a referência de aparência e funcionamento. O uso diário dispensa o executável original.

A [janela principal](Previews/M999-Perfil-Parcial.png) mantém as quatro abas do original. O menu da bandeja traz **Configurações**, **Sobre** e **Sair**. A tecla **F8** mostra ou oculta as ferramentas do Linux. [Veja a comparação com o programa da Redragon](docs/VALIDACAO-3.0.md).

- **Botões** mantém a seleção em vermelho enquanto você escolhe a função. O disquete salva a atribuição. Com a gravação de ajustes ativa, você pode [autorizar o primeiro envio de uma macro](GUIA.md#salvar-e-editar-macros) nessa mesma tela.
- **Perfis** mantém o perfil atual ao criar ou duplicar outro. Selecione o novo perfil na lista para aplicá-lo. Com a gravação automática ativa, confirmar a restauração ou a exclusão também aplica o perfil resultante.
- **Macros** compartilha as novas sequências entre os perfis. Os botões atribuídos e as permissões de envio continuam separados. As macros antigas e importadas continuam locais. Use **+** e **OK** para criar. Clique em **REC** para gravar teclas e cliques dentro da janela. **STOP** insere os eventos e **Esc** cancela.
- **Exportar perfil** salva um arquivo JSON completo com ajustes, macros e atribuições. **Exportar macro** sugere `.mac` quando o nome e cada passo são preservados. Nos demais casos, salva em JSON. O [guia de arquivos](GUIA.md#importar-do-windows) explica os formatos opcionais disponíveis com **F8**.

Na [comparação da 3.0](docs/VALIDACAO-3.0.md), o executável original rodou no Wine com um receptor virtual que reproduziu respostas do M999 físico. O teste cobriu a troca de perfil e a gravação de uma macro. A validação em Windows nativo com o mouse conectado continua em aberto.

## Uso diário

- **Perfis no mouse.** Escolha um perfil na lista para aplicar os ajustes compatíveis e as macros já autorizadas. Basta uma aprovação por perfil na mesma sessão de gravação automática. A troca pela lista funciona com o F8 oculto. Para uma macro nova ou protegida, use [F8 → Revisar botões](GUIA.md#revisar-botões-ao-trocar-de-perfil). O menu de perfis da bandeja também fica no **F8**. Ao abrir ou reconectar, o app começa lendo o mouse.
- **Início com o KDE.** Com o [início automático configurado](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde), o M999 pode abrir direto na bandeja. Se o mouse estiver dormindo, mova o ponteiro para retomar a leitura.
- **Bateria na bandeja.** Passe o ponteiro sobre o ícone para conferir o nível e o horário da leitura. O indicador acompanha a troca entre cabo e receptor e atualiza a cada cinco segundos aproximadamente durante o uso ou a recarga. Se aparecer **Carga indisponível** após ligar o PC, mova o mouse e encaixe-o na base. O sinal de recarga pode chegar antes do percentual. O aplicativo [confere o nível automaticamente](GUIA.md#testar-a-bateria). Em 2,4 GHz, as consultas periódicas param quando o mouse está em repouso fora da base.
- **Recarga na base.** Se a base indicar recarga antes de informar o nível, uma resposta vazia isolada do receptor mantém a próxima tentativa. No [teste com o mouse em 2,4 GHz](docs/VALIDACAO-PREVIEW-6.md#bateria-na-base-em-24-ghz), a bandeja acompanhou a entrada e a saída da base sem precisar de F7.
- **Intervalos das macros.** Nas novas sequências, a espera de cada linha vem depois da ação. As macros das prévias conservam os tempos originais.

## Como executar

**Pacote portátil para Linux x86-64** · [Versão 3.0.0](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.0)

1. Baixe o [pacote](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz) e o [arquivo SHA-256](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz.sha256) na mesma pasta. O pacote já inclui o .NET.
2. Nessa pasta, execute `sha256sum -c M999-3.0-Linux-x64.tar.gz.sha256`. Se o resultado for `OK`, extraia o pacote.
3. Abra a pasta extraída e execute `./M999`. Para adicionar o app ao menu do KDE, execute `./instalar.sh` como usuário comum. Se já houver uma instalação, siga as [instruções de reinstalação](LEIA-ME.txt).

[Experimentar com dados separados](GUIA.md#testar-os-exemplos) · [Continuar em outro PC ou em outra conta](CONTINUAR.md#retomar-em-outro-pc-ou-em-outra-conta)

Para compilar e abrir com o **mouse real**, use **Git** e o **SDK .NET 10** no Linux x86-64. A primeira execução baixa as dependências do NuGet. Encerre outra instância do M999, inclusive na bandeja, antes de trocar de compilação.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
dotnet run --project M999.csproj -- --real
```

Para testar apenas a interface, o mesmo programa oferece um modo opcional com dados fictícios. Para isolar as preferências desse teste, execute em Bash

```bash
env XDG_CONFIG_HOME="$(mktemp -d)" dotnet run --project M999.csproj -- --simulador
```

Para gerar o pacote portátil com o runtime incluído, execute `bash Linux/publicar.sh`. O script cria uma pasta e um arquivo `.tar.gz` em `Pacotes/`. Veja as [instruções do pacote](LEIA-ME.txt).

## Primeira conexão

1. Escolha **uma conexão por vez**. Pelo cabo, ligue o mouse diretamente ao PC. Sem fio, coloque a chave em 2,4 GHz e conecte o receptor ao PC ou à base.
2. Pressione **F8**. Na engrenagem, abra **Language and connection**, escolha **Português (Brasil)** e confirme em **OK**. Se aparecer **Sem acesso**, consulte as [permissões USB](GUIA.md#permissão-temporária). Execute o aplicativo como usuário comum.
3. Confirme o dispositivo e use **Ler do mouse** para conferir o perfil. **F7** consulta a bateria. Para enviar as próximas edições, siga o [guia de gravação automática](GUIA.md#gravação-automática-e-memória-do-mouse). Pressione **F8** outra vez para ocultar as ferramentas.

As Previews 5 e 6 foram testadas na revisão **0104** com o receptor Telink `320f:226f` e o cabo direto EVISION `320f:22a4`. Outros modelos podem compartilhar esses códigos. Esta versão não oferece conexão direta por Bluetooth, pareamento ou atualização de firmware.

## Intervalos das macros

**Troca de perfis na Preview 6.** Depois de autorizar dois perfis com a macro Movimento em Voltar, você pode alternar entre pausas de 480 e 960 ms pela lista. [Veja as medições e as condições da troca](docs/VALIDACAO-PREVIEW-6.md#medições-no-m999-físico). Pausar, reler o perfil manualmente, desconectar ou fechar o app encerra as autorizações.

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

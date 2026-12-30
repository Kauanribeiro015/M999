# M999 Ultra para Linux · 3.0 Preview 6

## Interface original do M999 · 29/12/2026

O instalador da Redragon fornecido pelo usuário contém o pacote `app.7z`. A comparação usou os arquivos de interface desse pacote. O instalador e os executáveis do fabricante ficam fora do projeto.

| Referência no instalador | Resultado no Linux |
| --- | --- |
| `Skin/main.xml` | Janela de 1000 × 640. O texto das abas inativas usa #CACACA. O texto da aba selecionada e da aba sob o ponteiro fica branco. |
| `Skin/XML/CustomControlXML/DeviceProfile.xml` | Seletor de perfil, botão de adição, quatro abas de 187 × 35, nome editável e cinco ações na base da lateral. |
| `Skin/menu.xml` e `Skin/lan_en.xml` | O menu padrão tem Settings, About e Exit nessa ordem. Em português, Configurações, Sobre e Sair. |
| Imagens de `Skin/` | Os 132 PNG das subpastas de `Assets/` têm os mesmos pixels dos arquivos correspondentes. O ícone do aplicativo foi excluído dessa contagem. |

## Comparação lado a lado

Em 29/12/2026, o executável original da Redragon rodou no Wine em uma sessão gráfica isolada, sem acesso ao USB. O comparativo local reúne 20 pares de capturas em inglês. As imagens do instalador e o executável ficaram fora do repositório.

**Como interpretar as telas.** A abertura normal exibiu o [aviso de dispositivo ausente](../Previews/M999-ausente.png). Na cópia de teste, deslocamos o aviso para fora da janela e alternamos qual painel do layout aparecia primeiro. O executável permaneceu idêntico. A lateral do original podia continuar com Botões em vermelho enquanto outro painel estava à vista. A bateria de 70% e os valores sem conexão vinham do layout. As telas de demonstração do Linux também usaram um perfil isolado.

| Ação | Resultado |
| --- | --- |
| Selecionar botões | As áreas dos dois botões principais coincidem com os pixels de alfa não nulo dos destaques. A roda e os laterais usam as áreas retangulares do original. Conferimos os cinco destaques, a prioridade nas sobreposições e 18 pontos de borda. Em (277, 114) da imagem do mouse, o clique agora seleciona o botão esquerdo. |
| Criar, copiar, restaurar ou excluir um perfil | O [diálogo de confirmação](../Previews/06-Adicionar-perfil.png) mede 500 × 300. **OK** fica à esquerda de **Cancelar**. O nome de uma cópia é gerado no Linux e pode ser editado pelo lápis. A lista usa linhas de 30 pixels. |
| Editar macros | O [editor](../Previews/M999-Macro-Editor.png) usa três colunas iguais. O campo de espera fica vazio até selecionar uma macro. O botão **+** abre uma [confirmação](../Previews/03-Adicionar-macro.png). Cancelar preserva o texto. |
| Guardar uma macro | Para oferecer `.mac`, o Linux codifica e relê a sequência em memória. Se uma ação, espera ou nome mudar, ou a codificação for incompatível, a exportação usa o JSON completo. Os perfis continuam em JSON com suas atribuições. |
| DPI e desempenho | Conferimos os cinco níveis, a posição dos seletores, o atalho do ponteiro, as quatro taxas e a ordem das opções de suspensão, debounce e luz. O atalho do ponteiro usa o painel do KDE. |
| Engrenagem, Sobre e desconexão | A [engrenagem](../Previews/06-Configuracoes.png) usa uma janela de 630 × 500. O idioma fica em **F8 → engrenagem → Idioma e conexão**. Sobre identifica o projeto independente. No aviso de ausência, **OK** minimiza e preserva a monitoração do USB. |

**Limite da comparação.** Sem o dispositivo no Wine, o original permitiu observar os diálogos e seletores, mas não concluiu a troca de perfis nem habilitou a gravação REC/STOP. A validação dessas operações no Linux está abaixo. Para confirmar equivalência completa, falta reproduzi-las no Windows com o M999 conectado, conferir a gravação efetiva dos ajustes e verificar se o programa oferece atualizações nesse estado. As fontes e a suavização de texto podem variar. O Linux conserva as confirmações de acesso e de gravação das macros.

### Pacote da revisão de interface

O SDK .NET 10.0.405 compilou sem erros nem avisos. Passaram **1.067 verificações** na árvore de desenvolvimento e a mesma suíte com a biblioteca extraída do pacote. O recorte de interface passou em **255 verificações**. Os testes automatizados usam transporte em memória.

Na instalação em uma pasta vazia, o atalho passou em `desktop-file-validate`. Pela janela, gravamos K e M com REC/STOP, criamos e copiamos um perfil, cancelamos uma exclusão, confirmamos outra e reabrimos o programa. Os quatro eventos da macro e as esperas de 50 ms permaneceram no perfil inicial.

**Sessão gráfica isolada.** Com Xvfb e `/var` vazio, a primeira abertura falhou tanto nesta compilação quanto na anterior. Ao disponibilizar o cache do Fontconfig do sistema em modo somente leitura, a janela abriu em três de três sessões novas. Em outras três sessões com `/var` vazio, executar `fc-match` e `fc-list` antes do M999 também permitiu abrir a janela nas três tentativas. O erro não se reproduziu no KDE do CachyOS. A causa interna da falha no ambiente isolado permanece em aberto.

No CachyOS com KDE, a atualização reabriu uma única instância. A conexão vinculada de 2,4 GHz leu o perfil, ativou a gravação de ajustes sem envio de macros e indicou **98% sem recarga** na janela e na bandeja. Os dois perfis e os dois atalhos permaneceram idênticos byte a byte. Nenhum ajuste foi enviado ao mouse nessa comparação. As medições físicas de troca de macros e da base a seguir foram feitas em revisões anteriores da Preview 6.

```text
821a68d15f907a0252e4dac6d90def3178857d1a21937f18ba1c1e11edae6083  M999-3.0-preview6-Linux-x64.tar.gz
```

## Troca de perfis com macros

Quando uma macro ainda não tem aprovação no perfil de destino, a seleção pode aplicar o DPI enquanto Voltar mantém a ação anterior. Depois da primeira aprovação em cada perfil, basta alternar pela lista na mesma sessão. A [janela padrão](../Previews/M999-Perfil-Parcial.png) conserva o desenho da Redragon. Somente [com F8 ativo](../Previews/M999-Perfil-F8.png) a janela e a bandeja oferecem [Revisar botões](../GUIA.md#revisar-botões-ao-trocar-de-perfil).

### Medições no M999 físico

**A troca automática funcionou por cabo e em 2,4 GHz.** Em 29/12/2026, autorizamos os perfis A e B uma vez em cada conexão. Com a gravação automática de ajustes ativa, as rodadas 3 e 4 usaram apenas a lista da janela, com F8 oculto. A mudança de intervalo ocorreu sem nova confirmação.

| Conexão | 1. Aprovar A | 2. Aprovar B | 3. Selecionar A | 4. Selecionar B |
| --- | ---: | ---: | ---: | ---: |
| EVISION 0104 · cabo USB direto | 480,0 ms | 960,0 ms | 481,0 ms | 960,0 ms |
| Telink 0104 · receptor de 2,4 GHz | 480,0 ms | 960,0 ms | 480,0 ms | 960,0 ms |

**Comparação com a compilação anterior.** Antes da mudança, o aplicativo descartava a autorização ao sair do perfil. Na seleção de um perfil ainda sem autorização, o teste anterior mediu 480,0 ms nas duas conexões. Após a revisão, mediu 960,0 ms pelo receptor e 959,9 ms pelo cabo. A revisão continua disponível para perfis novos e vínculos protegidos.

O ensaio usou a biblioteca do pacote Linux da troca automática, com perfis temporários. A automação acionou os controles do Avalonia fora da tela. O M999 físico recebeu os comandos USB. O usuário autorizou o ensaio na janela de teste e acionou os botões. Cancelar a primeira revisão preservou a função original de Voltar. A automação abriu a revisão novamente e confirmou cada perfil uma vez.

Os perfis usaram a mesma macro **Movimento** no mesmo índice, com uma repetição. A diferença entre as sequências era a pausa entre a ida e a volta. Uma janela separada no KDE Wayland mediu um par de movimentos por etapa, de +80 e −80 unidades no eixo horizontal, descartando movimentos fora desse padrão. A sequência executada foi identificada pelo intervalo, pois o vínculo lido permaneceu `71 00 01` nos dois perfis.

**Restauração.** Somente os três bytes da atribuição de Voltar mudaram na tabela de botões. O teste manteve 800 DPI, 1.000 Hz e debounce de 6 ms. Em cada conexão, Voltar e Avançar voltaram a responder ao pressionar e soltar. Uma nova consulta confirmou os 87 bytes de ajustes e os 126 de botões idênticos aos iniciais. O banco de eventos fica fora desses 213 bytes. A última macro de teste ficou sem vínculo e a gravação pode ter substituído macros inativas que o aparelho não permite recuperar.

### Como repetir

Os comandos abaixo repetem apenas a verificação em memória, com perfis de teste. Para medir a execução no aparelho, siga as [orientações do ensaio físico](../CONTINUAR.md#proposta-para-a-preview-6). Na raiz do código, use um terminal Bash com o SDK .NET 10.

```bash
area=$(mktemp -d)
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- "$area/troca" --so-troca
dotnet run --no-build --project Tests/Tests.csproj -- "$area/completa"
```

No CachyOS x86-64 com o SDK 10.0.405, a compilação terminou sem erros ou avisos. A suíte completa da Preview 6 passou em **1.021 verificações**, das quais **110** fazem parte do recorte de troca de perfis. A suíte inclui o menu em inglês e português, as cores das abas e a alternância do F8 com uma macro protegida.

Na primeira execução da suíte completa, a verificação de alternância entre eco e zero na base falhou. Uma repetição completa com os mesmos binários passou. A [investigação da bateria na base](#bateria-na-base-em-24-ghz) reproduziu a falha e registrou a correção.

### O que foi conferido em memória

| Ensaio | Resultado |
| --- | --- |
| Selecionar Trabalho pelo menu estendido da bandeja | Com F8 ativo, a dica identifica Voltar e preserva a bateria. A revisão abre com o envio bloqueado. Cancelar mantém a ação anterior. |
| Ocultar o F8 e mudar de aba | A lateral, a edição de Voltar e a bandeja mantêm a apresentação padrão. Atalhos antigos da bandeja ficam inativos. A pendência reaparece ao habilitar o F8, sem gravar. |
| Selecionar Jogo pela janela | O DPI passa de 800 a 1.600. A macro Movimento mantém o intervalo de 480 ms até o usuário reconhecer a cópia anterior e aceitar a troca para 960 ms. |
| Confirmar e editar | A transferência separa o botão do banco, envia os novos eventos e restabelece o vínculo. A cópia anterior fica no histórico. Uma edição posterior para 720 ms usa a autorização do mesmo perfil. |
| Voltar a um perfil autorizado | A lista com F8 oculto e o menu da bandeja recuperam a pausa aprovada para cada perfil. Ao trocar o DPI, o programa conserva a autorização. |
| Selecionar uma cópia idêntica | O novo perfil precisa de autorização própria. Uma vez autorizado, o app confere os vínculos sem regravar eventos idênticos. |
| Pausar e reativar | Uma sessão nova começa sem as permissões da anterior. A aprovação depende do perfil, da cópia local, dos passos e das funções de cada botão envolvido. |
| Voltar ao perfil padrão | A revisão permite restaurar Voltar. Os 213 bytes de ajustes e botões voltam ao estado inicial. Os eventos continuam no banco sem vínculo. |
| Alterar o perfil, perder a cópia, trocar o receptor ou detectar ajuste externo | A confirmação anterior perde a validade. Os testes também verificam vínculos compartilhados, posições ocultas e botões sem suporte. |

Os [testes](../Tests/TrocaMacros.cs) usam a janela do Avalonia e os comandos do menu nativo com o receptor e o cabo simulados. A conferência dos intervalos examina os bytes do transporte de teste. O mouse só devolve a tabela de vínculos e os ajustes.

### Pacote e bandeja

No ensaio anterior à troca automática, o [script de publicação](../Linux/publicar.sh) gerou o pacote portátil em uma cópia limpa. A instalação em uma pasta de usuário temporária preservou todos os arquivos, passou em `desktop-file-validate` e recusou uma segunda instalação na mesma pasta. O executável informou `M999 3.0.0-preview.6 • USB`.

Em uma sessão virtual do KWin com XWayland, um observador de teste no D-Bus conferiu o menu exportado. O executável instalado abriu no modo simulador, minimizou, voltou pelo ícone, mostrou os atalhos com F8 e recuperou as três opções originais ao ocultá-los. O menu **Sair** encerrou o processo. Uma janela com a biblioteca do pacote e o transporte em memória confirmou que uma macro pendente só aparece na bandeja com F8 ativo. O ensaio cobriu cabo e receptor simulados, sem gravar no mouse do usuário.

O SHA-256 abaixo identifica o pacote local com troca automática usado nas quatro rodadas por conexão. A suíte de 110 verificações de perfis também passou diretamente com a biblioteca desse pacote.

```text
0c635a61576c6e4e11671cf440d58caf18c321a7dad4cea8e8d879b08a233b53  M999-3.0-preview6-Linux-x64.tar.gz
```

### Bateria após reiniciar o CachyOS

Em 29/12/2026, o pacote acima, correspondente à revisão [f76f09f](https://github.com/Kauanribeiro015/M999/commit/f76f09f87df40f99e69a9750607fb7ac7a4e617a), substituiu a Preview 5 no CachyOS com KDE Plasma e Wayland. Os dois perfis, as preferências de início e as regras de acesso USB foram preservados. Antes de reiniciar, a bandeja mostrou 98% sem recarga.

Após a reinicialização do PC, o KDE iniciou uma única instância da Preview 6 em modo real e com a janela oculta. O serviço registrou a leitura do perfil do receptor Telink de 2,4 GHz, revisão 0104. Um verificador temporário observou a dica do ícone pelo D-Bus, sem enviar comandos ao mouse. O horário da resposta HID distingue uma leitura nova de um número em cache.

| Tempo desde o início do aplicativo | Estado da bandeja |
| ---: | --- |
| 1,69 s | Ícone registrado e leitura dos ajustes em andamento |
| 1,87 s | 98% sem recarga, resposta às 20h58min03s |
| 7,37 s | 98% sem recarga, nova resposta às 20h58min09s |

A leitura automática funcionou neste primeiro login sem precisar abrir a janela ou usar F7. O verificador removeu a própria entrada de início. O ensaio não cobriu a suspensão do PC nem a recarga na base.

### Bateria na base em 2,4 GHz

Em 29/12/2026, a investigação encontrou dois problemas. Os tempos de 35 e 55 segundos abaixo pertencem ao teste em memória.

1. **Falha intermitente do teste.** O temporizador de um segundo podia iniciar uma varredura antes do avanço do relógio de teste. Com uma varredura em curso, a sessão ignorava a solicitação seguinte. Ao provocar essa sobreposição em duas execuções, ambas registraram nove das dez consultas esperadas. Agora os testes com avanço manual em [BateriaBandeja.cs](../Tests/BateriaBandeja.cs) e [InicioAutomatico.cs](../Tests/InicioAutomatico.cs) controlam as varreduras. O aplicativo mantém o temporizador normal de [SessaoUsb.cs](../Usb/SessaoUsb.cs).
2. **Resposta vazia durante a recarga.** O receptor pode sinalizar recarga com o percentual ainda pendente e depois devolver uma cópia do pedido, chamada de eco. Em duas reproduções com a versão anterior, um eco aos 35 segundos eliminou a tentativa aos 55 segundos. [Automatico.cs](../Telas/Automatico.cs) agora preserva essa tentativa sem tratar o eco como medição. Dois ecos consecutivos devolvem o limite curto. Intercalar ecos e zeros mantém o máximo de oito tentativas em repouso, com intervalos de 5 segundos, 10 segundos e seis de 20 segundos.

**Validação automatizada.** A compilação terminou sem erros ou avisos. A suíte completa passou em **1.035 verificações**. As 15 repetições do recorte de bandeja passaram nas 88 verificações de cada execução. O recorte usa dados de teste e dispensa o aparelho.

```bash
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-bandeja
```

**M999 físico.** No CachyOS com KDE, a Preview 6 corrigida ficou na bandeja com a janela oculta. A observação passiva comparou cada resposta de bateria do receptor Telink 0104 com o horário e o estado na dica do ícone. Todas as dez respostas conferiram. O usuário confirmou que a luz de carga acendeu. A consulta foi automática durante todo o teste.

| Condição | Horários das respostas | Bandeja |
| --- | --- | --- |
| Na mesa | 21h08min13s e 21h08min19s | 98% sem recarga |
| Na base | 21h08min26s, 32s, 38s, 44s e 50s | 98% carregando |
| Fora da base | 21h08min56s, 21h09min02s e 21h09min09s | 98% sem recarga |

Após a última conferência, passaram 25 segundos sem novas respostas com o mouse parado. Neste ciclo físico o receptor informou o nível em todas as leituras. A sequência de eco e zero foi reproduzida em memória. A atualização preservou as configurações, os perfis, o início automático e as regras de acesso USB.

Pacote local testado e instalado sobre a Preview 6 anterior, com a correção da base.

```text
da9c8862bdfcb87b470eace76a4b81e99fe88f2a45f70d59ab65f9242c553fb9  M999-3.0-preview6-Linux-x64.tar.gz
```

### Testes adiados

Em 29/12/2026, o usuário decidiu deixar duas verificações pendentes.

- **Retomada do PC em 2,4 GHz.** Na BC-250, o CachyOS estava com `sleep.target` e `suspend.target` bloqueados. O bloqueio foi mantido e o PC permaneceu ligado. A bandeja indicou 98% sem recarga durante o uso normal. Falta confirmar o reconhecimento do receptor e uma nova resposta de bateria após uma suspensão real do computador.
- **Bluetooth.** A conexão direta ficou pendente. A Preview 6 permite ajustar os tempos de suspensão Bluetooth pelo cabo ou pelo receptor de 2,4 GHz. Ela ainda não se comunica diretamente com o mouse por Bluetooth.

A [comparação lado a lado](#comparação-lado-a-lado) registra os fluxos observados e o que depende do Windows com o dispositivo conectado.

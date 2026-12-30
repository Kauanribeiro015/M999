# M999 Ultra • Registro de validação da Preview 5

[Voltar ao guia de continuidade](../CONTINUAR.md) · [Fechamento no GitHub](https://github.com/Kauanribeiro015/M999/issues/1) · [Como repetir os testes](../GUIA.md#compilar-e-testar)

**Ambiente de referência** — CachyOS x86-64, KDE Plasma em Wayland, SDK .NET 10 e Avalonia 11.3.24. Aplicativo 3.0.0-preview.5. M999 físico de revisão USB 0104. Ensaios da Preview 5 em 28/12/2026 e conferência após inicialização em 29/12/2026.

Este registro reúne os resultados necessários para retomar o desenvolvimento sem expor os arquivos da instalação pessoal. As medições correspondem aos ensaios descritos e podem variar em outro mouse. As capturas em [Previews](../Previews/) ilustram a interface. As respostas USB físicas estão descritas nas seções de cada ensaio.

## Pacote final da Preview 5

O pacote para Linux x86-64 foi gerado em 29/12/2026 com o SDK .NET 10.0.405 e instalado no CachyOS. O programa e as configurações exibem **3.0 Preview 5**.

| Identificação | Valor |
| --- | --- |
| Revisão compilada | `29f470e1dff6abd177889b6160975a4caf11d3ad` |
| Arquivo | `M999-3.0-preview5-Linux-x64.tar.gz` |
| SHA-256 do arquivo | `194da21e6789927fe90cb4dbd8c73150b0bfae1777332c6a314c62d6bd25f1f0` |

### Teste no M999 físico em 2,4 GHz

A reinicialização completa do PC revelou a falha na [revisão anterior](#reinicialização-e-recarga-pendente). Para validar a correção na mesma sessão do KDE, o usuário desconectou e reconectou o cabo da base. O receptor enumerou novamente. O aplicativo extraído do pacote permaneceu oculto, em modo real e com o mesmo processo. A observação da interface USB durante este ensaio foi passiva. O aplicativo fez as consultas automáticas, sem F7.

| Hora local | Resultado do pacote corrigido |
| --- | --- |
| 16h36min22s | Primeira leitura de 94% sem recarga, em cerca de dois segundos. |
| 16h36min46s a 16h36min55s | Saída e retorno do receptor. O perfil voltou automaticamente. |
| 16h36min55s e 16h37min02s | Duas respostas vazias. O indicador retirou o percentual da conexão anterior. |
| 16h37min14s | A base confirmou a recarga. A bandeja aguardou o percentual sem exibir 0%. |
| 16h37min20s a 16h38min54s | Seis novas respostas com o nível ainda pendente. O mouse permaneceu parado na base. |
| 16h39min15s | A sétima consulta após o sinal de carga obteve **95% carregando**. O ícone e o menu mostraram esse valor no mesmo segundo. |
| 16h39min21s e 16h39min27s | Duas atualizações automáticas confirmaram o mesmo nível em recarga. |
| 16h39min33s | Após a retirada da base, a bandeja exibiu **95% sem recarga** e retomou as atualizações em uso. |
| 16h40min10s | A instalação atualizada iniciou pelo serviço do KDE com **95% sem recarga** em 2,03 s. |

Entre o primeiro sinal de carga e a resposta com nível válido decorreram **121 segundos**. Esse tempo é uma observação do aparelho. O agendamento depende da hora da resposta anterior e da varredura USB seguinte. As dez observações com percentual confirmaram 800 DPI e 1.000 Hz. O pacote final foi testado com o reinício do receptor e do aplicativo, sem uma segunda reinicialização completa do PC.

### Conferências de distribuição

- A compilação terminou sem erros ou avisos e a suíte automatizada passou em 911 verificações. O teste do mouse físico foi independente.
- A comparação de 18 capturas com os mesmos exemplos encontrou diferenças apenas nos tempos medidos ao digitar durante REC. O pacote também abriu as quatro abas e a engrenagem em uma sessão gráfica isolada, sem acesso a HID.
- A instalação limpa conferiu o atalho, a reabertura na mesma instância, a recusa de instalação duplicada, os três exemplos, a remoção e a reinstalação. Na migração, dois perfis fictícios e uma macro da Preview 4 mantiveram o arquivo de preferências idêntico.
- A instalação principal recebeu `M999.dll` e `LEIA-ME.txt`. Os 235 arquivos coincidiram com o pacote. Os perfis, as cópias dos ajustes, as regras de acesso USB e o início automático permaneceram intactos.

## O que foi verificado em cada etapa

| Etapa | Evidência | Alcance |
| --- | --- | --- |
| [Preview 4](https://github.com/Kauanribeiro015/M999/commit/bfbe43fb6fabc57fe4e4814eafb4cd3efe11de18) | Ensaios com o aparelho no cabo e no receptor | Base de comparação para desempenho, botões, troca de perfil, tempos de macro e repouso. |
| [Início da Preview 5](https://github.com/Kauanribeiro015/M999/commit/15a92c1c32d6d23ac5e6eac5253de5a39b3ffe44) | 852 verificações automatizadas e testes físicos independentes | Arquivos locais, seleção de perfil e execução de macros importadas nas duas conexões. |
| Revisões intermediárias da Preview 5 | 875 verificações após a revisão da interface e 883 após a mudança da frequência de leitura | Simulador, pacote portátil, comparação de respostas do aparelho e testes da bandeja. |
| [Código com a correção da base](https://github.com/Kauanribeiro015/M999/commit/74eeb90be72621ab26a8ad7c8681a944978a6ba5) | 888 verificações automatizadas, compilação sem erros nem avisos | A versão corrigida também foi instalada e testada na base. Os ensaios físicos anteriores não foram todos repetidos a cada alteração. |
| [Revisão de 29/12](#revisão-de-29-de-dezembro) | 898 verificações automatizadas, 18 leituras no KDE com o receptor físico, instalação limpa isolada e atualização em uso | Leitura de bateria ao parar o movimento, pausa durante uma consulta, preservação dos perfis e início do aplicativo. |
| [Reinicialização e recarga pendente](#reinicialização-e-recarga-pendente) | 911 verificações automatizadas, sem erros nem avisos na compilação | 13 verificações novas para o encaixe durante uma consulta, a recuperação do percentual e o limite das tentativas. |

Os totais são de execuções sucessivas da suíte. A suíte usa dispositivos simulados. Não se deve somar os totais nem atribuí-los ao mouse físico.

Em 29/12, a compilação de uma cópia limpa do código em `74eeb90` com o SDK 10.0.405 produziu zero avisos e zero erros. A execução completa de [Tests/Tests.csproj](../Tests/Tests.csproj) terminou novamente com 888 verificações aprovadas.

## Revisão de 29 de dezembro

**Antes da mudança.** Após ligar o PC, o programa reconheceu o receptor e leu o perfil. A bandeja ficou em “Carga indisponível” mesmo com movimento. Duas respostas de bateria do receptor 0104 repetiram o pedido, sem percentual. Na base, com a luz de recarga acesa, duas consultas independentes informaram 94% carregando. A versão anterior só atualizou a bandeja ao retirar o mouse e movê-lo novamente.

**O que mudou.** Após as tentativas iniciais sem nível, a aplicação pode fazer uma verificação adicional quando o movimento para por cerca de sete segundos. Uma segunda pausa dentro do mesmo intervalo não antecipa outra consulta. Se a resposta continuar vazia, a aplicação não inventa um percentual nem inicia consultas periódicas em repouso. O botão **Pausar** também passou a aceitar o clique durante uma consulta de bateria. Ele descarta a fila de gravação mesmo que a leitura termine depois.

**Teste no aparelho.** O pacote foi extraído e aberto na bandeja do KDE em modo real, com uma instância e o receptor de 2,4 GHz na porta vinculada. O perfil lido indicou 800 DPI e 1.000 Hz. A janela permaneceu oculta. O ícone e o menu concordaram nas 18 medições, sem F7.

| Hora local | Resposta da compilação nova |
| --- | --- |
| 10h56min17s | Primeira leitura de 94% sem recarga, cerca de 1,9 s após iniciar. |
| 10h57min34s | 94% carregando na base. |
| 10h57min40s e 10h57min46s | Duas atualizações automáticas durante a recarga. |
| 10h57min52s | Retorno a 94% sem recarga ao retirar o mouse. |
| 10h59min43s | Depois da instalação, o serviço do KDE iniciou a versão corrigida e mostrou 94% em 1,76 s. |

**Alcance.** Na hora do ensaio físico da compilação nova, o receptor já fornecia níveis válidos. A recuperação após ecos persistentes foi reproduzida em [BateriaBandeja.cs](../Tests/BateriaBandeja.cs). A falha do clique em Pausar foi reproduzida durante uma consulta por cabo em [InicioAutomatico.cs](../Tests/InicioAutomatico.cs). Ambos os casos falharam antes da mudança e passaram depois. O teste dessa compilação usou o serviço do KDE na sessão ativa, sem reiniciar o computador.

**Pacote e dados.** A instalação em ambiente isolado abriu pelo atalho, reutilizou a janela existente, recusou duplicação e preservou as preferências ao remover e reinstalar. A migração de dois perfis fictícios da Preview 4 com uma macro manteve o JSON idêntico. Na instalação principal foram substituídos somente `M999.dll` e `LEIA-ME.txt`. O instalador, os perfis, os atalhos e as regras de acesso foram conferidos. A captura de início no KDE foi atualizada da Preview 4 para a 5.

O arquivo `M999-3.0-preview5-Linux-x64.tar.gz` testado em 29/12 tem SHA-256 `90be540daf4fde51cb3325093418d3ce12d88febb890cc5aca48d044b651cc80`.

## Reinicialização e recarga pendente

No segundo início do CachyOS em 29/12, o KDE abriu sozinho uma instância oculta da revisão `85f042a`. O M999 leu o perfil em cerca de dois segundos pelo receptor 0104. O menu e o ícone ficaram sem percentual nos três minutos observados. Durante o uso posterior, cinco respostas observadas repetiram o pedido de bateria sem nível.

| Hora local | O que foi observado |
| --- | --- |
| 16h30min02s | Fim do movimento ao encaixar o mouse na base. O usuário confirmou que a luz acendeu. |
| 16h30min09s | A consulta automática recebeu sinal de carga com nível zero. A bandeja indicou “Carregando • Aguardando percentual”. |
| 16h30min34s, 16h30min54s e 16h31min24s | Consultas independentes da bateria ainda retornaram zero com sinal de recarga. |
| 16h32min04s | Uma consulta independente confirmou 94% carregando, cerca de 115 segundos após o primeiro sinal de carga. A bandeja da revisão anterior ainda aguardava o percentual. |
| 16h33min10s | Após a retirada da base, a bandeja recebeu 95% sem recarga. As consultas automáticas seguintes confirmaram o mesmo nível. |

A revisão anterior já tinha esgotado as tentativas curtas quando chegou o primeiro sinal de carga. A correção em [Automatico.cs](../Telas/Automatico.cs) inicia uma espera limitada ao receber esse sinal. A janela de tentativas automáticas termina após oito consultas sem nível, com intervalos de 5, 10 e depois 20 segundos. Uma leitura válida restaura a frequência normal. A mudança em [SessaoUsb.cs](../Usb/SessaoUsb.cs) preserva a pausa quando o movimento coincide com uma resposta vazia.

Os [testes de bandeja](../Tests/BateriaBandeja.cs) reproduzem a falha de espera e o caso de movimento simultâneo. Os tempos simulados cobrem o zero aos 75 segundos e o nível de 94% aos 115 segundos. A medição física aos 115 segundos veio da consulta independente. O instante exato em que o receptor passou a ter um percentual válido é desconhecido.

## Perfis e botões no M999 0104

| Ação | Receptor Telink 2,4 GHz · `320f:226f` | Cabo direto EVISION · `320f:22a4` |
| --- | --- | --- |
| Importar e depois selecionar o perfil de teste na janela | 800 → 1.600 DPI, 1.000 → 500 Hz, debounce de 6 → 12 ms. A base passou de luz pulsante para fixa. | Mesmas alterações de DPI, frequência e debounce. A luz da base foi testada com o receptor. |
| Voltar ao perfil original | 800 DPI, 1.000 Hz e 6 ms. Os 213 bytes conferiram após a restauração. | Os 213 bytes também voltaram aos valores iniciais. |
| Movimento importado de `.mac` | Uma e duas repetições executadas. Voltar e Avançar conferidos no final. | Mesmo resultado. Entre as duas conexões, o intervalo de 480 ms ficou entre 478,9 e 480,0 ms. |
| Teclado e cliques importados | Oito eventos esperados. Desvio máximo de 1,1 ms. | Oito eventos esperados. Desvio máximo de 1,0 ms. |

A mudança de velocidade do ponteiro foi percebida nas duas conexões. A frequência e o debounce acima são **valores relidos da configuração**. A medição dos eventos por segundo pertence ao ensaio da Preview 4, descrito mais adiante.

Os arquivos de macro dos ensaios foram preparados no Linux. Os testes confirmaram a execução pelo aparelho e a restauração das funções laterais. A leitura dupla verifica os **87 bytes de ajustes e os 126 bytes da tabela de botões**. Não cobre o banco de eventos das macros. Não há como afirmar que todas as macros sem vínculo foram preservadas. Consulte [o formato do perfil](../Core/PerfilMouse.cs) e [a cópia local do banco](../Core/BancoEnviado.cs).

### Troca pela bandeja na atualização

Na instalação da Preview 5 em 2,4 GHz, selecionar o outro perfil no menu da bandeja levou de 800 para 1.600 DPI. O retorno a 800 DPI foi confirmado em duas leituras. Uma primeira tentativa de conferência coincidiu com a consulta de bateria e precisou ser repetida. Os 213 bytes conferiram no receptor e no cabo, incluindo os três cliques principais e Avançar/Voltar. Nenhum banco de macros foi enviado no teste de instalação.

## Bateria e troca de conexão

- **Consulta.** A interface do fabricante é a 01. A consulta de bateria usa `1A 06` no receptor e `1A 02` no cabo. A revisão e os identificadores USB por si só não bastam para liberar a comunicação. Veja [HidLinux](../Linux/HidLinux.cs) e [Bateria](../Linux/Bateria.cs).
- **Nível ao vivo.** Em um teste com o aplicativo fechado, sete consultas diretas pelo cabo informaram 94% carregando. Os dois primeiros pedidos após voltar ao receptor ficaram sem medição válida. As 12 respostas seguintes informaram 98% sem recarga, depois 97%, 96% e 95%. A diferença já vinha nas respostas USB. Mantenha o percentual da fonte atual, sem arredondar para o nível da outra conexão.
- **Eco e zero provisório.** O receptor pode devolver o próprio pedido. A revisão 0104 também já respondeu 0% com recarga entre duas leituras de 88%. O diagnóstico preserva os dados brutos. A janela sinaliza o nível pendente quando cabível. A suíte simula a recuperação do zero. No [ensaio físico do pacote final](#teste-no-m999-físico-em-24-ghz), o nível passou de pendente para 95% com o mouse na base. Veja [o tratamento e as limitações](../GUIA.md#testar-a-bateria).
- **Troca sem reiniciar.** Na atualização instalada, a leitura chegou de 95% a 98% pelo cabo. Ao voltar ao receptor, o perfil foi lido automaticamente. O primeiro nível válido foi 100% após cerca de 30 s em uma das trocas. Pode haver um intervalo sem percentual.
- **Repouso do mouse.** Em 2,4 GHz fora da base, as consultas periódicas param em repouso. No ensaio anterior à correção da base, após cerca de dois minutos a dica passou a indicar a última leitura. Após cerca de três minutos o mouse acordou com o movimento e a bandeja voltou a mostrar 94% sem recarga. O teste de suspensão e retomada do computador inteiro foi simulado.
- **Atualização.** No cabo ou com o mouse em uso, o intervalo nominal é de cinco segundos. Fora da base, o aplicativo observa o contador de transferências USB sem capturar teclas ou movimentos. Em repouso no receptor, a leitura periódica continua somente se houver uma medição vigente, com carga confirmada e nível conhecido.

## Bateria na base

**Falha reproduzida.** Uma consulta coincidiu com o encaixe. O receptor respondeu 100% sem recarga. O contador `urbnum` passou de 11.808 a 11.825, mas o programa descartou toda a amostra porque ela continha a própria consulta. Duas leituras independentes já informavam 99% carregando e a bandeja ainda mostrava o estado anterior.

**Correção.** Em [SessaoUsb.cs](../Usb/SessaoUsb.cs), a primeira amostra válida do mesmo receptor pode indicar atividade adicional antes de completar três segundos desde o fim da consulta. A regra desconta o pedido e a resposta, além da margem de quatro transferências observadas no repouso. Se o aumento exceder seis, o aplicativo pode fazer uma nova conferência após cerca de sete segundos de pausa. [Automatico.cs](../Telas/Automatico.cs) coordena as consultas. [BateriaBandeja.cs](../Tests/BateriaBandeja.cs) cobre a sobreposição, a margem de repouso e uma amostra antiga após suspensão simulada.

**Teste físico com a correção instalada, janela oculta e sem F7**

| Observação | Resultado |
| --- | --- |
| Início pelo serviço do KDE | 99% sem recarga em 2,1 segundos. |
| Última atividade às 22h54min06s | A bandeja passou para 99% carregando às 22h54min14s. |
| Mouse parado na base | O horário da leitura avançou às 22h54min20s e 22h54min26s. |
| Conferência do perfil | Duas leituras dos mesmos 213 bytes originais. |
| Retirada do mouse | Às 22h55min02s a bandeja já mostrava 99% sem recarga. |

O encaixe e a retirada foram observados no aparelho. A coincidência exata das 17 transferências foi reproduzida em simulação. Os valores do teste não devem ser usados como constantes de interface.

## Instalação e início no KDE

- A atualização da Preview 4 preservou dois perfis locais sem macros, as cópias anteriores e os vínculos de acesso às duas conexões. A entrada do menu e a engrenagem passaram a exibir Preview 5. O nome interno `m999-preview3` foi mantido.
- Em pasta de usuário temporária, o instalador criou o atalho e o executável, recusou uma instalação duplicada e permitiu a remoção. Na sessão do KDE, o atalho trouxe a instância oculta para a frente. Houve um aviso sobre o controle de instância durante uma reabertura, sem duplicar o processo.
- Em dados fictícios separados, a biblioteca da Preview 4 gravou dois perfis, um com uma macro de movimento. A Preview 5 abriu e salvou o mesmo arquivo sem mudar nenhum byte. Foram preservados o perfil selecionado, os tempos de 100 e 480 ms, o botão lateral e a opção de parar ao soltar.
- Em 29/12, depois da inicialização do computador, o serviço de início automático do KDE estava ativo com uma única instância da Preview 5, oculta na bandeja, sem reinícios do serviço. Os arquivos do processo conferiram com o pacote corrigido. O registro do serviço confirmou a leitura do perfil pelo receptor e a gravação de ajustes ativa sem envio de macros. A bandeja indicava “Carga indisponível” no momento da conferência. Isso comprova a inicialização e a leitura do perfil. O percentual imediato após esse início ficou sem confirmação.

O arquivo de teste corrigido de 28/12 se chamava `M999-3.0-preview5-Linux-x64.tar.gz`. O SHA-256 conferido foi `cd09fc79a8ed18d54c68413f901b4bab329ff9aea7336ee970080673b6c75ae0`. Esse valor identifica apenas o arquivo ensaiado. O resumo do [pacote final](#pacote-final-da-preview-5) identifica a entrega de 29/12. O [script de empacotamento](../Linux/publicar.sh) está versionado.

## O que a Preview 4 já comprovou

- No cabo, as medições completas para 125, 250, 500 e 1.000 Hz deram médias de 125,00, 250,25, 501,25 e 995,00 eventos por segundo. Duas tentativas interrompidas por desconexão ficaram fora das médias. O aparelho voltou a 800 DPI e 1.000 Hz.
- Com o receptor, foram ensaiados frequência, suspensão, debounce, três estados da luz da base, atalhos laterais e os modos de repetição. Consulte [os resultados de desempenho](../GUIA.md#testes-da-preview-4-em-24-ghz).
- O modo **Parar ao soltar** interrompeu as repetições em duas rodadas válidas por conexão. A edição de uma macro já atribuída alterou o intervalo de 960 para 480 ms sem vincular o botão novamente. A segunda medição deu 479,997 ms pelo cabo e 479,981 ms pelo receptor. Voltar e Avançar foram restaurados.
- A espera do editor ocorre antes do evento. O M999 0104 executa a espera depois dele. A conversão fica em [MacrosMouse](../Core/MacrosMouse.cs). Nos ensaios com cabo e receptor, a ida e volta ficou próxima de 480 ms e o intervalo entre ciclos em 101,1 ms. Veja os [resultados das macros](../GUIA.md#testes-da-preview-4-em-24-ghz).

## Limites da comparação com o aplicativo da Redragon

A interface foi revisada com as referências visuais disponíveis. As quatro abas, a seleção em vermelho, o disquete, a captura REC/STOP, os menus e a engrenagem foram exercitados no Linux. Não houve conferência lado a lado de cada tela com o executável original em uma sessão do Windows.

O programa original pelo Wine conseguiu criar um primeiro perfil com o exemplo. A importação pelo menu original do Windows e uma macro exportada pelo próprio programa ainda não foram validadas. São verificações opcionais para intercâmbio de arquivos. A prioridade acordada é o uso independente no Linux.

Para registrar um ensaio novo, anote o commit, o tipo de teste (simulado ou físico), a conexão, o estado inicial, a ação, a resposta observada e a conferência da restauração. Mantenha logs pessoais, identificadores de portas e cópias do aparelho fora do Git.

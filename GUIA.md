# Guia do M999 Ultra para Linux

[Voltar à apresentação](README.md) · [Instalar pelo código](README.md#instalação) · [Pacote portátil](LEIA-ME.txt) · [Exemplo de macro](Exemplos/Movimento-M999.json)

Este guia apresenta a **versão 3.0.2** para o Redragon King Ultra M999 no Linux x86-64. O aplicativo usa o hidraw do Linux e tem como referência visual as quatro abas do software para Windows. Os resultados físicos das versões anteriores continuam identificados no guia.

| Quero… | Onde começar |
| --- | --- |
| Instalar o aplicativo | [Instalação](README.md#instalação) · [Migrar da cópia pessoal](#trocar-a-instalação-pessoal-pela-do-sistema) · [Desinstalar](#desinstalar-do-sistema) |
| Executar pelo código-fonte | [Compilar e testar](#compilar-e-testar) · [Desenvolvimento no CachyOS](#desenvolver-e-executar-no-cachyos) |
| Conectar o mouse | [Acesso USB automático](#acesso-usb-automático) · [Permissão temporária](#permissão-temporária) · [Receptor de 2,4 GHz](#vincular-a-porta-do-receptor-no-cachyos) · [Cabo direto](#gravar-ajustes-pelo-cabo-usb) |
| Configurar o aplicativo | [Interface e idioma](#interface-do-m999) · [Inicialização pelo KDE](#reconhecer-o-mouse-ao-entrar-no-kde) · [Bateria](#testar-a-bateria) |
| Guardar perfis e macros | [Backup local](#backup-local) · [Importar arquivos](#importar-do-windows) · [Exportar em outros formatos](#exportar-para-o-windows) |
| Aplicar um perfil | [Gravação automática](#gravação-automática-e-memória-do-mouse) · [Revisar botões](#revisar-botões-ao-trocar-de-perfil) · [Revisão manual](#revisão-manual-de-ajustes) |
| Ajustar o mouse | [Botões](#funções-dos-botões) · [DPI](#como-mudar-o-dpi-no-modo-manual) · [Macros](#salvar-e-editar-macros) · [Desempenho](#recursos-locais-e-desempenho) |

![Tela principal em português com dados simulados](Previews/M999-Principal.png)

O percentual da captura vem de um dispositivo de teste. A seção de DPI inclui duas capturas com o receptor físico. O topo fica sem percentual até receber uma leitura válida.

## Instalar no sistema

Siga os [passos de instalação](README.md#instalação) na versão atual do repositório. O comando `sudo make install` compila com sua conta e instala o aplicativo em `/usr/local`. Abra **M999 Ultra 3.0.2** no menu do KDE ou execute `m999` como usuário comum.

Se a atualização falhar durante a troca de arquivos, o instalador tenta restaurar a versão anterior, incluindo o atalho, o ícone e a regra USB. Se a recuperação ficar incompleta, guarde a pasta indicada pelo instalador.

Em uma instalação mínima do Linux, confira se também tem Bash, sudo, coreutils, findutils, grep, sed, util-linux (`runuser`), `getent` e `udevadm`.

### Trocar a instalação pessoal pela do sistema

Se você usou `./instalar.sh` antes, o atalho pessoal pode continuar abrindo a cópia antiga. Para migrar, siga estes passos.

1. Saia do M999 pelo menu da bandeja.
2. Execute `~/.local/opt/m999-preview3/remover.sh` **sem sudo**. Ele remove a instalação pessoal e o início automático que ela criou. Seus perfis e macros permanecem em `~/.config/M999-Preview3` por padrão.
3. Siga a [instalação pelo código](README.md#instalação). Se usava o início automático, confira [Iniciar com o sistema](#reconhecer-o-mouse-ao-entrar-no-kde) na nova instalação.

### Acesso USB automático

O instalador adiciona a [regra do udev](Linux/71-m999-ultra.rules) em `/usr/local/lib/udev/rules.d/71-m999-ultra.rules`. A marca `uaccess` permite que os programas da sessão local ativa leiam e escrevam na interface HID **01** em qualquer porta USB. A regra confere o fabricante, o produto, os identificadores e a revisão **0104** do receptor Telink ou do cabo EVISION. No receptor, essa interface também declara funções de teclado.

Conecte apenas o receptor **ou** o cabo. Execute `m999 --listar-usb` sem sudo. A linha **HID 01** deve mostrar **Ler e gravar**. Se indicar **Sem acesso**, reconecte o USB e confira novamente na sessão local do KDE. As interfaces 00 e 02 podem indicar **Sem acesso**. Veja os [resultados do teste pelo cabo](docs/VALIDACAO-3.0.md#cabo-usb-em-outra-porta).

Confirme o dispositivo na janela. A instalação preserva os vínculos existentes. Para **Ativar gravação ao conectar**, vincule a porta do [receptor](#vincular-a-porta-do-receptor-no-cachyos) ou do [cabo](#gravar-ajustes-pelo-cabo-usb) se ainda não o fez. O envio de macros exige autorização própria.

### Desinstalar do sistema

Se estiver ativo, desmarque **Iniciar com o sistema** e confirme em **OK**. Saia do aplicativo pela bandeja e execute `sudo make uninstall` na pasta do repositório. Desconecte e reconecte o receptor ou o cabo. Até a desconexão, a interface já aberta pode manter a permissão concedida pelo Linux.

O comando remove o aplicativo do sistema, o atalho, o ícone e a regra de acesso instalada pelo Makefile. Ele preserva os dados pessoais, a cópia que você possa ter instalado com `./instalar.sh` e as regras manuais de vínculo em `/etc/udev/rules.d/`. Essas regras podem manter o acesso na porta vinculada.

## Atualização para a versão 3.0.2

Para atualizar pelo pacote portátil, baixe a [versão 3.0.2](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.2) e siga as [instruções de reinstalação](LEIA-ME.txt). O aplicativo mantém a pasta de perfis e os vínculos das portas USB. O nome interno `m999-preview3` continua nos caminhos dos atalhos pessoais. Para conferir a versão, abra **Sobre** na bandeja ou pressione **F8** e abra a engrenagem. Na tela normal, a linha **MS** mostra a revisão USB do dispositivo.

Veja os [testes pelo cabo USB e em 2,4 GHz](docs/VALIDACAO-3.0.md#atalhos-nos-botões-laterais) e a [soma SHA-256 do pacote](docs/VALIDACAO-3.0.md#verificação-do-pacote).

Na [atualização da Preview 6 para a 3.0](docs/VALIDACAO-3.0.md#instalação-no-cachyos), o KDE reconheceu o receptor em 2,4 GHz. A janela mostrou 95% sem recarga. A conferência confirmou os dois perfis salvos e os 213 bytes de ajustes e botões sem alterações.

No teste anterior, da Preview 4 para a Preview 5, os dois perfis salvos permaneceram intactos. A troca de perfil na bandeja aplicou 1.600 DPI e o retorno a 800 DPI restaurou os 213 bytes de ajustes e botões. Em uma pasta de teste, a Preview 5 abriu e salvou um perfil da Preview 4 com uma macro de movimento. O arquivo permaneceu idêntico, inclusive os intervalos e o vínculo com o botão lateral.

## Novidades da Preview 4

O M999 aceita gravação automática e manual [pelo cabo USB](#gravar-ajustes-pelo-cabo-usb) e pelo receptor de 2,4 GHz. Cada conexão tem seu próprio vínculo de porta. A [leitura da bateria](#testar-a-bateria) funciona nos dois modos.

Pressione **F8** e passe o ponteiro sobre **No mouse**, abaixo de **Aplicar no mouse**. A dica mostra o horário da última leitura, o nível de DPI ativo, a taxa USB, a suspensão, o intervalo de clique, a luz e os botões laterais. Ela usa a resposta já conferida do receptor, mesmo se o perfil local tiver outros valores. Abrir a dica não envia comandos.

Os caminhos de instalação e configuração da Preview 3 foram mantidos para preservar seus perfis, o vínculo e a entrada de login. A interface principal continua com as mesmas quatro abas.

Se a conexão USB indicar recarga antes de confirmar o nível, o topo mostra **raio azul e um traço**. A bandeja e as preferências informam que o percentual está pendente.

Em 2,4 GHz, enquanto o receptor indicar recarga sem percentual, o M999 verifica o nível aproximadamente a cada cinco segundos por até cerca de dois minutos e quinze segundos. O tempo até a primeira medição depende do receptor. Veja [como testar a bateria](#testar-a-bateria).

**Bateria na bandeja.** Com a sessão automática ativa, minimize o M999 e passe o ponteiro sobre o ícone no KDE. A dica mostra a conexão, o percentual, o estado de recarga e o horário da resposta. Com **F8** ativo, o menu da bandeja também mostra o nível e a recarga. O programa consulta a bateria a cada cinco segundos aproximadamente pelo cabo, durante o uso em 2,4 GHz ou enquanto o receptor confirma a recarga e o nível. Em repouso fora da base, as consultas periódicas param. Se a medição vencer, a bandeja identifica a **Última leitura** com o horário. Ao voltar a usar o mouse, o programa atualiza a bateria sem precisar abrir a janela.

## Reconhecer o mouse ao entrar no KDE

O receptor testado não informa um número de série. O vínculo usa a porta física, a identificação USB e a interface HID 01. Um receptor idêntico na mesma porta pode apresentar os mesmos dados. O aplicativo ainda valida o protocolo, o sensor e o perfil antes de ativar a gravação.

Pressione **F8** e clique com o botão direito na engrenagem. No modo **Real**, marque **Iniciar com o sistema**, **Iniciar minimizado** e **Minimizar para a bandeja**.

Para acompanhar só a bateria, [vincule a porta do receptor](#vincular-a-porta-do-receptor-no-cachyos), marque **Monitorar bateria ao conectar o receptor à porta vinculada** e deixe **Ativar gravação ao conectar** desmarcada. Confirme em **OK**. O M999 aguarda o acesso da sessão local à interface 01 e consulta a bateria sem ler o perfil ou enviar ajustes. O monitor volta após o login ou a reconexão na mesma porta. Para desativá-lo, desmarque a opção de bateria. A regra de acesso USB permanece até ser removida.

**Ativar gravação ao conectar** é uma autorização separada. Se estiver marcada, a sessão de gravação terá prioridade. Para desativá-la, desmarque a caixa mesmo com o receptor desconectado.

![Configuração da Preview 5 para iniciar na bandeja do KDE e ativar a gravação ao conectar](Previews/M999-Inicio.png)

Esta captura usa um receptor de teste. Na instalação real, a bateria e os ajustes vêm do seu M999. Para testar uma compilação nova, saia da anterior pelo menu da bandeja e abra o executável da pasta nova com `./M999 --real`.

Em uma instalação nova, **Ativar gravação ao conectar** vem desmarcada. Se você reinstalar com os scripts do pacote, os perfis e as macros ficam salvos. Confira **Iniciar com o sistema** novamente, pois o desinstalador remove o atalho de login.

Com **Ativar gravação ao conectar** marcada, o app lê o perfil ao iniciar ou reconectar. Se o mouse estiver dormindo, uma nova tentativa requer atividade no receptor e pelo menos dez segundos desde a falha. As edições posteriores usam as mesmas cópias e verificações do modo manual. O envio de macros exige permissão separada. **Pausar** interrompe a sessão atual.

Na bandeja, **Lendo ajustes…** e **Lendo bateria…** indicam o andamento da conexão. Se aparecer **Aguardando o mouse**, mova o M999 na mesa. **Aguardando bateria…** indica uma nova tentativa automática. Se essas tentativas terminarem sem um nível válido, a bandeja mostra **Carga indisponível**.

**Aguardando acesso USB** significa que o vínculo existe e falta a permissão da interface 01. Se a mensagem persistir, confira o [acesso automático](#acesso-usb-automático) ou a [permissão temporária](#permissão-temporária) do pacote portátil. Se aparecer **Confirmar USB**, confira se há apenas uma conexão na porta vinculada antes de confirmar o dispositivo.

### Vincular a porta do receptor no CachyOS

1. Identifique a interface **01** do seu receptor pelo comando `m999 --listar-usb` ou, na pasta portátil, `./M999 --listar-usb`. Confira o `ID_PATH` com `udevadm info -q property -n /dev/hidrawN`, trocando o N pelo número atual da interface 01.
2. Faça uma cópia do [modelo de regra](Linux/71-m999-receptor.rules.in) com o nome `71-m999-receptor.rules`. Substitua `@ID_PATH@` pelo valor exato do seu `ID_PATH`. Valide a cópia com `udevadm verify ./71-m999-receptor.rules`.
3. Confira o conteúdo antes de instalar. A regra permite aos programas da sessão local ativa acessar a interface de configuração, que também declara funções de teclado. Com autorização administrativa, instale a cópia em `/etc/udev/rules.d/71-m999-receptor.rules` com proprietário root e modo 0644. Execute `sudo udevadm control --reload-rules` e reconecte o receptor na mesma porta.
4. Confira se `readlink -f /dev/m999/receptor-0104` aponta para a interface 01 e se o app mostra **Ler e gravar**. Os números de hidraw podem mudar. Para revogar o vínculo, desative a opção no app, retire apenas a regra do receptor, recarregue as regras e reconecte o receptor. O [acesso USB automático](#acesso-usb-automático) é independente do vínculo.

## Gravação automática e memória do mouse

Ao sair com alterações pendentes, o aplicativo aguarda a conferência do envio. Se a gravação falhar, a janela permanece aberta com o aviso. Confira os ajustes em **F8 → Ler do mouse** antes de tentar novamente.

Com **Ativar gravação ao conectar** configurado, conecte o cabo de dados do M999 ou seu receptor de 2,4 GHz à porta vinculada. Use uma conexão por vez. Edite os ajustes diretamente nas abas. O app grava as mudanças em segundo plano, inclusive se você minimizar a janela com uma edição pendente. Para acompanhar ou pausar o envio, pressione **F8**. Pressione de novo para esconder as ferramentas e continuar gravando.

Em **Outros ajustes**, marque o quadrado ao lado do nível que quer usar. Para mudar o valor, digite o número e pressione **Enter** ou solte a barra. A bolinha habilita ou desabilita o nível. O painel **F8 → No mouse** mostra o DPI e a taxa USB da última leitura confirmada durante a gravação automática.

**Troca de perfil.** Com a gravação automática ativa, selecione um perfil na lista superior esquerda. O M999 recebe as diferenças de DPI, níveis habilitados, taxa USB, desempenho e botões compatíveis. A troca pela lista dispensa o F8 e o botão **Aplicar no mouse**. Use **F8 → No mouse** para conferir o resultado. Enquanto o F8 estiver ativo, o menu da bandeja também oferece **Perfis**.

O aplicativo aguarda 650 ms para agrupar mudanças. Se você trocar de ideia nesse intervalo, vale a última escolha. Se uma gravação já começou, o app aguarda a conferência antes de processar a última seleção. Perfis com ajustes idênticos dispensam nova escrita. Ao criar ou duplicar, o perfil atual permanece selecionado. Iniciar, reconectar, criar, duplicar ou importar não dispara o envio do perfil. Se você confirmar **Restaurar** ou **Excluir** com a gravação automática ativa, o app aplica os ajustes compatíveis do perfil resultante. Restaurar repõe as atribuições padrão e mantém as macros. Para aplicar um perfil recém-importado, escolha-o na lista, mesmo que já apareça selecionado.

**Macros já autorizadas.** Autorize a macro em cada perfil uma vez por sessão. Em seguida, basta alternar pela lista com o F8 oculto. O app reaplica os botões e as sequências aprovadas para o perfil escolhido. O menu **Perfis** da bandeja usa a mesma regra. Se não houver autorização válida, o mouse mantém a função anterior até a [revisão dos botões](#revisar-botões-ao-trocar-de-perfil).

A aprovação fica na memória da sessão de gravação automática e vale apenas para o perfil original. Um perfil importado ou duplicado começa sem aprovação. O app confere os botões, o modo de repetição, a contagem e os passos, inclusive as esperas. Uma mudança de DPI por si só preserva a aprovação. Pausar, reler o perfil manualmente, mudar de conexão ou fechar o app encerra as permissões.

**Primeira ativação na 3.0.2.** Com apenas o cabo ou o receptor conectado, pressione **F8 → Gravar no mouse automaticamente** (*Auto-save to mouse*). Confira se a conexão e a porta são do seu M999 e clique em **Confirmar e ativar** (*Confirm and enable*). O app lê o mouse e preserva seu perfil local. A primeira gravação ocorre quando você edita um ajuste ou escolhe um perfil diferente.

- Para repetir a ativação nas próximas conexões, marque **Ativar ao conectar em portas vinculadas** antes de confirmar. Essa opção exige o [vínculo da porta](#reconhecer-o-mouse-ao-entrar-no-kde) e acesso de leitura e escrita. O app salva a preferência depois de validar o perfil. Sem vínculo, confirme a cada conexão.
- A bateria vem ativada para esta sessão. As macros exigem uma autorização separada. Substituir o banco pode apagar eventos inativos que o aplicativo não consegue recuperar.
- Para consultar sem ativar a gravação, use **Ler do mouse**.

Edite DPI, taxa ou desempenho. Em **Botões**, salve a escolha no disquete. O aplicativo reúne as edições durante 650 ms, confere o estado atual, guarda uma cópia e verifica a gravação. Antes de desconectar, espere o fim de **Gravando e conferindo…** no painel do F8. Só as falhas de envio geram um aviso na tela.

![Confirmação da gravação automática](Previews/M999-Ativar.png)

**Pausar** conserva as próximas edições e escolhas de perfil no computador. Se houver uma consulta de bateria em andamento, ela pode terminar e a pausa continua valendo. Aguarde o fim de uma gravação de ajustes antes de pausar. A troca funciona tanto na sessão iniciada pela porta vinculada quanto na gravação automática ativada pelo F8. Mudar de conexão, iniciar uma leitura manual do perfil ou fechar o aplicativo encerra a sessão. O aplicativo também interrompe o envio se detectar uma alteração externa ou uma falha de comunicação. Use **F8** para conferir o estado e revisar itens individualmente.

![Ferramentas do F8 com gravação automática ativa em um receptor simulado](Previews/M999-Automatico.png)

### Revisar botões ao trocar de perfil

Imagine dois perfis com a macro Movimento em **Voltar**. No primeiro, o movimento de volta ocorre após 480 ms. No segundo, após 960 ms. Mesmo que o nome e o número da macro coincidam, o M999 só devolve o vínculo com o botão. Os intervalos anteriores vêm da última cópia salva neste computador.

1. Selecione o perfil pela [lista da janela](Previews/M999-Perfil-Parcial.png). Pressione **F8** para conferir as ferramentas do Linux. O menu **Perfis** da bandeja mostra **…** durante a gravação e **⚠** se algum botão mantiver a atribuição anterior.
2. Se houver funções preservadas, clique em **Revisar botões** na [lateral com F8 ativo](Previews/M999-Perfil-F8.png) ou na bandeja. Confira o DPI, a taxa USB e as funções nas colunas **No mouse** e **No perfil**. Passe o ponteiro sobre as esperas para ver as primeiras ações.
3. Para sair sem mudar esses botões, escolha **Manter como está**. Os ajustes já aplicados continuam valendo. A revisão permanece disponível na sessão.
4. Se houver uma macro vinculada, reconheça a cópia apenas se souber que ela corresponde ao mouse. Sem uma cópia compatível, a substituição fica bloqueada. Uma função marcada como **Somente local** continua no perfil do computador.
5. Leia o aviso antes de autorizar. **Aplicar no mouse** pode substituir macros inativas quando é preciso gravar uma nova sequência. Se o perfil coincidir com a cópia, **Usar cópia** apenas confere os ajustes e vínculos.
6. Com os dois perfis aprovados, oculte o F8 e selecione o primeiro perfil para voltar a 480 ms. Selecione o segundo para usar 960 ms. Se a última cópia local sumir ou divergir, o app mantém os vínculos protegidos.

![Comparação de intervalos de Voltar no teste automatizado da Preview 6](Previews/M999-Revisar-Botoes.png)

Ao fechar o painel, pressione **F8** outra vez para esconder as ferramentas. A gravação automática continua ativa. A captura usa um receptor simulado. Os eventos de uma macro gravada só podem ser confirmados no aparelho executando a sequência.

## Interface do M999

A interface reproduz as quatro abas e os menus observados diretamente no Redragon M999 para Windows. Os controles extras do Linux ficam recolhidos ao abrir. A primeira execução usa inglês. O idioma escolhido em instalações anteriores é preservado.

- **Engrenagem** abre a [tabela de versões](Previews/06-Configuracoes.png). Para mudar o idioma, pressione **F8**, abra **Language and connection**, escolha **Português (Brasil)** e confirme em **OK**. Pressione **F8** de novo para ocultar as ferramentas. A linha **MS** mostra a revisão USB disponível, como **V0104**. O aplicativo não consulta atualizações. Para ver a versão do programa, use **Sobre** na bandeja ou abra a engrenagem com o F8 ativo.
- **F7** ou um clique na bateria abre a confirmação do receptor. **Monitorar** acompanha a bateria em 2,4 GHz mesmo com a gravação de ajustes desativada. Depois disso, F7 pede uma leitura imediata. A tela fica sem percentual até receber um dado válido.
- **F8** mostra ou esconde os controles de gravação, **Ler do mouse**, **Aplicar no mouse** e as ferramentas de teste. A tecla preserva a aba, os rascunhos e a sessão de gravação. Com as ferramentas visíveis, a engrenagem oferece **Diagnóstico USB** e **Idioma e conexão**. O botão direito na engrenagem abre as preferências diretamente.
- Quando o [dispositivo estiver ausente](Previews/M999-ausente.png), **OK** minimiza a janela e o monitor continua ativo. Use **F8** para acessar as ferramentas de conexão.
- Para [criar um perfil](Previews/06-Adicionar-perfil.png), use **+** e confirme em **OK**. Copiar também pede confirmação e gera um nome disponível. Para renomear o perfil, clique no lápis, edite o nome e pressione **Enter** ou clique novamente no lápis. **Esc** cancela a edição. Abra a lista e use o botão esquerdo ou **Enter** para trocar de perfil. O clique direito não aplica uma escolha.
- Clique no ícone da bandeja do KDE para restaurar a janela. O menu padrão oferece **Configurações**, **Sobre** e **Sair**. Em **Configurações**, a revisão USB aparece quando disponível. Ela não identifica a versão do firmware.

| Aba | O que conferir |
| --- | --- |
| [Botões](Previews/01-Botoes.png) | Passe o ponteiro sobre o desenho para ver a atribuição. Clique no botão desejado, escolha a função e salve no disquete. **Função padrão** restaura a ação original desse botão. |
| [Macros](Previews/M999-Macro-Editor.png) | Crie uma macro com **+**. Use **REC** ou clique com o botão direito na tabela para inserir ações. A inserção manual e a prévia acima da tabela ficam no **F8**. |
| [Outros ajustes](Previews/M999-Niveis.png) | Perfis novos ou restaurados começam em 800 DPI, com os níveis 400, 800, 1600, 2400 e 3200. Os perfis salvos preservam seus valores. |
| [Desempenho](Previews/M999-Desempenho.png) | O intervalo inicial do clique é 8 ms. O menu de iluminação apresenta Fixa, Respiração e Desligada, nessa ordem. |

### Funções dos botões

O [menu de funções](Previews/02-Funcoes.png) segue as nove categorias do Windows. O disquete salva no perfil e, com o envio automático ativo, grava a escolha no mouse. No modo manual, use **F8 → Aplicar no mouse**, marque os botões e revise as mudanças antes de clicar em **Confirmar e gravar**.

| Função | Como usar |
| --- | --- |
| Padrão, botão do mouse e DPI | Restaure a função original ou escolha um dos cinco botões, aumentar, reduzir ou alternar o DPI. Mantenha um clique esquerdo entre os cinco botões. |
| [Disparo](Previews/02-Disparo.png) | Escolha de 1 a 255 cliques e de 10 a 255 ms. Ao salvar, intervalos de 1 a 9 ms sobem para 10 ms. O clique duplo usa 50 ms. |
| [Teclado](Previews/02-Teclado.png) | Combine SHIFT, CTRL, ALT ou WIN com uma tecla. **None** limpa os modificadores. Para atribuir **Tab** ou **Esc**, clique no campo de tecla, pressione a tecla e salve no disquete. Fora do campo, Tab navega e Esc cancela. |
| [Escritório](Previews/02-Atalho.png) | Os 11 atalhos incluem reduzir e ampliar o zoom. O M999 distingue o Ctrl direito dos atalhos de escritório do Ctrl esquerdo do teclado. |
| Multimídia e sistema | São 18 ações de mídia, navegador e aplicativos, além de três funções de energia. Selecionar uma função no editor é seguro. Pressionar o botão já programado pode desligar ou suspender o computador. |
| [Macro](Previews/02-Repeticoes.png) | Escolha uma sequência e um dos cinco modos. O último permite de 1 a 255 repetições. A transferência do banco é experimental e tem uma confirmação separada. |

Com **F8** também aparecem as opções locais de rolagem e desativação. Uma função sem código compatível fica indisponível na revisão. Os outros botões podem ser gravados separadamente.

### DPI do sensor 0070

O editor e o protocolo trabalham de 100 a [45.000 DPI](https://novo.redragon.com.br/produto/king-ultra-c-dock). Acima de 30.000, um valor ímpar sobe para o próximo par. O aplicativo preserva os bytes originais de um nível sem alteração. O limite superior foi validado em simulação.

A comparação incluiu as quatro abas, a engrenagem, os seletores de desempenho e os submenus de botões da versão Windows. Os campos e limites foram conferidos também nos arquivos locais de interface. A versão Linux usa Verdana quando disponível e Inter como alternativa. Os perfis exportados usam o JSON deste projeto. Não há dependência do executável do Windows.

## Desenvolver e executar no CachyOS

A branch de desenvolvimento se chama **`codex/interface-m999-windows`** pela referência visual. Todo o desenvolvimento pode ser feito no Linux. Para atualizar uma cópia existente, com as edições locais já salvas em commit, abra um terminal na pasta do repositório e execute

```sh
git fetch origin
git switch codex/interface-m999-windows
git pull --ff-only
```

Para trabalhar na branch de desenvolvimento em outro computador, clone o projeto pelo GitHub Desktop ou pelo terminal. Para usar a versão da `main`, siga as [instruções de compilação](#compilar-e-testar).

```sh
git clone --branch codex/interface-m999-windows https://github.com/Kauanribeiro015/M999.git
cd M999
```

Abra a pasta que contém `M999.csproj` no seu editor. O arquivo [AGENTS.md](AGENTS.md) registra os testes e o estado do projeto. Para compilar e executar no CachyOS, instale o SDK .NET 10. Encerre uma eventual cópia aberta na bandeja para iniciar a versão compilada.

```sh
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project M999.csproj -- --real
```

O modo real usa o receptor ou o cabo no Linux x86-64. Para testar a interface sem acessar o mouse, o comando `dotnet run --project M999.csproj -- --simulador` funciona no Linux e também no Windows.

**Ao trocar de computador**, salve e envie suas mudanças com um commit e um push. No outro computador, atualize a cópia com `git pull --ff-only` antes de editar. No GitHub Desktop, use **Commit** na sua branch, **Push origin** e, ao mudar de máquina, **Fetch origin** e **Pull origin**. O histórico de conversas e os perfis pessoais do mouse ficam separados do código.

## O que mudou na Preview 3

- O diagnóstico prioriza a interface HID 01 com uso `FF1C:0092` e relatório 04 de entrada e saída de 64 bytes. Os números em `/dev/hidrawN` são descobertos a cada conexão.
- O diagnóstico sugere a etapa correspondente ao código USB e mantém a escolha manual para registrar a base.
- A tecla **F7** e o botão **Consultar** solicitam uma leitura de bateria pelo cabo EVISION ou pelo receptor Telink. Ambos foram testados na revisão 0104 no CachyOS. A varredura do Linux a cada segundo independe da consulta de bateria.
- O diagnóstico e a bandeja diferenciam **Sem recarga** e **Carregando**, mesmo quando o percentual permanece igual. Passe o ponteiro sobre a bateria da janela principal para ver o horário da consulta.
- Em **Botões**, pressione **F8**. A função **Testar** percorre uma cópia dos níveis de DPI. O nível ativo do perfil fica preservado inclusive após reiniciar.
- A versão possui pasta, atalho e entrada de inicialização separados da Preview 2. Para reutilizar um perfil, exporte na versão anterior e importe na nova. O arquivo padrão fica em `~/.config/M999-Preview3/settings.json`, respeitando `XDG_CONFIG_HOME`.

| Ligação observada | Identificador | O que podemos afirmar |
| --- | --- | --- |
| Receptor no PC | `320f:226f` | Telink 2.4G Wireless Receiver, revisão 0104 no relatório |
| Receptor na base | `320f:226f` | Mesmo código e movimento confirmado. A listagem sozinha não diferencia os dois caminhos |
| Mouse com cabo USB | `320f:22a4` | EVISION 3-mode mouse, revisão 0104 no relatório |
| Base sem receptor, vazia ou com o mouse | Sem novo código nos testes | A carga e a iluminação observadas fisicamente não bastam para identificar um dispositivo USB independente |

O aplicativo é dedicado ao **M999 Ultra**. Alguns códigos USB são compartilhados. Um nome genérico exige que o usuário confirme aquele dispositivo. Um receptor presente também pode pertencer a um mouse adormecido ou desligado. O aplicativo preserva os perfis no PC. Não há atualização de firmware, pareamento ou comunicação direta por Bluetooth.

## Gravar ajustes pelo cabo USB

1. Desconecte o receptor do computador. Ligue o cabo de dados diretamente ao M999.
2. Para autorizar a porta, abra o Konsole pelo menu do KDE. Na raiz do projeto execute `bash Linux/permitir-receptor.sh --vincular-cabo`. Na pasta do pacote, use `./permitir-receptor.sh --vincular-cabo`. Confira a identificação EVISION e a porta, digite M999 e autorize o sudo no terminal. O aplicativo é executado como usuário comum.
3. Use a opção **Ativar gravação ao conectar** descrita [nas preferências do KDE](#reconhecer-o-mouse-ao-entrar-no-kde). Se ela já estava ligada, a sessão começa automaticamente após o vínculo. Confira em **F8 → No mouse**. Em **Outros ajustes**, digite o valor no nível ativo e pressione **Enter**.

O script confere e instala a regra `/etc/udev/rules.d/71-m999-cabo.rules` para a interface 01 do EVISION 320f:22a4 de revisão 0104 na porta identificada. Programas da sessão local ativa poderão ler e escrever nessa interface ao conectar um dispositivo com os mesmos identificadores nessa porta. Use `--mostrar-regra-cabo` para examinar a regra antes de instalar. O link `/dev/m999/cabo-0104` é independente do receptor. Para revogar o vínculo do cabo, remova apenas a regra do cabo, recarregue as regras com `sudo udevadm control --reload-rules` e reconecte o mouse.

Se a interface 01 já indicar **Ler e gravar**, você também pode ativar a gravação pela janela sem vincular a porta. Na versão portátil sem acesso, use `--cabo` no lugar de `--vincular-cabo` para autorizar só até desconectar. **Ler do mouse** sozinho encerra a sessão automática e carrega o perfil para edição local. **Aplicar no mouse** permite selecionar as alterações manualmente.

O app exige duas leituras idênticas pelo cabo. Antes de gravar, compara os dados com a última leitura e salva uma cópia. Depois, confere novamente o perfil e os botões com duas leituras. Se a conexão mudar ou os valores divergirem, o envio para. A ativação pela porta mantém a transferência de macros desligada.

![Exemplo com o cabo simulado e as ferramentas do F8 visíveis](Previews/M999-Cabo.png)

**Teste físico no CachyOS** — A janela do Avalonia foi executada fora da tela com um perfil temporário e comunicação real pelo cabo. Com F8 oculto, editar Dpi2 e pressionar Enter gravou 800 → 1600 → 800 DPI. O usuário percebeu o aumento de velocidade. A leitura independente confirmou mudança apenas nos bytes 25 e 26, com taxa de 1000 Hz, intervalo de 8 ms e botões preservados. Ao final, os 87 bytes do perfil e os 126 dos botões coincidiram com os originais.

**Intervalos da macro por cabo** — No EVISION 0104, uma janela SDL3 no KDE Wayland mediu os movimentos do [exemplo](Exemplos/Movimento-M999.json) atribuído a Voltar. Com uma repetição, a volta ocorreu após 480 ms. Com duas, as voltas ocorreram 480 e 479 ms após as respectivas idas, com 101,1 ms entre ciclos. Só a contagem mudou na segunda rodada. Ao final, os 213 bytes coincidiram com a leitura inicial e a janela recebeu a pressão e a soltura de Voltar e Avançar. A sequência ficou sem vínculo. Veja a [comparação com o receptor de 2,4 GHz](#testes-da-preview-4-em-24-ghz).

**Teste da troca automática por cabo no CachyOS** — Na janela de teste com F8 oculto e perfis temporários, selecionar um perfil mudou o nível ativo de 800 para 1600 DPI, o intervalo do clique de 8 para 6 ms e a configuração da luz de Respiração para Fixa. O usuário percebeu o ponteiro mais rápido. A leitura pelo cabo confirmou alterações nos bytes 1, 12, 81 e 86. Selecionar o perfil anterior restaurou os 213 bytes do perfil e dos botões. O ensaio conferiu a configuração da luz na memória do mouse. O efeito visual na base não foi testado nessa etapa. No receptor de 2,4 GHz, a seleção pela bandeja do KDE também aplicou 800 → 1600 → 800 DPI. Só o nível ativo mudou e duas leituras confirmaram o retorno ao perfil inicial.

## Revisão manual de ajustes

Com o M999 em 2,4 GHz ou por cabo, pressione **F8**, use **Ler do mouse** na barra lateral e confirme a conexão da sessão. O aplicativo carrega os ajustes compatíveis, preserva o perfil local anterior e mostra a hora da consulta. **F7** consulta a bateria sem alterar o perfil.

![Perfil de exemplo na aba de DPI](Previews/M999-Perfil.png)

A leitura foi verificada no M999 físico com revisão 0104 e sensor 0070. O segundo nível estava ativo a 800 DPI e a taxa configurada era 1000 Hz. Os cinco níveis eram 400, 800, 1600, 2400 e 3200 DPI. Os dois pares de suspensão eram de 3 e 10 minutos. O intervalo do clique era 8 ms e o campo de iluminação indicava Respiração. Os cinco botões correspondiam à configuração de fábrica. São valores da consulta, não padrões fixos.

**Aplicar no mouse** primeiro lê os dados para comparação. Marque somente os botões e os grupos desejados. Ao clicar em **Confirmar e gravar**, o aplicativo relê o perfil e interrompe o envio se algo mudou. Antes da escrita, ele salva um JSON importável em `antes-de-aplicar/` na pasta de configurações. A subpasta `bytes/` contém a cópia bruta do perfil e da tabela de botões para diagnóstico. O receptor recebe os campos escolhidos e o aplicativo confere o resultado por uma nova leitura. Se a comunicação falhar, podem ocorrer alterações parciais. Leia de novo antes de decidir se deve restaurar a cópia.

![Revisão com mudança de taxa em receptor de teste](Previews/M999-Revisao.png)

### Como mudar o DPI no modo manual

1. Clique em **Ler do mouse** e abra **Outros ajustes**.
2. Para escolher o nível ativo, marque o quadradinho à direita do nome da linha. Por exemplo, **Dpi3** seleciona 1600 DPI na tabela testada. A bolinha da esquerda serve para habilitar ou desabilitar o nível.
3. Para definir um valor personalizado, digite o número na caixa à direita da barra e aperte **Enter**. Confira qual linha está marcada.
4. Clique em **Aplicar no mouse**, marque apenas **DPI** e clique em **Confirmar e gravar**. Confira a linha marcada e o valor na lateral. Para voltar a 800 DPI com a tabela testada, selecione **Dpi2** e repita a aplicação.

**Teste físico no CachyOS** — O receptor confirmou a edição de 800 para 1200 DPI no nível 2 e a restauração para 800. A diferença de velocidade dessa edição não foi percebida no teste. Ao selecionar o nível 3 de 1600 DPI, o usuário confirmou que o ponteiro ficou mais rápido. A leitura seguinte confirmou o retorno ao nível 2 de 800 DPI. Nenhum outro campo do perfil ou da tabela de botões mudou. A verificação usou uma janela do aplicativo renderizada fora da tela, com o receptor físico e um perfil local isolado.

[Ver leitura em 1600 DPI](Previews/M999-DPI-1600.png) · [Ver leitura após restaurar 800 DPI](Previews/M999-DPI-800.png)

**Teste do protocolo com o receptor físico no Windows** — Um programa de teste usou o mesmo código de leitura e gravação do projeto com transporte HID para Windows. Após duas leituras iguais e a validação de cópias, o receptor confirmou a edição e a restauração do DPI e a sequência **Voltar → Reduzir zoom → Voltar**. A comparação final dos 87 bytes de perfil e dos 126 bytes da tabela de botões coincidiu com as cópias. O ensaio de atalho verificou os bytes sem executar o comando de zoom.

**Teste de retenção de macro na revisão 0104** — Com o aplicativo da Redragon fechado, o mesmo protocolo enviou uma sequência de dois movimentos ao botão Voltar, em modo de contagem com uma repetição. O dispositivo confirmou os blocos de 24 e 6 bytes e a atribuição `71 00 01`. A pessoa que fez o teste confirmou que o ponteiro se moveu à direita e voltou tanto antes quanto depois de desligar o mouse por dez segundos e religá-lo. Nenhum aplicativo de reprodução estava aberto. Duas leituras confirmaram o vínculo depois de religar. Após restaurar Voltar, os 213 bytes conferiram com a cópia. A sequência permaneceu inativa no banco.

**Gravação automática no CachyOS** — Uma janela renderizada fora da tela usou o receptor físico. No primeiro teste, a troca de 800 para 1600 DPI alterou apenas o nível ativo. Em um ensaio anterior à aplicação automática de perfis, digitar 1600 em **Dpi2** e confirmar com **Enter** alterou somente os dois bytes desse valor. A releitura confirmou 1600 DPI a 1000 Hz. Digitar 800 de novo restaurou os 213 bytes do perfil e dos botões.

### Testes da Preview 4 em 2,4 GHz

No CachyOS, a interface do aplicativo foi renderizada fora da tela com um perfil isolado e o receptor físico de revisão 0104. Cada envio foi seguido de uma leitura independente dos 87 bytes do perfil e dos 126 bytes de botões. Os testes de botões e macros usaram a fila de gravação do aplicativo e uma janela separada para observar os movimentos e atalhos.

| Grupo | O que foi verificado |
| --- | --- |
| Taxa USB | 125, 250, 500 e 1000 Hz. Apenas o byte de seleção da taxa mudou. |
| Desempenho | Intervalos de 6, 12 e 8 ms e suspensão de 1/2 e 3/10 minutos. Os tempos de Bluetooth permaneceram intactos. A releitura dos intervalos não mede a latência do clique. |
| Base | Desligada, Fixa e Respiração. O usuário observou a mudança na luz da base. |
| Laterais | A janela recebeu F8 no botão Voltar e Shift + F9 no Avançar. Os dois botões recuperaram as funções originais. |
| Macro de movimento | Um único envio dos dois movimentos, seguido de cinco vínculos sucessivos em Voltar. A janela detectou ida e volta nos cinco modos. O teste não mede o instante exato de parada ao soltar nem todas as contagens de repetição. |
| Intervalos da macro | No receptor Telink 0104, o [exemplo de movimento](Exemplos/Movimento-M999.json) em Voltar produziu uma pausa de 480 ms com uma repetição. Com duas, a janela mediu 479,8 e 479,9 ms entre ida e volta e 101,1 ms entre ciclos. Após a restauração, a janela recebeu a pressão e a soltura dos dois laterais e a releitura confirmou os 213 bytes originais. |
| Reconexão | A entrada de inicialização do KDE foi executada na sessão aberta. Após retirar e recolocar o receptor na mesma porta, a gravação de ajustes voltou automaticamente, sem ativar o envio de macros. A releitura confirmou o perfil original. Não houve reinicialização do PC. |
| Reinício do CachyOS | Com o receptor 0104, o KDE iniciou uma única instância na bandeja. O aplicativo aguardou o mouse, leu o perfil e ativou a gravação de ajustes sem enviar macros. A bandeja mostrou 100% sem recarga 12,8 s após o início do processo, incluindo a espera pelo mouse. Não houve pedido de confirmação nem aviso de carga indisponível. |

Uma janela SDL3 no KDE Wayland contou eventos de movimento durante três segundos por taxa. As médias observadas foram 125,3, 202,7, 501,3 e 993,3 eventos por segundo. Como a amostra de 250 Hz variou de 163 a 250, foi feita outra medição de cinco segundos com movimento contínuo. A média foi 250,2. Esses números dependem do movimento e da entrega pelo sistema gráfico.

Com 6, 12 e 8 ms, a janela recebeu quatro cliques por rodada em quatro alvos, sem pressões extras. Com suspensão em 1 e 2 minutos, após 132 segundos sem consultas, o receptor informou que era preciso acordar o mouse. Após o movimento e o clique, a leitura voltou a funcionar. O ensaio não determina o instante exato de cada estágio.

No fim de cada grupo, os 213 bytes voltaram ao estado inicial. A sequência de movimento ficou sem vínculo no banco. A leitura do perfil não recupera o conteúdo desse banco. A edição de eventos de uma macro ativa continua testada em simulação.

### Salvar e editar macros

![Macro Movimento com esperas de 40 e 75 ms no simulador](Previews/M999-Macro-Editor.png)

1. Digite o nome da macro, clique em **+** e [confirme](Previews/03-Adicionar-macro.png) em **OK** ou com **Enter**. Se o campo estiver vazio, o app gera o nome automaticamente. **Cancelar** mantém o texto digitado. Use o lápis para renomear. Nomes novos ou editados aceitam até 10 caracteres. Nomes maiores de arquivos anteriores são preservados, inclusive nos botões já atribuídos.
2. Clique em **REC** e use teclas e botões do mouse dentro da janela do M999. Cada linha aparece na tabela durante a gravação. Com **Tempo fixo** marcado, o editor usa o valor em milissegundos. Desmarque para medir os intervalos.
3. Clique em **STOP** no lugar do **REC** para inserir os eventos. O editor completa a liberação das teclas e dos botões que ainda estavam pressionados. **Esc** ou a perda de foco da janela descarta a gravação em andamento.

![Gravação de uma sequência no próprio editor, com dados simulados](Previews/M999-Macro-REC.png)

- **Biblioteca** — As novas sequências, como `macro_1`, aparecem nos demais perfis. Editar, renomear ou excluir uma macro compartilhada afeta todos os perfis que a usam. Cada perfil mantém seus próprios botões e sua autorização de envio. Macros importadas ou de versões anteriores ficam separadas, mesmo que tenham nomes iguais.
- No [menu da tabela](Previews/M999-Macro-Menu.png), clique com o botão direito numa linha e escolha **Gravar antes** ou **Gravar depois**. **Gravar** mede os intervalos e **Ignorar espera** usa zero.
- **Inserir ação do mouse** — Escolha um dos cinco botões e a ação de pressionar, soltar ou clicar. O passo entra depois da linha escolhida. Na tabela vazia, ele inicia a sequência. Use **Editar** ou dê dois cliques na linha para mudar a ação ou a espera.
- **Exemplo** — Na aba **Macros**, importe [Movimento-M999.json](Exemplos/Movimento-M999.json) ou crie uma sequência com **+**. O exemplo move 80 unidades à direita e de volta com uma pausa de 480 ms. Confira as ações antes de atribuí-las.
- **Intervalos** — Em uma macro nova, a espera da linha vem depois da ação. Uma tecla pressionada por 60 ms exibe 60 na linha de pressionar. Em tempo medido, a última linha recebe 10 ms. As macros das versões anteriores preservam a espera antes da ação. Ao enviá-las ao M999, o app usa a espera da ação seguinte e reserva a primeira para a transição entre ciclos. No exemplo, a repetição começa 100 ms após a volta. A espera inicial antes do primeiro movimento só é garantida na execução local. Os arquivos JSON e `.mac` mantêm os tempos do editor.
- **Envio automático** — Em **Botões**, escolha o botão, a sequência e o modo. Para reproduzir o exemplo uma vez, escolha o último modo e indique **1**. Clique no disquete. Se a gravação de ajustes estiver ativa, ainda sem autorização de macros e sem vínculos de macro no mouse, você poderá escolher **Somente no perfil** ou autorizar **Salvar no mouse**. É possível voltar ao disquete depois de salvar só no perfil.
- **Autorização das macros** — Marcar a caixa habilita o botão de envio. Só confirme se puder substituir macros inativas, cujos eventos anteriores o M999 não consegue ler. A autorização inclui futuras edições das macros atribuídas no perfil ativo. Ao voltar ao perfil na mesma sessão, o app usa a última versão conferida. Edições ainda na fila não recebem aprovação. Sequências sem atribuição ficam no computador. Se o mouse já tiver vínculos protegidos, confira a cópia anterior pelo **F8**.

![Escolha entre o perfil local e o mouse em uma sessão simulada](Previews/M999-Salvar-Macro.png)

- **Envio manual** — Em **F8 → Aplicar no mouse**, marque juntos os botões que devem usar macros. Aceite a substituição do banco somente quando conhecer a origem das sequências. Uma função desconhecida ou uma macro fora dos cinco botões protege o banco contra substituição.

![Gravação de botões em um receptor de teste](Previews/M999-Botoes-USB.png)

O receptor permite conferir os vínculos. Não foi identificado um comando confiável para recuperar os eventos. Por isso o aplicativo guarda as sequências enviadas em `macros-enviadas.json` na pasta de configurações. Ao reativar a gravação com macros, se os vínculos coincidirem, confira os nomes antes de escolher **Usar cópia local**. Se outro aplicativo editou as sequências, escolha **Manter protegidas**. O mesmo índice pode apontar para eventos diferentes.

![Reconhecimento da cópia local das macros](Previews/M999-Copia.png)

Se a macro foi enviada antes da correção dos intervalos, reative o envio de macros, confirme a cópia local reconhecida e salve a atribuição de novo no disquete. Abrir o app ou carregar a cópia não regrava o mouse.

Ao atualizar um banco reconhecido, o aplicativo preserva a cópia local anterior em `antes-de-aplicar/macros/`. Se os eventos mudarem, desativa primeiro os vínculos envolvidos, confere, envia os blocos e restaura os vínculos com nova leitura. Uma interrupção pode deixar os botões na função original. O perfil bruto do mouse sozinho não permite recuperar sequências antigas. Para retirar um vínculo desconhecido, restaure explicitamente a função daquele botão na revisão manual.

O envio aceita até 60 eventos por sequência. Um clique ocupa dois eventos. As esperas acumuladas antes de uma ação vão até 65.535 ms. Teclas sem soltura, ações sem código e esperas finais avulsas são recusadas.

### Backup local

O M999 só confirma a importação depois de salvar os dados. Ao exportar para uma pasta local, o aplicativo grava um arquivo temporário antes de substituir a cópia anterior. Escolha um arquivo gravável que não seja um link simbólico. Em serviços que não fornecem um caminho local, use um arquivo novo e vazio ou salve primeiro no computador.

Com as ferramentas do F8 ocultas, clique em **Exportar perfil** no canto inferior esquerdo. Escolha o destino do JSON completo, que guarda os ajustes, as macros e as atribuições. Para guardar apenas uma sequência, selecione-a em **Macros** e clique em **Exportar macro**. Os dois botões abrem diretamente o seletor de arquivos. A macro usa `.mac` se a releitura conservar o nome, cada ação e cada espera. O aplicativo sugere `.json` quando a sequência exige esse formato, inclusive se houver uma pausa avulsa. Para escolher JSON explicitamente, pressione **F8** antes de exportar e selecione **Linux (.json)**. Para recuperar a cópia, use o ícone de importação na mesma barra.

### Importar do Windows

1. Copie o perfil `.json` e as macros `.mac` do M999 da Redragon para o Linux. Na instalação de referência, os perfis ficam em `%LOCALAPPDATA%\M999\mouse`. Guarde os originais.
2. No canto inferior esquerdo do M999 Linux, clique no primeiro ícone, **Importar perfil**, e escolha o JSON. O aplicativo reconhece o formato pelo conteúdo. O novo perfil aparece na lista. Nomes repetidos recebem um número.
3. Na aba **Macros**, use o primeiro ícone abaixo dos nomes, **Importar macro**, e selecione um arquivo `.mac` de texto. Repita para cada sequência.
4. Revise as ações e os intervalos. Se o perfil indicar só a posição de uma macro na memória, atribua a sequência correta na aba **Botões**. O aplicativo protege códigos desconhecidos e ignora caminhos para programas.

Importar cria uma cópia local. Essa ação não executa macros nem aplica o perfil no mouse. Com a gravação automática ativa, selecionar um perfil na lista ou salvar uma edição pode enviar os ajustes compatíveis. O envio do banco de macros requer confirmação separada.

### Exportar para o Windows

1. Faça um [backup local](#backup-local). Pressione **F8** para mostrar as opções de formato e clique em **Exportar perfil**.
2. Escolha **Windows (.json)**. O nome sugerido termina em `.windows.json`. O arquivo leva os cinco níveis de DPI com eixo único, a taxa USB, o debounce, os tempos de suspensão, a luz da base e os botões compatíveis. As preferências locais do ponteiro e vínculos com aplicativos ficam de fora.
3. Confira a lista de botões sem equivalente. Se concordar, marque a caixa para usar as funções padrão desses botões só na cópia para Windows. Uma posição na memória de um mouse pode apontar para outra sequência em outro dispositivo.
4. Em **Macros**, selecione a sequência, clique no último ícone abaixo dos nomes e escolha **Windows (.mac)**. No Windows, importe o perfil e as macros separadamente e refaça as atribuições. Escolher o formato é importante porque os dois tipos de perfil terminam em `.json`.

| [Exportar perfil](Previews/M999-Exportar-Perfil.png) | [Exportar macro](Previews/M999-Exportar-Macro.png) |
| --- | --- |
| ![Confirmação para usar a função original de Voltar na cópia](Previews/M999-Exportar-Perfil.png) | ![Escolha de JSON ou MAC para uma sequência de movimento](Previews/M999-Exportar-Macro.png) |

Na exportação em `.mac`, o aplicativo aceita até 60 eventos. Um clique usa dois. Cada espera pode somar até 65.535 ms. Solte todas as teclas. Coloque as pausas extras após a ação nas macros novas e antes dela nas antigas. Arquivos com identificador de data e hora do M999 usam as esperas após a ação. Arquivos das prévias com identificador UUID conservam a espera anterior. Para preservar exatamente os passos do editor, use **Linux (.json)**.

### Testar os exemplos

Na pasta do pacote extraído, execute o comando abaixo para usar o simulador com uma pasta de dados separada. Os perfis de teste ficam em `dados-de-teste`.

```bash
env XDG_CONFIG_HOME="$PWD/dados-de-teste" ./M999 --simulador
```

Importe [TesteM999.windows.json](Exemplos/TesteM999.windows.json). Confira o segundo nível ativo em **800 DPI**, a taxa de **500 Hz**, o quarto nível desmarcado, o debounce de **12 ms** e a luz fixa. Em **Macros**, importe [Movimento.mac](Exemplos/Movimento.mac). Compare com [Movimento-M999.json](Exemplos/Movimento-M999.json). Ambos mostram 80 unidades para a direita após 100 ms e 80 para a esquerda após 480 ms.

**Validação da Preview 5.** Em uma instalação isolada do programa da Redragon pelo Wine, o JSON de exemplo serviu de modelo para criar o primeiro perfil. O programa atribuiu nome e identificador novos e manteve todos os demais campos. O M999 Linux releu os ajustes. O teste pelo Wine ficou sem acesso ao mouse. A importação de perfil e macro pelo menu do aplicativo original no Windows ainda precisa ser conferida.

### Recursos locais e desempenho

- Em **Macros**, pressione **F8** para ver o triângulo de prévia e o botão de inserção manual. **Executar no Linux** exibe os passos e pede confirmação para uma reprodução local. Confira toda a sequência antes de iniciar. Há três segundos para trocar de janela. A reprodução envia teclas e movimentos à sessão ativa e para ao voltar ao M999. Usa `libevdev.so.2` e a permissão existente em `/dev/uinput`. Não há captura global. A suíte testa os eventos em memória.
- Em **Outros ajustes**, o botão do ponteiro chama `kcmshell6 kcm_mouse` no modo real. No simulador, ele continua editando o perfil local.
- Em **Desempenho**, os tempos de suspensão de Bluetooth e 2,4 GHz são campos do perfil lido pelo receptor.

## Testar a bateria

![Exemplo com resposta de bateria simulada de 68%](Previews/USB-F7-exemplo.png)

A imagem acima usa um receptor simulado com 68%. No teste com o M999 físico em 2,4 GHz, o receptor informou **88% • Sem recarga** fora da base, **88% • Carregando** na base e **89% • Carregando** em uma nova consulta. O Linux não publicou um percentual para esse mouse naquela sessão.

**Teste físico pelo cabo USB** — O M999 EVISION 0104 informou **100% • Carregando** ao abrir a janela da Preview 4, ao consultar com F7 e na atualização automática um minuto depois. O indicador USB e a bandeja mostraram o mesmo percentual. O Linux não forneceu uma medição própria. O raio reflete o sinal enviado pelo mouse. O zero provisório pelo cabo foi testado em simulação. Veja o [exemplo simulado do diagnóstico por cabo](Previews/USB-F7-Cabo.png).

1. Para usar o cabo, retire o receptor e ligue o cabo de dados diretamente ao M999. Para usar 2,4 GHz, solte o cabo do mouse e conecte o receptor na base ou no PC. Clique na bateria da tela principal ou aperte **F7**. Se solicitado, confirme a conexão e clique em **Monitorar** no receptor ou **Consultar** no cabo.
2. Para ver os detalhes, abra **F8 → Engrenagem → Diagnóstico USB**. Se necessário, confirme o M999 pela caixa à esquerda. **F5** atualiza a lista. **F6** confere apenas metadados pelo kernel.
3. Confira a linha **01**. Se ela estiver sem acesso, leia a seção de permissões antes de continuar. O acesso à linha 00 é desnecessário.
4. Clique em **Consultar** uma vez. O percentual recebido aparece no diagnóstico e, no modo real da mesma sessão, na tela principal e na bandeja. Em 2,4 GHz, coloque o mouse na base, aguarde alguns segundos e aperte **F7** no teclado para comparar. O receptor pode repetir um valor antigo quando o mouse está inativo.
5. Para registrar cada resultado, clique em **Guardar leitura** e depois **Exportar JSON** antes da próxima consulta. As leituras são salvas em `~/M999-relatorios/`. Para compartilhar uma falha, copie também a mensagem que aparece no rodapé.

A consulta é bloqueada com cabo e receptor presentes ao mesmo tempo, dispositivos duplicados, revisão ou descritor incompatível, ausência de confirmação ou uma troca de conexão. O programa confere fabricante, produto, porta, número da conexão, mapa de relatórios, barramento USB e identidade do arquivo HID aberto. O cabeçalho da resposta precisa corresponder ao pedido. A tela descarta a amostra em dois minutos, ao desconectar o dispositivo ou ao revogar a confirmação.

O receptor 0104 pode repetir o pedido com os campos de percentual e recarga zerados (`00 00`). Como essa resposta vazia é indistinguível de 0% sem recarga, o app aguarda uma leitura válida pelo restante do prazo de um segundo.

Nos testes da Preview 4, o receptor informou 88% antes da desconexão. Ao reconectar, primeiro faltou o nível e depois veio **0% com recarga**. Numa nova conexão o percentual voltou a 88%. Por isso, a janela diferencia o sinal de recarga da confirmação do nível. O diagnóstico e a exportação preservam o zero recebido. O indicador só mostra esse zero com recarga se a leitura válida anterior na mesma conexão já indicava bateria baixa (até 15%) ou se o Linux também indicar 0%. É uma regra de exibição. Se o mouse estiver realmente descarregado ao conectar, o nível pode ficar pendente até aparecer a primeira leitura positiva.

Na Preview 4 instalada no CachyOS, o receptor físico informou **88% • Sem recarga** e, com o mouse na base, **88% • Carregando**. O raio azul apareceu junto do percentual. A passagem direta de zero provisório para 88% na consulta automática seguinte, sem reconexão, foi reproduzida em simulação.

**Monitorar a bateria sem gravar ajustes.** Na janela principal, **F7 → Monitorar** (em inglês, **Monitor**) inicia a leitura periódica do receptor confirmado. Não exige vínculo de porta, leitura de perfil ou gravação automática. A interface 01 precisa de acesso de leitura e escrita para enviar a consulta. Mova o mouse fora da base e confira se o horário na bandeja avança mesmo quando o percentual é igual. Em repouso as consultas periódicas param e voltam com o uso. Para interromper, desmarque o receptor no diagnóstico USB. A autorização termina com a desconexão ou ao sair do programa.

No diagnóstico USB, **F7** continua fazendo uma consulta avulsa. Na sessão de gravação automática, a opção de bateria dessa sessão prevalece. A primeira consulta ocorre após a leitura do perfil, inclusive ao iniciar minimizado. Uma resposta vazia pode gerar até três novas consultas de bateria em intervalos de 5, 10 e 20 segundos. O aplicativo descarta tentativas atrasadas, por exemplo após a suspensão do computador.

**Ao voltar do cabo para 2,4 GHz**, deixe a chave do mouse em 2,4 GHz, conecte o receptor à porta vinculada e mova o ponteiro. O aplicativo descarta a medição do cabo e solicita o estado completo do receptor. O perfil pode ficar disponível antes da bateria. Se as três tentativas iniciais terminarem sem nível e sem sinal de recarga, o programa espera atividade do receptor. Durante o uso contínuo, tenta ler a cada 20 segundos por até 15 tentativas e depois passa a um minuto. Uma resposta válida restabelece o intervalo normal.

**Carga indisponível após iniciar ou reconectar.** O receptor pode repetir o pedido de bateria mesmo com o ponteiro funcionando. Se o movimento parar antes da próxima tentativa, a Preview 5 pode antecipar uma consulta após cerca de sete segundos para verificar se o mouse foi colocado na base. Uma nova resposta vazia não inicia um ciclo de consultas em repouso. Se o nível continuar ausente, mova o mouse na mesa, encaixe-o na base e confira a luz de carga.

**Carregando • Aguardando percentual.** No receptor de 2,4 GHz, a primeira indicação de recarga sem nível confiável inicia uma nova espera, mesmo após várias respostas vazias. As tentativas principais ocorrem após 5 segundos, mais 10 segundos e até seis intervalos de 20 segundos. Desde a versão 3.0.1, o app também consulta entre esses prazos, aproximadamente a cada cinco segundos, enquanto o receptor confirmar a recarga. Uma resposta vazia interrompe as consultas extras e preserva o próximo prazo. Duas respostas vazias seguidas devolvem o limite normal de três tentativas. Zeros repetidos não renovam a espera. Assim que o receptor informa o percentual, a bandeja mostra o nível e o horário da resposta.

**Teste físico da troca no CachyOS com KDE.** O M999 informou **94% • Carregando** pelo cabo. Após recolocar o cabo na base, a bandeja mostrou **98% • Sem recarga** cerca de 1,3 segundo após a detecção do receptor 0104. Uma consulta independente confirmou o percentual. O mouse ficou ligado, sem F7, e o aplicativo continuou no mesmo processo. Os 213 bytes do perfil e dos botões permaneceram iguais. Neste ciclo, a resposta chegou na primeira consulta. A recuperação após várias respostas vazias foi verificada em simulação.

O intervalo normal é de cinco segundos após a resposta, mais o tempo até a próxima verificação USB. Pelo cabo, as consultas continuam na bandeja. Em 2,4 GHz, fora da base, a próxima varredura com atividade dispara a leitura quando o intervalo já passou. O Linux fornece o contador de transferências USB da porta em `urbnum`. A varredura ignora os comandos do próprio M999 e variações de até quatro transferências por amostra. Esse filtro leva em conta um pequeno aumento observado no receptor parado. É um indício de uso do receptor. O programa não lê movimentos, cliques ou teclas para essa finalidade. Sem o contador, use **F7** para atualizar em 2,4 GHz.

**Recarga na base.** A base não tem identificação USB independente. Após cerca de sete segundos de pausa no movimento, o programa verifica o encaixe. A verificação também considera o movimento que coincidiu com uma resposta vazia do receptor. Se o mouse se mover durante a conferência e o receptor ainda indicar que está fora da base, o aplicativo espera uma nova pausa para conferir a recarga. A primeira amostra do contador USB após a consulta desconta o pedido e a resposta, além da margem de quatro transferências do receptor em repouso.

Enquanto o receptor confirmar recarga com percentual conhecido, as consultas continuam a cada cinco segundos aproximadamente, mesmo sem movimento. Ao retirar o mouse, mova o ponteiro. Se o receptor repetir o estado anterior ou o Linux não registrar atividade na troca, use F7 para conferir.

**Teste da base no CachyOS com KDE.** Na versão anterior, a bandeja ficou na última leitura de 95% enquanto uma consulta independente já indicava 96% carregando. Com a correção, a janela ficou oculta e o receptor 0104 informou **96% → 99% → 100% carregando** em três leituras automáticas, separadas por cerca de um minuto. A primeira leitura já indicava carga. Na retirada, a bandeja mudou para **100% sem recarga** cerca de 7,5 segundos após a última atividade. O aplicativo não abriu o canal novamente durante o restante do repouso. Com a suspensão mantida em 3 e 3 minutos, uma verificação independente aos 200 segundos confirmou que o mouse dormia.

Após dois minutos, se o Linux não informar um nível atual, a bandeja pode mostrar o último percentual confirmado do receptor com horário. Esse histórico não alimenta as consultas periódicas, o indicador de recarga nem os avisos de bateria baixa. Desconectar, mudar a conexão ou retirar a confirmação descarta o histórico.

**Teste na bandeja do KDE em 2,4 GHz.** Com a suspensão temporariamente em 1 e 2 minutos, o M999 físico informou **100% • Sem recarga** durante o uso. A janela ficou oculta. Aos 60 segundos, o contador USB avançou quatro unidades e o programa ignorou a variação. Não houve abertura da interface de configuração durante os 132 segundos de repouso. A bandeja passou a exibir **Última leitura** com horário. Ao final, uma verificação independente confirmou que o mouse dormia. Ao mover o mouse, a bandeja voltou a mostrar a medição atual sem F7. Após restaurar 3 e 10 minutos, os 213 bytes do perfil e dos botões coincidiram com a leitura original. A atualização pelo cabo com a janela oculta foi simulada nessa etapa.

**Primeiro teste da Preview 5 na bandeja do KDE, com o intervalo antigo.** Com o M999 físico, o indicador passou de **91% sem recarga** na mesa para **91% carregando** na base. Pelo cabo direto, passou de **91% para 92% carregando** em cerca de um minuto. Ao reconectar o receptor, a bandeja exibiu **98% sem recarga** em 8,4 segundos, após uma nova tentativa automática. A janela permaneceu oculta durante todo o teste, sem F7 nem reinicialização. Houve uma diferença de seis pontos percentuais entre a última leitura pelo cabo e a primeira pelo receptor. Em um novo teste com o aplicativo fechado, a última resposta do cabo indicou 94% com recarga. O receptor retornou 98% sem recarga e depois 97%, 96% e 95%. A diferença já aparece nas respostas USB. A Preview 5 exibe o número recebido de cada conexão, sem compensação fixa nem estimativa. A hora indica quando o aplicativo recebeu a resposta. O mouse pode levar mais tempo para mudar o nível informado.

No mesmo teste da Preview 5, com o mouse parado fora da base, a bandeja passou a exibir **Última leitura • 94% • 22:08** após dois minutos. A interface de configuração ficou sem novos acessos por cerca de três minutos, até uma consulta independente confirmar que o rádio estava sem conexão ativa. Ao mover o mouse, a bandeja voltou a mostrar **94% • Sem recarga** na primeira atualização, sem F7. Os tempos de suspensão foram preservados.

**Teste da atualização em uso na Preview 5.** Na cópia com o intervalo de cinco segundos, o KDE recebeu a leitura do cabo a cada 5,6 a 6,1 segundos e passou de 94% para 95% carregando. Após a troca, a primeira leitura válida do receptor foi de 98% sem recarga. A bandeja atualizou para 97% e uma consulta independente após encerrar o aplicativo confirmou 97%. O horário da dica muda a cada resposta válida mesmo quando o nível continua igual.

**Teste da base na Preview 5 instalada.** Quando o encaixe coincidiu com a consulta, a bandeja ficou em 100% sem recarga enquanto o receptor já informava 99% carregando. O teste em `Tests/BateriaBandeja.cs` reproduziu essa sequência e confirmou a correção. No novo teste físico, com a janela oculta, a bandeja passou de **99% sem recarga** para **99% carregando** em cerca de oito segundos. O horário avançou a cada seis segundos na base. Ao retirar o mouse, o indicador voltou a **99% sem recarga** sem usar F7.

Se a consulta falhar ou a amostra expirar, o aplicativo volta a usar a bateria do próprio mouse publicada pelo Linux, caso exista. Sem uma fonte válida, o diagnóstico indica **Não informada**. Leituras guardadas para exportação permanecem como registros históricos com horário.

A exportação mantém o formato `m999-diagnostico-usb-v2`. O percentual, a indicação de recarga e a hora ficam no campo opcional `bateria_cabo` ou `bateria_receptor`, conforme a conexão. Os campos `bateria_linux` e `carregando_linux` continuam reservados a informações publicadas pelo kernel. O relatório inclui apenas os dispositivos selecionados e eventos correspondentes, sem números de série, cliques, teclas ou pacotes HID brutos. Limpe o histórico antes de exportar se quiser omitir os eventos. Confira os nomes dos dispositivos antes de compartilhar o arquivo.

## Permissão temporária

O Linux pode deixar visível o descritor em `/sys` e negar acesso ao arquivo correspondente em `/dev`. O diagnóstico exibe essas duas informações separadamente. A detecção passiva funciona sem elevação de privilégios.

Se necessário, leia [Linux/permitir-receptor.sh](Linux/permitir-receptor.sh) e rode o script como usuário comum. Sem argumentos ele procura um único receptor Telink compatível. Com `--cabo`, procura um único M999 EVISION por cabo. O script recusa os dois modos conectados ao mesmo tempo. Depois de digitar M999 e autorizar o sudo, o utilitário [setfacl](https://man.archlinux.org/man/setfacl.1.en) concede leitura e escrita à conta atual somente no nó da interface 01. O script preserva permissões específicas já existentes. Requer os utilitários de acl e sudo.

**A permissão vale para todos os processos da sua conta.** No receptor, a interface também declara funções de teclado. O aplicativo ignora relatórios alheios à consulta e não salva os pacotes recebidos. Desconecte o cabo ou o receptor autorizado para encerrar a permissão temporária. Fechar o app ou desligar só o mouse mantém o receptor conectado. O instalador pessoal `./instalar.sh` do pacote portátil não instala regras de sistema. Nunca execute M999 com sudo.

## Referências técnicas

O protocolo experimental usa as observações do projeto independente [Wireless Device Battery Monitor, de krisgfx9](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/2c90c5c0b35dce82df7c3b0258453d1f63767e13/src/drivers/redragon_evision.cpp) e o comportamento do [transporte para Linux](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/2c90c5c0b35dce82df7c3b0258453d1f63767e13/src/linux/hid_linux.cpp). A documentação [hidraw do Linux](https://docs.kernel.org/hid/hidraw.html) explica o acesso aos relatórios.

O programa original do M999 usa duas consultas de estado. Na interface 01, o relatório de saída 04 tem 64 bytes. Os bytes 1 e 2 contêm a soma dos bytes 3 a 63 em ordem de byte menos significativo primeiro. O Linux usa `04 20 00 1A 06 00 00` para o bloco de seis bytes do receptor e `04 1C 00 1A 02 00 00` para os dois bytes do cabo. O restante do pedido é zero. A resposta precisa repetir o cabeçalho do modo atual, indicar sucesso no byte 7 e trazer todo o bloco solicitado. Os bytes 8 e 9 indicam percentual e recarga.

## Arquivos principais

| Código | Responsabilidade |
| --- | --- |
| [Usb/LeitorUsb.cs](Usb/LeitorUsb.cs) | Filtrar aparelhos antes de consultar suas interfaces e baterias. |
| [Usb/DescritorHid.cs](Usb/DescritorHid.cs) | Interpretar os formatos de dados anunciados pela interface. |
| [Linux/HidLinux.cs](Linux/HidLinux.cs) | Consultar permissões, selecionar a interface do fabricante e conferir metadados. |
| [Usb/SessaoUsb.cs](Usb/SessaoUsb.cs) | Compartilhar as leituras assíncronas com as janelas e a bandeja. |
| [Telas/ConexaoReal.cs](Telas/ConexaoReal.cs) | Atualizar a tela e o estado da bateria sem perder a aba aberta. |
| [Linux/PerfilReceptor.cs](Linux/PerfilReceptor.cs) | Validar o modelo, ler os blocos do perfil e conferir as gravações. |
| [Linux/PerfilCabo.cs](Linux/PerfilCabo.cs) | Identificar o cabo direto e limitar os comandos aos ajustes selecionados. |
| [Core/PerfilMouse.cs](Core/PerfilMouse.cs) | Converter os campos e preservar os dados fora da seleção. |
| [Core/ComandosMouse.cs](Core/ComandosMouse.cs) | Interpretar as funções de três bytes dos botões. |
| [Core/MacrosMouse.cs](Core/MacrosMouse.cs) | Validar eventos e montar o banco das macros escolhidas. |
| [Core/BancoEnviado.cs](Core/BancoEnviado.cs) | Guardar os eventos e comparar os vínculos com a cópia local. |
| [Core/EdicoesMouse.cs](Core/EdicoesMouse.cs) | Reunir as edições autorizadas e evitar gravações redundantes. |
| [Telas/Automatico.cs](Telas/Automatico.cs) | Controlar a sessão automática, a pausa e a bateria. |
| [Core/ArquivosWindows.cs](Core/ArquivosWindows.cs) | Importar o perfil e converter os eventos do Windows. |
| [Core/PerfilWindows.cs](Core/PerfilWindows.cs) | Gerar uma cópia do perfil para a Redragon. |
| [Telas/Arquivos.cs](Telas/Arquivos.cs) | Escolher o formato de exportação e revisar os botões sem equivalente. |
| [Telas/PerfilReal.cs](Telas/PerfilReal.cs) | Carregar perfis e confirmar mudanças. |
| [Telas/RevisaoPerfil.cs](Telas/RevisaoPerfil.cs) | Conferir os botões preservados e reconhecer a cópia de macros antes de enviar. |
| [Linux/MacroLinux.cs](Linux/MacroLinux.cs) | Reproduzir a sequência local após a confirmação. |
| [Usb/RelatorioUsb.cs](Usb/RelatorioUsb.cs) | Guardar as etapas e exportar dados selecionados. |

## Compilar e testar

Use o SDK .NET 10 no Linux x86-64. A primeira restauração precisa baixar as dependências do NuGet. Os testes de macros usam `libevdev.so.2` até no modo em memória. O pacote é `libevdev` no CachyOS e `libevdev2` no Ubuntu.

O [GitHub Actions](.github/workflows/testes.yml) compila o projeto e executa os testes a cada envio de código e pull request. Para repetir a validação localmente, rode estes comandos sem sudo. O teste do instalador usa um diretório temporário, provoca falhas durante a atualização e verifica a recuperação. A verificação da regra USB simula eventos do udev.

```bash
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj -c Release --no-restore
dotnet run --project Tests/Tests.csproj -c Release --no-build -- ./Capturas
make test-install
```

Para abrir o aplicativo, execute `dotnet run --project M999.csproj`. Uma segunda abertura restaura a janela existente. Para iniciar em um modo específico, encerre a instância anterior, inclusive na bandeja.

```bash
dotnet run --project M999.csproj -- --real
dotnet run --project M999.csproj -- --simulador
dotnet run --project M999.csproj -- --diagnostico
dotnet run --project M999.csproj -- --listar-usb
dotnet run --project M999.csproj -- --verificar-hid
```

Com `--diagnostico`, o terminal mostra o resultado das ações manuais de F6 e F7, inclusive erros. Ao fechar essa janela independente, a sessão termina. Use `--real` e abra **Diagnóstico USB** dentro do aplicativo para compartilhar a leitura com a janela principal e a bandeja.

A opção `--verificar-hid` usa identificação automática. Para um receptor que exija confirmação manual, use F6 na janela do diagnóstico. No terminal, a saída 2 indica falha ao listar USB, a 3 indica ausência de um alvo identificado para a conferência e a 4 indica que a conferência não foi concluída.

A suíte abre janelas sem monitor físico, usa arquivos temporários e simula a resposta do sistema para conferir a identidade HID. No Windows, a simulação adapta os nomes das pastas USB e dispensa links simbólicos. O primeiro comando executa todos os testes. Para limitar a execução, escolha `--so-interface` para a interface, `--so-troca` para perfis com macros, `--so-usb` para a integração USB ou `--so-perfil` para o protocolo em memória. O último comando gera o pacote portátil no Linux em uma nova pasta dentro de Pacotes.

```bash
dotnet run --project Tests/Tests.csproj -- ./Capturas
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-interface
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-troca
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-bandeja
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-usb
dotnet run --project Tests/Tests.csproj -- --so-perfil
bash Linux/publicar.sh
```

As variáveis opcionais `M999_TESTE_RADIO` e `M999_TESTE_CABO` aceitam os dois relatórios de referência da Preview 2, gerados sem acesso HID ou bateria publicada pelo Linux. Também aceitam relatórios com uma consulta do receptor ou do cabo na primeira etapa. A suíte verifica a confirmação, o percentual, o estado de recarga e o horário. Cada arquivo acrescenta três verificações. Os relatórios pessoais ficam fora do pacote.

Para testar o perfil padrão da Redragon, defina `M999_TESTE_PADRAO_WINDOWS` com o caminho para o arquivo original `DefaultData/Mouse.json` do M999. A suíte confere os 213 bytes do exemplo em memória e compara todo o JSON gerado, exceto o identificador. Para testar uma macro de até 60 eventos exportada no Windows, defina `M999_TESTE_MAC_WINDOWS` com o caminho para o arquivo `.mac`. A suíte compara nome, ações e intervalos após a conversão. Esses arquivos externos são opcionais e ficam fora do repositório.

A suíte também aceita um relatório de um aparelho incompatível para testar o filtro. Defina a variável `M999_TESTE_EXCLUIDO` com o caminho de um relatório contendo uma etapa e execute os testes. Essa amostra é opcional e não acompanha o projeto.

As marcas e as imagens do instalador original pertencem aos respectivos titulares. Consulte as [licenças das bibliotecas](Licencas/).

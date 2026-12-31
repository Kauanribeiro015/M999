# M999 Ultra 3.0 para Linux

A versão estável abrange o M999 de revisão 0104 pelo receptor de 2,4 GHz ou pelo cabo USB de dados, uma conexão por vez. A referência foi o programa da Redragon fornecido pelo usuário. O aplicativo Linux funciona sem Wine no uso diário.

## Bateria no login após a 3.0.2

Na compilação local de 30/12/2026, o receptor Telink 0104 passou de **100% carregando** para **100% sem recarga** ao sair da base. O indicador registrou mais duas medições sem recarga enquanto o mouse estava em uso.

Com o receptor vinculado à porta e a gravação de ajustes desativada, o serviço de início do KDE abriu uma instância na bandeja e nenhuma janela visível. O M999 recebeu duas leituras de **100% sem recarga** com 13 segundos de diferença, sem F7.

**Após reiniciar o computador**, o KDE iniciou o M999 na bandeja 18 segundos depois do início do sistema. A interface 01 ficou acessível na porta vinculada sem nova autorização. Com o mouse fora da base, a bandeja indicou **100% sem recarga**. Ao mover o mouse, o horário da medição avançou duas vezes, com seis segundos entre as duas últimas leituras. O aplicativo manteve uma única instância, sem janela visível e sem ativar a gravação automática.

Passaram 1.174 verificações, incluindo 118 de bateria na bandeja. [Os testes em memória](../Tests/BateriaBandeja.cs) cobrem permissão atrasada, perda do vínculo, revogação da confirmação e reconexão sem comandos de perfil. A regra de acesso passou nas simulações de conexão e alteração das interfaces 00 e 01.

## Versão 3.0.2

[Baixar para Linux x86-64](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.2/M999-3.0.2-Linux-x64.tar.gz) · [SHA-256](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.2/M999-3.0.2-Linux-x64.tar.gz.sha256) · [Repetir os testes](../GUIA.md#compilar-e-testar)

A instalação pessoal no CachyOS com KDE passou da 3.0.1 para a 3.0.2. Os perfis e as regras USB permaneceram idênticos. As 1.153 verificações locais passaram, incluindo a captura de Tab e Esc, a navegação fora do campo de atalhos e a perda do vínculo USB durante a autorização.

### Atalhos nos botões laterais

Os seis atalhos funcionaram no M999 físico tanto pelo cabo USB direto (EVISION 0104) quanto pelo receptor de 2,4 GHz (Telink 0104). Em cada conexão, o teste registrou a pressão e a soltura dos dois laterais.

| Teste | Lateral traseiro | Lateral dianteiro | Resultado nas duas conexões |
| --- | --- | --- | --- |
| Teclado | Tab | Esc | A janela em foco recebeu as duas teclas. |
| Multimídia | Volume − | Volume + | O volume do KDE caiu de 100% para 95% e voltou a 100%. |
| Escritório | Selecionar tudo (Ctrl+A) | Localizar (Ctrl+F) | A janela de teste recebeu A e F com o Ctrl direito. |
| Após restaurar | Voltar | Avançar | A janela recebeu os cliques X1 e X2. |

**Gravação automática.** A versão instalada usou um perfil temporário com a interface renderizada fora da tela. Na porta já vinculada, a opção **Confirmar e ativar** do painel F8 preservou os ajustes do mouse. Com o painel oculto, cada clique no disquete gravou uma atribuição. As leituras confirmaram que só os botões escolhidos mudaram. Nenhuma macro foi enviada.

**Restauração.** Duas leituras finais em cada teste coincidiram com os 213 bytes originais, incluindo 800 DPI, 1.000 Hz e debounce de 6 ms. No teste de Tab e Esc pelo cabo, os cliques de Voltar e Avançar foram conferidos em janelas separadas. A configuração permaneceu idêntica após reconectar o cabo. Na rodada de multimídia e escritório, a mesma janela recebeu os dois cliques restaurados.

O serviço de início do KDE reabriu o aplicativo na bandeja, leu o perfil e ativou a gravação de ajustes na sessão já aberta, sem reiniciar o PC.

### Verificação do pacote

Para verificar o download, salve os dois arquivos na mesma pasta e execute `sha256sum -c M999-3.0.2-Linux-x64.tar.gz.sha256`.

```text
00247c407043c12e960213fde3e106123958a1cd23ca41bb1fb138c7d3a6fae4  M999-3.0.2-Linux-x64.tar.gz
```

## Versão 3.0.1

[Baixar para Linux x86-64](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.1) · [Instalação](../README.md#instalação) · [Repetir os testes](../GUIA.md#compilar-e-testar)

**Bateria em 2,4 GHz.** No CachyOS com KDE, reconectamos a base com o M999 encaixado e o aplicativo na bandeja. O receptor Telink 0104 indicou recarga em menos de um segundo. As primeiras 18 respostas trouxeram zero no campo de nível. O aplicativo manteve o percentual pendente e repetiu a consulta a cada cinco segundos aproximadamente, sem F7.

O primeiro valor válido chegou 90,74 segundos após o sinal de carga. A bandeja já mostrava **94% carregando** 60 ms depois da resposta USB. Ao tirar o mouse da base, a indicação mudou automaticamente para **94% sem recarga**. O intervalo menor reduz a espera do aplicativo entre consultas. O tempo até o receptor informar o percentual pode variar.

**Perfis.** Antes da correção da bateria, a troca pela bandeja na 3.0.1 levou o M999 de 800 para 1.600 DPI. Na volta a 800 DPI, os 213 bytes dos ajustes e botões coincidiram com a leitura original. O teste da bateria preservou os perfis locais e as regras USB.

**Testes automatizados.** A compilação do pacote passou em 1.125 verificações locais, incluindo 97 de bateria na bandeja. A suíte cobre o repouso, as respostas vazias, o fechamento durante a gravação, a instância única e falhas ao importar ou exportar dados. O teste separado `make test-install` verificou instalação, atualização, recuperação após falhas, conflitos de arquivos e remoção em uma pasta temporária.

Para conferir o arquivo baixado, salve o pacote e a soma na mesma pasta e execute `sha256sum -c M999-3.0.1-Linux-x64.tar.gz.sha256`.

```text
f2671ca789c2af1b8464fd135c4fe3b31805008fa4914dd815c0d51d90600145  M999-3.0.1-Linux-x64.tar.gz
```

## Versão 3.0.0

[Versão 3.0.0 e pacote Linux](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.0) · [Baixar a comparação interativa em HTML](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/Comparacao-M999-3.0.html)

## Comparação de 29/12/2026

O Windows nativo estava indisponível. No CachyOS, uma leitura do receptor Telink 0104 encontrou **800 DPI, 1.000 Hz, debounce de 6 ms e luz fixa**. A bateria informou 98% sem recarga na coleta inicial. O percentual nos pares de capturas reproduz essa leitura.

O executável original foi aberto no Wine em uma sessão gráfica isolada, sem rede nem acesso ao USB real. Um receptor virtual reproduziu a identificação, os ajustes, os botões e o estado de bateria capturados no Linux. A ordem das coleções do descritor virtual foi adaptada para o Wine reconhecer a interface de configuração. O ambiente registrou os pedidos de gravação e os respondeu em memória. Esse procedimento permite observar as decisões do programa. A aceitação desses comandos pelo aparelho exige um ensaio físico separado.

| Operação | Comportamento conferido e aplicado na 3.0 |
| --- | --- |
| Adicionar e duplicar perfis | O perfil em uso continua selecionado. A cópia recebe um sufixo. Nenhum dos dois comandos aplica o novo perfil. |
| Escolher um perfil | No original, a alternância entre dois perfis selecionou 800 e 1.600 DPI, 1.000 e 500 Hz, 6 e 12 ms. No Linux a aplicação depende da gravação automática e da validação das atribuições. |
| Restaurar e excluir | Na sessão automática, confirmar a ação aplica os ajustes compatíveis do perfil resultante. Restaurar conserva as macros e repõe a função padrão dos botões no perfil. |
| Biblioteca | A lista de macros novas acompanha os perfis. Cada perfil mantém suas atribuições e sua própria autorização de envio. Sequências antigas ou importadas ficam independentes. |
| REC e STOP | Teclas e botões inseridos na janela geram linhas de pressionar e soltar. O clique em STOP fica fora da sequência. Esc e perda de foco descartam os eventos provisórios. |
| Intervalos | Nas macros novas, o tempo na linha sucede a ação. A gravação medida termina em 10 ms. A opção de tempo fixo começa desligada nos perfis novos de uma instalação limpa. As prévias conservam a posição anterior das pausas. |
| Configurações | O painel normal identifica o mouse como MS e mostra a revisão USB com o prefixo V. O Linux deixa um traço em Atualizações porque não consulta o servidor do fabricante. A versão do app fica em Sobre e no F8. |

![Macro de teste da 3.0 com K, clique esquerdo e M no editor em inglês](../Previews/3.0-Macros.png)

### Conferência dos intervalos

O programa da Redragon gravou K, clique esquerdo e M. A macro original trouxe esperas de 60, 192, 90, 270, 60 e 10 ms. A [verificação da 3.0](../Tests/Paridade30.cs) compara os 24 bytes dos seis eventos e os três bytes da atribuição a Avançar com os capturados no Wine. A conferência cobre esses campos. Cabeçalhos reservados e o conteúdo integral da memória do mouse ficam fora da comparação.

Na instalação isolada, o executável portátil registrou a mesma ordem de teclas e cliques com intervalos medidos pela própria janela. Os tempos reais variam entre gravações. Os testes também cobrem as pausas de até 65.535 ms, o formato das prévias e a persistência da biblioteca compartilhada.

## Instalação no CachyOS

A compilação terminou sem erros ou avisos. A suíte completa passou em **1.090 verificações** com a compilação de desenvolvimento e novamente com a biblioteca do pacote Linux x86-64. O teste de inicialização automática foi repetido em pastas independentes. O instalador foi conferido em diretórios temporários de instalação e configuração. O executável abriu a janela de 1.000 × 640 e identificou a ausência do dispositivo no ambiente isolado. A gravação local de K, clique e M foi feita no modo de simulação.

Após a cópia de segurança da Preview 6, o serviço de início do KDE abriu a versão 3.0.0 na conta real. O menu e a inicialização apontaram para a mesma instalação. O arquivo de preferências e os dois perfis permaneceram idênticos. Não houve reinicialização do computador nesta rodada.

O M999 em 2,4 GHz confirmou o perfil e a gravação automática de ajustes ficou ativa, sem envio de macros. A janela e a bandeja mostraram **95% sem recarga**. Uma primeira conferência independente foi interrompida por falta de confirmação do aparelho. A repetição concluiu a leitura de **800 DPI, 1.000 Hz, 6 ms e luz fixa**. Os **87 bytes do perfil e os 126 bytes dos botões** coincidiram com a coleta anterior à troca. Nenhum ajuste foi gravado no aparelho nesta comparação.

## Instalador pelo Makefile

O [instalador do código-fonte](../README.md#instalação) foi acrescentado após a publicação do pacote portátil 3.0.0. No CachyOS x86-64, `sudo make install` usou o SDK .NET 10 da conta comum. O executável instalado respondeu a `m999 --version` e `m999 --listar-usb` sem sudo. Esses comandos verificam a instalação e enumeram as interfaces sem solicitar a bateria ou alterar o mouse.

| Receptor Telink 0104 em 2,4 GHz | Antes | Após instalar | Após remover a regra |
| --- | --- | --- | --- |
| Porta com vínculo anterior, HID 01 | Ler e gravar | Ler e gravar | Vínculo preservado |
| Outra porta, HID 01 | Sem acesso | Ler e gravar | Sem acesso após desconectar e reconectar na mesma porta |
| HID 00 nas duas portas | Sem acesso | Sem acesso | Sem acesso |

Nas duas portas, o udev apresentou `M999_ULTRA=receptor` apenas na interface 01 durante a instalação. Após `sudo make uninstall`, a marca desapareceu. Na porta sem vínculo, a permissão de leitura e escrita da conexão atual persistiu até desconectar o USB.

O executável pessoal, os atalhos do menu e da inicialização e as duas regras manuais mantiveram as mesmas somas SHA-256. Ao retornar à porta original, o aplicativo pessoal na bandeja leu o perfil e reativou a gravação automática de ajustes sem enviar macros. A carga ficou indisponível no início. Ao colocar o mouse na base, a bandeja indicou recarga e, cerca de 100 segundos depois, mostrou **95% carregando** sem F7.

### Cabo USB em outra porta

No CachyOS, conectamos o M999 diretamente pelo cabo de dados a uma porta sem vínculo manual. O receptor estava desconectado. O Linux identificou o mouse como EVISION `320f:22a4`, revisão `0104`.

| Etapa | HID 01 | HID 00 e 02 |
| --- | --- | --- |
| Antes da instalação | Sem acesso | Sem acesso |
| Após `sudo make install` | Leitura e escrita | Sem acesso |
| Após reconectar o cabo na mesma porta | Leitura e escrita, sem pedir senha | Sem acesso |
| Após `sudo make uninstall`, ainda conectado | Leitura e escrita | Sem acesso |
| Após desconectar e reconectar o cabo | Sem acesso | Sem acesso |

O udev aplicou `M999_ULTRA=cabo` e `uaccess` apenas à HID 01. Confirmamos a permissão abrindo o dispositivo para leitura e escrita como usuário comum, tanto após a instalação quanto após a reconexão. Fechamos o dispositivo sem transferir dados. A regra não criou o vínculo de gravação automática `/dev/m999/cabo-0104`.

A desinstalação retirou as duas marcas do udev imediatamente. A permissão da conexão atual só terminou ao desconectar o cabo. O executável pessoal, o atalho, a inicialização do KDE e os vínculos manuais permaneceram intactos.

### Como verificar o instalador sem instalar no sistema

Use `make test-install` sem sudo para testar instalação, atualização, conflitos e remoção em uma pasta temporária. O teste também valida a regra e, quando o udev permite, simula os eventos de conexão e alteração nas interfaces presentes. A suíte do aplicativo passou novamente nas 1.090 verificações.

## Como repetir

Use o SDK .NET 10 no Linux. Os testes abaixo usam uma configuração temporária. Os pares de referência do Linux são gerados em Capturas com nomes iniciados por 3.0. O instalador proprietário, as respostas USB pessoais e os arquivos de configuração do usuário ficam fora do repositório.

```bash
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- ./Capturas
bash Linux/publicar.sh
```

O pacote contém o runtime. Na pasta do arquivo gerado, execute `sha256sum -c M999-3.0-Linux-x64.tar.gz.sha256`. Uma recompilação pode ter outro hash. O arquivo desta rodada teve SHA-256 `cd9abaa2960104d2d988e735363cf9cd8b725ec4f01e162869d4b954d455e7ab`.

![M999 Ultra 3.0 instalado no CachyOS, com o receptor de 2,4 GHz e 95% de bateria](../Previews/M999-3.0-CachyOS.png)

## Escopo e limites

Os [ensaios físicos da Preview 6](VALIDACAO-PREVIEW-6.md) documentam a troca de macros autorizadas nas duas conexões e a bateria na base de carregamento. A [Preview 5](VALIDACAO-PREVIEW-5.md) inclui outras medições no aparelho. A conferência desta versão preservou as permissões de gravação e a leitura ao iniciar.

A comparação em Windows nativo com o mouse físico permanece em aberto. As fontes e alguns espaçamentos podem variar entre Wine e Avalonia. O Linux abre as opções de ponteiro do KDE, mantém as ferramentas adicionais no F8 e exige autorização para substituir macros. O banco de eventos antigo não pode ser lido do mouse. Atualização de firmware, pareamento e conexão Bluetooth direta ficam fora desta versão. A retomada da suspensão do PC na BC-250 foi adiada a pedido do usuário.

# King Ultra M999 • 3.0 Preview 6 em desenvolvimento

Este é um projeto independente em C# com Avalonia e .NET 10. Converse em português do Brasil, com respostas diretas e sem aula de C# a menos que seja solicitada. Mantenha o projeto dedicado ao Redragon King Ultra M999 e preserve o visual das quatro abas. Consulte o README.md para a apresentação, o GUIA.md para os procedimentos e o LEIA-ME.txt para o pacote portátil.

## Preferência permanente do projeto

Reproduza no Linux a aparência **e o comportamento** do aplicativo original da Redragon para Windows. Antes de mudar a experiência padrão, confira o mesmo estado no original ou nas referências disponíveis. Preserve a ordem dos controles e os passos necessários para usar cada função. Sem pedido explícito do usuário, não acrescente botões, avisos, telas ou etapas visíveis que o original não tenha. As ferramentas específicas do Linux ficam ocultas no **F8**. Preserve as proteções de gravação e documente qualquer diferença necessária. A interoperabilidade entre os dois programas é opcional.

Ao retomar em outra sessão, leia [CONTINUAR.md](CONTINUAR.md), os [resultados da Preview 6](docs/VALIDACAO-PREVIEW-6.md) e os [testes físicos da Preview 5](docs/VALIDACAO-PREVIEW-5.md). Use o código e os testes do repositório mesmo sem acesso à conversa anterior. A [próxima verificação](CONTINUAR.md#proposta-para-a-preview-6) é a bateria após iniciar e retomar o PC.

## Ponto em que paramos

- A referência visual da Preview 6 é o instalador original do M999 fornecido pelo usuário. Preserve as quatro abas de `DeviceProfile.xml` e o menu padrão de `Skin/menu.xml` com Configurações, Sobre e Sair. As ações adicionais da bandeja, a [revisão de botões](Telas/RevisaoPerfil.cs) e os avisos de pendências pertencem somente ao F8. A bateria continua na dica da bandeja. Veja [a conferência do original](docs/VALIDACAO-PREVIEW-6.md).
- Para repetir a [troca de perfis com macros](Tests/TrocaMacros.cs) com dados de teste, execute `dotnet run --project Tests/Tests.csproj -- ./Capturas --so-troca`. Veja as [medições no M999 físico](docs/VALIDACAO-PREVIEW-6.md#medições-no-m999-físico). A troca entre perfis já autorizados deve funcionar com o F8 oculto. Cada autorização pertence ao perfil original, aos vínculos e aos eventos conferidos na mesma sessão. Confira todos os vínculos ativos e a cópia local antes de substituir um banco vinculado. Se o banco coincidir com a cópia, confira a leitura sem regravar. A tabela de botões não revela os eventos.

- A Preview 5 tem como objetivo reproduzir no Linux a interface e as funções do M999 para Windows. O aplicativo funciona de forma independente. A exportação comum abre direto o seletor para o backup JSON. Com F8 ficam disponíveis os demais formatos em `Telas/Arquivos.cs`. No JSON para Windows, só use a função padrão em um botão sem equivalente após confirmação explícita. Mantenha as macros em arquivos `.mac` separados. Importar ou exportar não autoriza enviar comandos ao mouse.
- `Tests/CompatibilidadeWindows.cs` compara os exemplos e aceita arquivos de referência opcionais. `Tests/SeletorArquivos.cs` exercita a janela com seletores simulados. O teste do perfil no Wine usou a criação do primeiro perfil. A importação pelo menu do programa original no Windows ainda precisa ser validada.

- As Previews 4 a 6 mantêm os caminhos de dados, instalação e inicialização da Preview 3. O painel F8 exibe uma dica sobre “No mouse” com os valores da última leitura confirmada. Veja os testes de desempenho em `Tests/Desempenho24.cs` e os resultados com o receptor físico no GUIA.md.
- No CachyOS, foram testadas as quatro taxas, três intervalos de clique, suspensão do mouse, três opções de iluminação, dois atalhos laterais e uma macro de movimento nos cinco modos. As funções originais foram restauradas. O banco de eventos não pode ser relido. A macro de teste ficou sem vínculo. Mantenha os ensaios físicos separados da suíte em memória.

- O alvo é o Linux no CachyOS com KDE. O aplicativo da Redragon para Windows serve de referência visual e funcional. A branch de desenvolvimento é `codex/interface-m999-windows`. O acesso ao receptor usa o hidraw do Linux. A versão instalada reconheceu o receptor vinculado ao iniciar no KDE e ativou a gravação de ajustes sem enviar macros.
- Na aba Macros, REC e STOP compartilham a barra do editor. As linhas provisórias são descartadas com Esc ou ao perder o foco da janela. O limite de 10 caracteres se aplica à edição do nome. Arquivos anteriores podem ter até 24. Inserção manual e prévia ficam no F8. Veja `Tests/MenuMacro.cs` e `Tests/SeletorArquivos.cs`.
- O disquete permite autorizar uma primeira macro na sessão de gravação de ajustes. A confirmação é separada, restrita ao perfil e à conexão. Uma fila pendente ou vínculos já presentes no mouse impedem esse caminho. Veja `Tests/TestesAutomatico.cs` e `Tests/TelaAutomatica.cs`.
- O receptor 0104 às vezes repete o pedido de bateria com os dois campos zerados. Ignore esse eco. Após reconectar, ele também chegou a informar 0% com recarga entre leituras de 88%. Preserve a resposta original no diagnóstico e na exportação. Na janela principal, use o raio com nível pendente até confirmar o percentual. A suíte cobre o zero provisório. O [teste físico do pacote final](docs/VALIDACAO-PREVIEW-5.md#pacote-final-da-preview-5) confirmou que a bandeja recuperou o percentual durante a recarga após reconectar a base.
- As ferramentas Linux ficam ocultas por padrão, inclusive na engrenagem e na bandeja. F8 só altera a apresentação. Preserve a aba, o rascunho do botão e qualquer gravação em andamento. A gravação automática funciona com a janela minimizada. Os testes de interface em `Tests/InicioAutomatico.cs` e `Tests/TelaAutomatica.cs` usam um receptor simulado.
- Com a gravação automática ativa, uma seleção explícita na lista ou na bandeja aplica os ajustes e botões compatíveis. Descarte a fila anterior e aguarde o fim de uma gravação em curso. Pausar, ler o perfil manualmente, desconectar ou encerrar o app descarta as autorizações. Abrir, reconectar, criar ou importar um perfil não dispara a aplicação completa. A troca física pelo cabo de 800 para 1600 DPI e de volta para 800 restaurou os 213 bytes originais. Veja `Tests/InicioAutomatico.cs` e `Tests/TestesAutomatico.cs`.

O computador de referência usa CachyOS x86-64, KDE Plasma, Wayland e terminal Fish. A Preview 5 foi instalada ali sobre a Preview 4. Esta pasta contém o código-fonte. Não é necessário publicar o projeto nem ter um remoto Git para compilá-lo.

- O receptor Telink apareceu como `320f:226f` no PC e na base. Com o receptor na base, o usuário confirmou movimento, iluminação e indicação de carga. A base sem receptor não mostrou identificação USB própria nos testes.
- O cabo de dados ligado ao mouse mostrou `320f:22a4` (EVISION). Nos dois relatórios USB a revisão foi 0104. A interface 01 anunciou o uso FF1C:0092 e relatórios 04 de entrada e saída com 64 bytes. Esses códigos podem ser compartilhados por outros produtos.
- O cabo direto EVISION 0104 permite gravar ajustes em modo automático e manual. O vínculo usa `/dev/m999/cabo-0104`, separado do receptor. Exija uma única conexão, acesso à interface 01 e a regra correspondente para iniciar pela porta. O comando de estado do rádio continua exclusivo do receptor. Preserve a lista de comandos em `Linux/PerfilCabo.cs` e a leitura dupla antes e depois de gravar. A ativação pela porta não autoriza envio de macros.
- A bateria usa `1A 06` no receptor e `1A 02` no cabo, com a soma do pedido na interface 01 confirmada. O cabo físico respondeu **100% • Carregando** ao abrir, em F7 e na consulta automática um minuto depois. Preserve a separação entre `bateria_cabo`, `bateria_receptor` e os dados do Linux. A consulta manual é única. A sessão automática funciona também na bandeja. Veja `Tests/TestesBateria.cs`, `Tests/TelaCabo.cs` e `Tests/BateriaBandeja.cs`.
- Em 2,4 GHz, preserve a pausa das consultas periódicas em repouso fora da base, inclusive das tentativas de ler o perfil ao iniciar. A atividade vem de `urbnum` da mesma conexão, sem abrir interfaces de entrada. Descarte o tráfego HID do próprio app. Para detectar entrada e saída da base, confira uma vez após uma pausa de cerca de sete segundos. O intervalo nominal de cinco segundos vale no cabo e durante o uso sem fio. Só uma medição vigente do receptor com recarga confirmada e percentual conhecido mantém esse intervalo em repouso. Para recarga com nível pendente, preserve a espera limitada de 5 e 10 segundos mais seis intervalos de 20 segundos. Ecos alternados com zeros não podem reiniciar o ciclo indefinidamente. A dica do KDE mostra a hora da resposta HID. Ao trocar de conexão, preserve o percentual que cada fonte informou. O histórico não autoriza consultas nem alertas.
- Preserve a correção do encaixe durante uma consulta da base em `Usb/SessaoUsb.cs` e `Telas/Automatico.cs`. A primeira amostra seguinte da mesma conexão pode indicar movimento adicional dentro de três segundos. Confira os casos de repouso, sobreposição e amostra antiga em `Tests/BateriaBandeja.cs`.
- O M999 físico ligado por cabo no CachyOS confirmou 800 → 1600 → 800 DPI pelo campo Dpi2 com Enter e o F8 oculto. O usuário percebeu a mudança de velocidade. Somente os bytes 25 e 26 do perfil mudaram, e os 213 bytes originais voltaram ao final. Veja `Tests/TestesCabo.cs`, `Tests/TelaCabo.cs` e `Tests/InicioAutomatico.cs`.
- O M999 0104 espera após cada evento. `MacrosMouse.Montar` ajusta as esperas de cada sequência ao montar o banco. O editor, a reprodução local e os arquivos preservam a espera anterior à ação. O exemplo de movimento produziu 479 a 480 ms entre ida e volta pelo cabo EVISION e 479,8 a 480 ms pelo receptor Telink de 2,4 GHz. As duas conexões deram 101,1 ms entre ciclos. Em ambas, os 213 bytes e os dois botões laterais foram conferidos após restaurar Voltar.
- No CachyOS, a interface 01 já tinha “Ler e gravar”. Após a confirmação do usuário, o receptor físico respondeu a F7 com 88% sem recarga, 88% carregando na base e depois 89% carregando. O Linux não publicou uma bateria para esse mouse na sessão. O caminho hidraw e a permissão podem mudar a cada conexão.
- O indicador do simulador e os números das capturas de teste não são leituras reais. A janela principal consulta a bateria por F7 e lê o perfil pela ação Ler do mouse. A leitura física encontrou 800 DPI e 1000 Hz. O receptor físico confirmou a gravação de 800 → 1200 → 800 no nível 2. Na troca de nível 2 → 3 → 2, o usuário percebeu o ponteiro mais rápido a 1600 DPI e a releitura confirmou o retorno para 800 DPI. O protocolo também foi testado com o receptor real por transporte HID no Windows. A releitura confirmou a edição e a restauração do DPI e do botão Voltar. O usuário confirmou a execução da macro de dois movimentos, com uma repetição, antes e depois de religar o mouse em 2,4 GHz com o aplicativo da Redragon fechado. O vínculo foi relido e o perfil e os botões originais foram restaurados.
- No modo manual, preserve a seleção explícita dos grupos e botões. A opção AutoConnect exige a regra de porta do udev e o acesso à interface 01. Sem o vínculo, preserve a confirmação por conexão. A gravação de macros sempre exige uma permissão separada. Comece pela leitura, envie apenas edições ou seleções de perfil posteriores e interrompa em caso de desconexão ou divergência. Confira a cópia local antes de atualizar um banco já vinculado. Não trate índices de macro como confirmação dos eventos. Sempre preserve a cópia anterior, a validação e a releitura. Teste o envio e a reprodução em memória com `dotnet run --project Tests/Tests.csproj -- --so-perfil`.

## Se o pedido for rodar e testar localmente

Na raiz desta pasta, confira os SDKs com `dotnet --list-sdks`. Para compilar, use um SDK .NET compatível com net10.0 e os pacotes do NuGet. O pacote portátil da aplicação inclui seu runtime, que por si só não é um SDK. Se faltar o SDK, explique a opção de instalação local ao usuário. Não é preciso instalar o aplicativo no sistema para testar.

Execute os comandos a seguir na ordem, verificando a saída de cada um.

```bash
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- ./Capturas --so-usb
dotnet run --no-build --project M999.csproj -- --listar-usb
```

Os testes usam dados fictícios e não enviam comandos ao mouse. Os relatórios USB pessoais são opcionais e não acompanham a pasta. Para a suíte completa, retire `--so-usb`. A listagem consulta o Linux em que o comando está rodando. Distinga uma sessão sem acesso a USB de uma lista USB vazia.

Para abrir o programa com as quatro abas, use `dotnet run --no-build --project M999.csproj -- --real`. Para abrir só o diagnóstico, execute em um processo que possa ficar aberto enquanto o usuário testa.

```bash
dotnet run --no-build --project M999.csproj -- --diagnostico
```

Esse comando fica ativo até a janela fechar. Se não houver acesso à sessão gráfica ou ao USB, relate a limitação e o resultado exato. Não rode a interface como root. Se o usuário já estiver com o diagnóstico aberto, diferencie a cópia portátil da que foi compilada.

## Como repetir o teste físico com o usuário

Para testar pelo cabo, retire o receptor e conecte o cabo de dados ao mouse. Confirme o EVISION 320f:22a4 de revisão 0104. Se faltar acesso, a opção temporária é `bash Linux/permitir-receptor.sh --cabo`. Use F7 para conferir a leitura e compare o indicador com a bandeja. Para o ensaio em 2,4 GHz, siga os passos abaixo.

1. Usar o receptor de 2,4 GHz no PC ou na base. Desligar o cabo de dados direto do mouse e deixar o mouse acordado.
2. O usuário confirma o receptor marcando a caixa à esquerda. F5 atualiza a lista. Conferir as permissões da interface 01. A 00 pode permanecer sem acesso.
3. Se a 01 já indicar “Ler e gravar”, a autorização está em vigor. Se faltar acesso, o script opcional `bash Linux/permitir-receptor.sh` explica a autorização temporária. Ele pede sudo para setfacl e concede a todos os programas da conta leitura e escrita nessa interface, que também declara funções de teclado. A senha fica no terminal local. Retirar e recolocar o receptor depois do teste encerra a permissão temporária.
4. F6 confere a identidade HID. A tecla F7 ou “Consultar” envia um pedido de bateria ao receptor confirmado. Deixe o usuário iniciar a consulta. Ela ainda é experimental. Preserve essa confirmação e as verificações do dispositivo.
5. Registre a mensagem do rodapé e o resultado. Se houver resposta válida, compare o estado fora da base e em carga. Para registrar cada amostra, use “Guardar leitura” e “Exportar JSON” antes de repetir. A leitura expira em dois minutos.

Para investigar o resultado, comece por `Linux/Bateria.cs`, `Linux/HidLinux.cs`, `Usb/MonitorUsb.cs` e `Usb/UsbWindow.axaml.cs`. Os testes estão em `Tests/TestesBateria.cs` e `Tests/TestesConexao.cs`. Informe separadamente o que foi comprovado pelo teste local, pela simulação e pela resposta do receptor.

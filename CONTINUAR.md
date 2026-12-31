# Como continuar o M999 Ultra no Linux

**3.0.2** · [Versão no GitHub](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.2) · [Resultados no CachyOS](docs/VALIDACAO-3.0.md#versão-302)

**Após a 3.0.2.** A bateria do receptor pode ser monitorada independentemente da gravação de ajustes. Na janela principal, **F7 → Monitorar** vale para a conexão atual. A preferência `AutoBattery` usa a porta vinculada para iniciar no KDE e reconectar sem F7. Mantenha `AutoConnect` desligado para testar só a bateria. A suíte passou em 1.174 verificações. Veja o [teste após reiniciar o computador](docs/VALIDACAO-3.0.md#bateria-no-login-após-a-302) e os [testes em memória](Tests/BateriaBandeja.cs).

**3.0.2.** O campo de atribuição de teclado aceita Tab e Esc. O diálogo de gravação do F8 reúne a confirmação do dispositivo e a ativação em um botão. A opção de lembrar exige uma porta vinculada e uma leitura válida. A permissão de macros dura apenas na sessão atual. Veja os [testes de atalhos](Tests/Atalhos302.cs) e de [autorização inicial](Tests/Autorizacao.cs).

**Objetivo definido pelo usuário.** Reproduzir no Linux o visual e o funcionamento do aplicativo original do **Redragon King Ultra M999** para Windows. Manter o uso diário fiel ao original, sem acrescentar controles ou etapas visíveis por iniciativa própria. As ferramentas específicas do Linux ficam no **F8**. A comunicação entre os dois aplicativos é opcional. Veja a [orientação para as próximas sessões](AGENTS.md#preferência-permanente-do-projeto).

**3.0 para Linux.** A [comparação com o original](docs/VALIDACAO-3.0.md) usou o programa da Redragon no Wine e respostas do M999 reproduzidas por um receptor virtual. A versão estável ajusta a seleção de perfis, REC/STOP, o compartilhamento de novas macros e a posição dos intervalos. A comparação em Windows nativo continua em aberto.

**Histórico da Preview 6.** A [validação da interface e do pacote](docs/VALIDACAO-PREVIEW-6.md) inclui 1.067 verificações automatizadas, uma instalação isolada e a troca de perfis com macros no mouse físico em 2,4 GHz e por cabo. O [primeiro login após reiniciar o CachyOS](docs/VALIDACAO-PREVIEW-6.md#bateria-após-reiniciar-o-cachyos) confirmou 98% em 1,87 s. A [correção da leitura na base](docs/VALIDACAO-PREVIEW-6.md#bateria-na-base-em-24-ghz) foi instalada e testada em 2,4 GHz. A [revisão da interface](docs/VALIDACAO-PREVIEW-6.md#comparação-lado-a-lado) foi instalada e reconheceu o receptor de 2,4 GHz com 98%.

**Preview 5 concluída.** O [código compilado](https://github.com/Kauanribeiro015/M999/commit/29f470e1dff6abd177889b6160975a4caf11d3ad) passou em 911 verificações automatizadas. As duas branches receberam o [registro final dos testes](https://github.com/Kauanribeiro015/M999/commit/138c054144e99ecd8c245d661ccf62d45d7494c4). No M999 físico, depois de reconectar a base, a bandeja recuperou sozinha os 95% em 121 segundos a partir do sinal de recarga. [Pacote final e teste físico](docs/VALIDACAO-PREVIEW-5.md#pacote-final-da-preview-5).

**Bateria no início do KDE.** O receptor 0104 pode reconhecer o perfil antes de informar o nível. Ao testar a inicialização, mova o mouse em 2,4 GHz sem abrir o aplicativo nem usar F7. Se o receptor responder sem percentual, mova o mouse e encaixe-o na base. Observe a bandeja durante a recarga. Consulte o [registro da reinicialização](docs/VALIDACAO-PREVIEW-5.md#reinicialização-e-recarga-pendente) e as [instruções de verificação do pacote](#como-verificar-o-pacote-da-versão-302).

## Retomar em outro PC ou em outra conta

1. O repositório [Kauanribeiro015/M999](https://github.com/Kauanribeiro015/M999) é público. Para enviar alterações diretamente, use uma conta com permissão de escrita e confira o endereço de commit `noreply`.
2. **Para desenvolver**, siga [Começar em uma cópia limpa](#começar-em-uma-cópia-limpa) e abra a pasta que contém `M999.csproj`. O ZIP do código também permite compilar e testar. Prefira o clone da `main` para conservar o histórico e enviar commits.
3. **Para instalar no Linux x86-64**, siga a [instalação pelo código](README.md#instalação) com `sudo make install`. Se usou o instalador pessoal, veja [como migrar](GUIA.md#trocar-a-instalação-pessoal-pela-do-sistema). Abra `m999` como usuário comum. Para desinstalar do sistema, execute `sudo make uninstall` na pasta do projeto.
4. **No novo PC**, confirme o aparelho e confira o [acesso USB automático](GUIA.md#acesso-usb-automático). Para ativar a gravação ao conectar, vincule a porta do [receptor](GUIA.md#vincular-a-porta-do-receptor-no-cachyos) ou do [cabo](GUIA.md#gravar-ajustes-pelo-cabo-usb) conforme a conexão. Os vínculos USB dependem da máquina e da porta. Confira também o [início no KDE](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde).
5. **Perfis pessoais.** O repositório inclui exemplos. Se quiser levar os seus perfis e macros, use [Exportar perfil](GUIA.md#backup-local) para cada perfil, transfira os JSON por um meio privado e importe no novo PC. Pause a gravação automática antes de trocar de perfil se quiser apenas conferir os arquivos.

Para usar a [versão portátil](LEIA-ME.txt), gere o pacote com `bash Linux/publicar.sh` ou baixe o [pacote da versão estável](https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.2) e confira [a soma SHA-256](#como-verificar-o-pacote-da-versão-302). O arquivo publicado inclui o .NET. O script pessoal `./instalar.sh` deixa a configuração do acesso USB a cargo do usuário.

## Antes de iniciar o desenvolvimento

Confira a branch e as alterações locais. Consulte as [orientações do projeto](AGENTS.md) e a [validação da versão 3.0](docs/VALIDACAO-3.0.md). Preserve a interface original e mantenha as ferramentas do Linux no F8.

Execute a suíte sem o mouse antes dos testes físicos. Registre separadamente os resultados do receptor virtual no Wine e do M999 conectado ao Linux. Antes de gravar no dispositivo, combine o procedimento de teste e a restauração dos ajustes. A suspensão da BC-250 e o Bluetooth continuam pendentes.

## Histórico da Preview 6

As duas primeiras linhas registram os testes de perfis e bateria. A terceira trata da comparação com o original. A última reúne pontos a avaliar. A presença de uma opção oculta nos arquivos do instalador, por si só, não confirma que o M999 ofereça aquela função.

| Prioridade | Situação atual | Próxima verificação |
| --- | --- | --- |
| 1. Perfis com macros | [Medições no M999 físico](docs/VALIDACAO-PREVIEW-6.md#medições-no-m999-físico) em 2,4 GHz e pelo cabo. Após a [autorização inicial de cada perfil](GUIA.md#revisar-botões-ao-trocar-de-perfil), só a seleção pela lista alternou a pausa de Voltar entre cerca de 480 e 960 ms nas duas conexões. | Concluída a medição nas duas conexões. Voltar e Avançar responderam e os 213 bytes originais foram restaurados. |
| 2. Bateria e retomada | [Primeiro login após reiniciar](docs/VALIDACAO-PREVIEW-6.md#bateria-após-reiniciar-o-cachyos) com o receptor de 2,4 GHz. O KDE mostrou 98% sem recarga e uma segunda leitura 5,5 s depois. | A [base em 2,4 GHz](docs/VALIDACAO-PREVIEW-6.md#bateria-na-base-em-24-ghz) passou no teste físico. A alternância entre eco e zero foi testada em memória. A retomada do PC continua adiada. |
| 3. Interface | A [comparação no Wine](docs/VALIDACAO-PREVIEW-6.md#comparação-lado-a-lado) conferiu as quatro abas, os cinco destaques, 18 pontos de borda e os diálogos. | A [3.0](docs/VALIDACAO-3.0.md) comparou REC/STOP e a troca de perfil com o receptor virtual no Wine. Falta apenas a conferência desses fluxos no Windows nativo com o M999 conectado. |
| 4. A avaliar | A instalação limpa foi testada. O vínculo inicial da porta ainda exige configuração. A engrenagem mostra a revisão USB. A versão do app fica em Sobre e no F8. | Simplificar o primeiro acesso ao USB é opcional. Em `Skin/setwnd.xml`, o botão de atualização começa oculto. Conferir se o original o exibe para o M999 antes de decidir o escopo. O aplicativo Linux não atualiza firmware. |

**[Testes adiados](docs/VALIDACAO-PREVIEW-6.md#testes-adiados).** O usuário deixou pendentes a retomada em 2,4 GHz após suspender o PC e o Bluetooth. Mantenha a suspensão bloqueada na BC-250.

Para reproduzir a troca de perfil, veja [a revisão](Telas/RevisaoPerfil.cs), [a autorização por perfil](Telas/Automatico.cs), [a seleção dos botões](Core/EdicoesMouse.cs), [a cópia local das macros](Core/BancoEnviado.cs), [o menu da bandeja](Program.cs) e [os testes](Tests/TrocaMacros.cs). A releitura dos 213 bytes confirma ajustes e vínculos. Os eventos de macros antigas só podem ser recuperados de uma cópia conhecida. Preserve a confirmação separada antes de substituir o banco.

**Para repetir o ensaio físico.** Combine com o usuário o uso temporário de Voltar. Registre o perfil inicial e os dois laterais. Uma gravação pode apagar eventos inativos. Se já houver um vínculo sem cópia reconhecida, interrompa o ensaio. Use apenas movimentos opostos e uma repetição. Teste o cancelamento antes de aceitar o primeiro envio. Meça o intervalo após a primeira aprovação de cada perfil. Oculte o F8 e selecione o primeiro e o segundo perfil novamente, medindo cada retorno sem nova confirmação. Use uma janela isolada. Restaure o perfil inicial e confira os dois botões. Registre separadamente o resultado de cada conexão.

## Onde está o trabalho

| Marco | O que foi incorporado |
| --- | --- |
| [Preview 3 · 694881a](https://github.com/Kauanribeiro015/M999/commit/694881a410b56c7c42f4ea2758e8ccd32b25c149) | Base da interface, diagnóstico, perfis e DPI. |
| [Preview 4 · bfbe43f](https://github.com/Kauanribeiro015/M999/commit/bfbe43fb6fabc57fe4e4814eafb4cd3efe11de18) | Ajustes por cabo e receptor, troca automática de perfis, macros, início no KDE e bateria em segundo plano. |
| [Preview 5 · 15a92c1](https://github.com/Kauanribeiro015/M999/commit/15a92c1c32d6d23ac5e6eac5253de5a39b3ffe44) | Importação e exportação de perfis e macros, exemplos e testes. |
| [Preview 5 · 74eeb90](https://github.com/Kauanribeiro015/M999/commit/74eeb90be72621ab26a8ad7c8681a944978a6ba5) | Revisão visual, novos fluxos do editor, bateria ao vivo na bandeja e correção do encaixe na base. |
| [Preview 5 · 29/12](docs/VALIDACAO-PREVIEW-5.md#revisão-de-29-de-dezembro) | Conferência da base após respostas vazias, botão Pausar durante a leitura de bateria e imagem atual do início no KDE. |
| [Preview 5 final · 29f470e](docs/VALIDACAO-PREVIEW-5.md#pacote-final-da-preview-5) | Recuperação automática do percentual quando o receptor sinaliza recarga antes de informar o nível. A revisão seguinte, `138c054`, registra a validação. |
| [Preview 6 · perfis e macros](docs/VALIDACAO-PREVIEW-6.md#troca-de-perfis-com-macros) | Troca automática de macros autorizadas pela lista de perfis, com o F8 oculto, pelo cabo e em 2,4 GHz. |
| [Preview 6 · bateria](docs/VALIDACAO-PREVIEW-6.md#bateria-na-base-em-24-ghz) | Inicialização no KDE, correção das tentativas de leitura durante a recarga e conferência física da bandeja em 2,4 GHz. |
| [3.0.1](docs/VALIDACAO-3.0.md#versão-301) | Leitura na base, gravação ao sair, instância única, arquivos, instalador e testes no GitHub Actions. |
| [3.0.2](docs/VALIDACAO-3.0.md#versão-302) | Atribuição de Tab e Esc, confirmação da gravação automática e testes dos laterais por cabo USB e em 2,4 GHz. |

A base comum é `main`. A branch de desenvolvimento usada até aqui é `codex/interface-m999-windows`. Confira as pontas antes de trabalhar. O nome da branch vem da referência visual. A plataforma de destino continua sendo Linux x86-64.

## Começar em uma cópia limpa

Use Bash no Linux, Git e o SDK .NET 10. As versões do Avalonia estão fixadas em [M999.csproj](M999.csproj) e [Tests/Tests.csproj](Tests/Tests.csproj). A primeira restauração usa o NuGet. Em uma pasta nova, com acesso ao repositório, execute os comandos abaixo.

```bash
git clone --branch main https://github.com/Kauanribeiro015/M999.git
cd M999
git status -sb
git log -1 --oneline
git branch -avv
```

Se já houver uma cópia, entre nela, confira `git status -sb` e `git fetch origin`. Preserve edições locais. Para atualizar uma `main` limpa que esteja apenas atrasada, use `git switch main` e `git pull --ff-only origin main`. Confira o nome e o e-mail de commits da conta antes de enviar alterações. Use o endereço privado `noreply` fornecido pelo GitHub para essa conta.

### Compilar e testar sem o mouse

Na raiz do repositório, rode a suíte completa. Ela usa aparelhos simulados e uma interface sem monitor físico. O diretório temporário deixa as capturas e os dados de teste fora do código.

```bash
dotnet --list-sdks
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
area=$(mktemp -d)
dotnet run --no-build --project Tests/Tests.csproj -- "$area/Capturas"
```

A 3.0.2 passou em **1.153 verificações locais**. A suíte gravou Tab e Esc em Avançar com o transporte USB em memória. Também verificou a perda do vínculo durante a leitura e a falha ao salvar a autorização. Os [testes físicos por cabo USB e em 2,4 GHz](docs/VALIDACAO-3.0.md#atalhos-nos-botões-laterais) confirmaram a gravação automática de Tab, Esc, Volume −, Volume +, Ctrl+A e Ctrl+F. Voltar e Avançar funcionaram após a restauração nas duas conexões.

Depois do caminho das capturas, use `--so-bandeja` para a bateria ou `--so-troca` para perfis com macros. Os demais recortes são `--so-interface`, `--so-usb` e `--so-perfil`.

Para testar o [instalador do sistema](Linux/sistema.sh) e a regra USB, execute `make test-install` sem sudo. O teste usa `DESTDIR` para instalar e remover os arquivos em uma pasta temporária.

Para abrir a interface no desktop, encerre antes outra instância, inclusive na bandeja. No mesmo terminal Bash, execute o simulador com um diretório de preferências separado.

```bash
env XDG_CONFIG_HOME="$area/config" dotnet run --no-build --project M999.csproj -- --simulador
```

Use **F8 → engrenagem → Language and connection** para mudar de inglês para português. Siga o [roteiro com os exemplos](GUIA.md#testar-os-exemplos). Use [Previews](Previews/) para comparar as telas. Os números exibidos nas capturas são exemplos.

### O que observar na revisão visual

| Tela | Referência e comportamento esperado |
| --- | --- |
| [Botões](Previews/M999-Voltar.png) | A seleção permanece vermelha quando o ponteiro sai da foto. O disquete salva a atribuição. O primeiro envio de macro exige confirmação. |
| [Macros](Previews/M999-Macro-Editor.png) | REC mostra as ações em andamento, STOP insere a sequência e Esc descarta a gravação. Nomes novos ou editados têm até dez caracteres. Preserve nomes antigos ao carregar. |
| [Outros ajustes](Previews/M999-Niveis.png) | Cinco níveis de DPI. O círculo indica a disponibilidade e o quadrado identifica o nível ativo. As opções de frequência são 1.000, 500, 250 e 125 Hz. |
| [Desempenho](Previews/M999-Desempenho.png) | Quatro tempos de suspensão, debounce de 6, 8 ou 12 ms e três modos de luz da base. |
| [Configurações](Previews/06-Configuracoes.png) e bandeja | Preservar o menu padrão Configurações, Sobre e Sair. A dica do ícone mostra a bateria. O F8 libera os atalhos do KDE. O clique direito na lista de perfis não deve trocar o perfil ativo. |

As [imagens de referência](Previews/) incluem estados diferentes dos gerados por uma execução automática. Compare a mesma aba, o mesmo perfil, o idioma e o estado de F8 antes de substituir uma captura. A troca com macros gera [a janela com pendência](Previews/M999-Perfil-Parcial.png) e [a comparação de intervalos](Previews/M999-Revisar-Botoes.png) com dados simulados.

## Como verificar o pacote da versão 3.0.2

1. Baixe [o pacote](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.2/M999-3.0.2-Linux-x64.tar.gz) e [a soma SHA-256](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.2/M999-3.0.2-Linux-x64.tar.gz.sha256) na mesma pasta. Execute `sha256sum -c M999-3.0.2-Linux-x64.tar.gz.sha256` e confira o resultado `OK`. A [validação da 3.0.2](docs/VALIDACAO-3.0.md#versão-302) registra a soma do pacote publicado.
2. Extraia o arquivo em uma pasta vazia. Dentro da pasta extraída, execute `./M999 --version`. A edição esperada é `3.0.2`. Confira as instruções do [LEIA-ME](LEIA-ME.txt).
3. Para gerar outra compilação, rode a suíte completa e execute `bash Linux/publicar.sh`. O [script](Linux/publicar.sh) cria uma nova pasta em `Pacotes/` com o runtime e os exemplos. Registre a revisão e o SHA-256 do novo arquivo.
4. Teste a nova entrega em uma sessão isolada. Confira as abas, o atalho, a reabertura, a remoção, a reinstalação e a migração com perfis fictícios. Registre os resultados físicos em separado.

Antes de publicar, confira o e-mail dos commits, as licenças e os arquivos do pacote. Mantenha executáveis do fabricante, credenciais, perfis pessoais, cópias de segurança e relatórios USB locais fora do repositório.

## Mapa para modificar o código

| Se a mudança envolver | Comece por | Confira com |
| --- | --- | --- |
| Janela, abas e bandeja | [Program](Program.cs), [MainWindow](MainWindow.axaml.cs), [tela](MainWindow.axaml), [recursos](Assets/) | [Início e troca de perfil](Tests/InicioAutomatico.cs) |
| Botões e atribuições | [Botões](Telas/Botoes.axaml.cs), [atribuições](Telas/Assignments.cs), [comandos](Core/ComandosMouse.cs) | [Tela automática](Tests/TelaAutomatica.cs) |
| Editor de macros e intervalos | [Editor](Telas/Macros.cs), [menus](Telas/MenuMacro.cs), [codificação](Core/MacrosMouse.cs), [cópia enviada](Core/BancoEnviado.cs) | [Menus e gravação](Tests/MenuMacro.cs), [perfil](Tests/TestesPerfil.cs) |
| DPI, frequência, suspensão, debounce e base | [Ajustes](Telas/Ajustes.cs), [perfil](Core/PerfilMouse.cs), [painel](Telas/SettingsPanel.cs) | [Desempenho](Tests/Desempenho24.cs), [cabo](Tests/TelaCabo.cs) |
| Arquivos locais, JSON e .mac | [Preferências](Core/Store.cs), [seletores](Telas/Arquivos.cs), [conversão](Core/ArquivosWindows.cs), [perfil Windows](Core/PerfilWindows.cs) | [Exemplos](Exemplos/), [formatos](Tests/CompatibilidadeWindows.cs), [seletores](Tests/SeletorArquivos.cs) |
| Fila de gravação e perfis | [Automático](Telas/Automatico.cs), [perfil real](Telas/PerfilReal.cs), [edições](Core/EdicoesMouse.cs) | [Fila](Tests/TestesAutomatico.cs), [início](Tests/InicioAutomatico.cs) |
| USB e validação do dispositivo | [HID](Linux/HidLinux.cs), [rádio](Linux/PerfilReceptor.cs), [cabo](Linux/PerfilCabo.cs), [diagnóstico](Usb/UsbWindow.axaml.cs) | [Conexão](Tests/TestesConexao.cs), [cabo](Tests/TestesCabo.cs) |
| Bateria e repouso | [Bateria](Linux/Bateria.cs), [sessão](Usb/SessaoUsb.cs), [janela](Telas/ConexaoReal.cs), [temporização](Telas/Automatico.cs) | [Protocolo](Tests/TestesBateria.cs), [bandeja](Tests/BateriaBandeja.cs) |
| Instalação do sistema e acesso USB | [Makefile](Makefile), [regra do udev](Linux/71-m999-ultra.rules) | [Instalar no sistema](GUIA.md#instalar-no-sistema) |
| Instalação pessoal, vínculo e início no KDE | [Instalar](Linux/instalar.sh), [remover](Linux/remover.sh), [vincular](Linux/permitir-receptor.sh), [desktop](Linux/Desktop.cs) | [Procedimento no KDE](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde) |

## Decisões que evitam regressões

- **Interface.** Preserve as quatro abas na ordem Botões, Macros, Outros ajustes e Desempenho. A tela normal segue o aplicativo original para Windows, inclusive quando um botão permanece protegido. Os controles extras, a revisão de botões e os atalhos adicionais da bandeja ficam somente no **F8**. Ocultá-los mantém a aba, o rascunho e a gravação automática. **F7** pede uma leitura manual de bateria.
- **Perfil.** Na sessão automática, a escolha explícita pela janela ou pela bandeja aplica ajustes e botões compatíveis. Restaurar e excluir com confirmação aplicam o perfil resultante na sessão automática. Abrir, reconectar, criar, duplicar ou importar um perfil não envia o perfil inteiro. Respeite a pausa e descarte edições pendentes do perfil anterior. Veja [gravação automática](GUIA.md#gravação-automática-e-memória-do-mouse).
- **Macros.** Mantenha a confirmação específica para envio e os limites por perfil e conexão. Os 213 bytes verificáveis cobrem ajustes e botões. O banco de eventos é separado. Gravar nele pode substituir macros inativas impossíveis de recuperar. Preserve a cópia local e a validação dos vínculos.
- **Bateria.** Mostre o valor válido enviado pela conexão atual e a hora da resposta. Evite compensar artificialmente diferenças de percentual entre receptor e cabo. Preserve o repouso sem consultas repetidas fora da base. Veja [a correção e as evidências](docs/VALIDACAO-PREVIEW-5.md#bateria-na-base).
- **Instalação.** O Makefile instala em `/usr/local`. A instalação pessoal permanece em `~/.local/opt/m999-preview3`. Ambas usam `$XDG_CONFIG_HOME/M999-Preview3` (por padrão `~/.config/M999-Preview3`). O nome interno não indica qual versão está rodando. O removedor pessoal apaga a entrada de início automático da sua cópia. Confira essa opção depois de migrar.
- **Hardware.** Use o [procedimento de teste físico](AGENTS.md#como-repetir-o-teste-físico-com-o-usuário) somente quando necessário. Um VID/PID isolado não identifica o M999. Verifique modelo, revisão, interface, permissão e uma única conexão. Para mudar algo, combine o teste, guarde o estado anterior, limite a duração, restaure no final e confira por releitura. Nunca rode a interface como root.

## Limites conhecidos e trabalhos opcionais

A leitura dos eventos antigos de macros, a atualização de firmware e a configuração por uma conexão Bluetooth direta ficam fora da cobertura atual. Os campos de suspensão Bluetooth são ajustes do perfil enviados por USB ou pelo receptor. A opção do ponteiro abre as configurações do KDE. A coluna de atualizações da engrenagem é informativa.

O intercâmbio com o Windows é opcional. A exportação comum guarda perfis em JSON e macros em `.mac` quando a releitura é idêntica, com JSON para os demais casos. O F8 permite escolher o formato. A [validação da 3.0](docs/VALIDACAO-3.0.md) inclui uma macro produzida pelo programa original no Wine. A troca de arquivos pelo menu do aplicativo em Windows nativo segue opcional.

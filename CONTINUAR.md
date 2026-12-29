# Como continuar o M999 Ultra no Linux

**3.0 Preview 5 em desenvolvimento** · Referência de 29/12/2026 · [Pendências no GitHub](https://github.com/Kauanribeiro015/M999/issues/1) · [O que foi testado](docs/VALIDACAO-PREVIEW-5.md)

O M999 configura o **Redragon King Ultra M999** diretamente no Linux, com o visual e o comportamento do aplicativo original da Redragon. O programa roda em C# no espaço do usuário e acessa o dispositivo por `hidraw`. O Windows serve de referência. É possível concluir esta prévia no CachyOS sem ter o executável da Redragon nem um arquivo exportado por ele.

**Próximo passo.** A compilação de 29/12 foi instalada e testada no M999 físico em 2,4 GHz. A revisão das abas e do guia, a instalação limpa e a migração passaram. Confira [os resultados da revisão](docs/VALIDACAO-PREVIEW-5.md#revisão-de-29-de-dezembro) e a [lista de fechamento](#como-fechar-a-preview-5) antes de preparar a distribuição. O caso de iniciar o PC com respostas vazias até colocar o mouse na base ainda merece acompanhamento no próximo início normal.

## Mensagem para abrir uma nova sessão

> Continue a Preview 5 de Kauanribeiro015/M999. Confira a branch atual e se há mudanças locais antes de atualizar. Leia README.md, AGENTS.md, CONTINUAR.md e docs/VALIDACAO-PREVIEW-5.md. Consulte a issue #1. O alvo é o CachyOS com KDE. Preserve a aparência e o funcionamento do aplicativo da Redragon para Windows, com as ferramentas do Linux em F8. Confira a compilação atual no mouse real e identifique separadamente o que foi reproduzido em testes automáticos. Fale em português do Brasil, sem aula de C#. Mantenha o repositório privado. Para testes que gravem no mouse, combine antes o que mudar e como restaurar.

## Onde está o trabalho

| Marco | O que foi incorporado |
| --- | --- |
| [Preview 3 · 694881a](https://github.com/Kauanribeiro015/M999/commit/694881a410b56c7c42f4ea2758e8ccd32b25c149) | Base da interface, diagnóstico, perfis e DPI. |
| [Preview 4 · bfbe43f](https://github.com/Kauanribeiro015/M999/commit/bfbe43fb6fabc57fe4e4814eafb4cd3efe11de18) | Ajustes por cabo e receptor, troca automática de perfis, macros, início no KDE e bateria em segundo plano. |
| [Preview 5 · 15a92c1](https://github.com/Kauanribeiro015/M999/commit/15a92c1c32d6d23ac5e6eac5253de5a39b3ffe44) | Importação e exportação de perfis e macros, exemplos e testes. |
| [Preview 5 · 74eeb90](https://github.com/Kauanribeiro015/M999/commit/74eeb90be72621ab26a8ad7c8681a944978a6ba5) | Revisão visual, novos fluxos do editor, bateria ao vivo na bandeja e correção do encaixe na base. |
| [Preview 5 · 29/12](docs/VALIDACAO-PREVIEW-5.md#revisão-de-29-de-dezembro) | Conferência da base após respostas vazias, botão Pausar durante a leitura de bateria e imagem atual do início no KDE. |

A base comum é `main`. A branch de desenvolvimento usada até aqui é `codex/interface-m999-windows`. Confira as pontas antes de trabalhar. O nome da branch vem da referência visual. A plataforma de destino continua sendo Linux x86-64.

O repositório é privado. Uma nova sessão do Codex precisa ter acesso ao projeto pelo GitHub ou a uma cópia local. Ao trocar também de usuário do GitHub, o proprietário precisa conceder acesso à nova conta. A conversa anterior e os perfis pessoais do mouse são dispensáveis para desenvolver.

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

A revisão de 29/12 passou em **898 verificações**. Para investigar um problema específico, acrescente `--so-interface`, `--so-usb` ou `--so-perfil` depois do caminho das capturas. Compare os resultados ao mudar o código, pois a contagem pode aumentar.

Para abrir a interface no desktop, encerre antes outra instância, inclusive na bandeja. No mesmo terminal Bash, execute o simulador com um diretório de preferências separado.

```bash
env XDG_CONFIG_HOME="$area/config" dotnet run --no-build --project M999.csproj -- --simulador
```

Na primeira abertura, a engrenagem permite mudar de inglês para português. Siga o [roteiro com os exemplos](GUIA.md#testar-os-exemplos). Use [Previews](Previews/) para comparar as telas. Os números exibidos nas capturas são exemplos.

### O que observar na revisão visual

| Tela | Referência e comportamento esperado |
| --- | --- |
| [Botões](Previews/M999-Voltar.png) | A seleção permanece vermelha quando o ponteiro sai da foto. O disquete salva a atribuição. O primeiro envio de macro exige confirmação. |
| [Macros](Previews/M999-Macro-Editor.png) | REC mostra as ações em andamento, STOP insere a sequência e Esc descarta a gravação. Nomes novos ou editados têm até dez caracteres. Preserve nomes antigos ao carregar. |
| [Outros ajustes](Previews/M999-Niveis.png) | Cinco níveis de DPI. O círculo indica a disponibilidade e o quadrado identifica o nível ativo. As opções de frequência são 1.000, 500, 250 e 125 Hz. |
| [Desempenho](Previews/M999-Desempenho.png) | Quatro tempos de suspensão, debounce de 6, 8 ou 12 ms e três modos de luz da base. |
| [Configurações](Previews/06-Configuracoes.png) e bandeja | Verificar idioma, revisão USB, versão do programa, Sobre, perfil selecionado e indicação de bateria com a janela oculta. O clique direito na lista de perfis não deve trocar o perfil ativo. |

As [35 imagens de referência](Previews/) incluem estados diferentes dos gerados por uma execução automática. Compare a mesma aba, o mesmo perfil, o idioma e o estado de F8 antes de substituir uma captura. Por exemplo, a suíte gera `M999-800-Limpo.png` e `M999-DPI-Limpo.png` para verificar a troca de DPI. Veja [InicioAutomatico.cs](Tests/InicioAutomatico.cs).

## Como fechar a Preview 5

1. **Revisar a apresentação.** Compare as capturas geradas com as imagens usadas no [README](README.md) e no [guia](GUIA.md). Confira as quatro abas, seus menus, a engrenagem, o menu da bandeja e o modo padrão com F8 oculto. A revisão visual anterior usou as referências disponíveis. Registre diferenças observáveis e atualize só as imagens que mudaram.
2. **Identificar a versão.** Quando o fechamento for aprovado, atualize os avisos “em desenvolvimento” no [README](README.md) e no [LEIA-ME do pacote](LEIA-ME.txt). Confira o atalho do KDE, o painel de configurações, os links e o nome do arquivo. A revisão USB 0104 e a versão do aplicativo são campos distintos.
3. **Gerar o pacote da revisão escolhida.** Rode novamente a suíte completa e execute `bash Linux/publicar.sh`. Apesar do nome, [o script](Linux/publicar.sh) só compila e empacota localmente. Ele informa uma pasta nova em `Pacotes/publicacao-XXXXXX/`. Nessa pasta, rode `sha256sum M999-3.0-preview5-Linux-x64.tar.gz`. Registre o SHA-256 **desse arquivo** e o commit usado.
4. **Testar a entrega.** Extraia o arquivo em uma pasta vazia e confira o simulador. Em uma conta de teste ou sessão isolada, valide instalação sem sudo, entrada única no menu, reabertura pela bandeja, remoção e migração com preferências fictícias. Confira se os exemplos estão presentes. Registre o resultado na issue #1, incluindo qualquer falha. A instalação anterior já passou por esses ensaios em etapas, mas o arquivo final pode mudar.

**Publicação pública é uma decisão separada.** Antes de mudar a visibilidade, conferir o histórico e as referências antigas após a troca para e-mail privado, verificar se há retorno do suporte do GitHub sobre os commits anteriores e revisar as permissões de distribuição de imagens, marcas e dependências. Este registro não confirma remoção de objetos antigos pelo suporte. Não incluir executáveis do fabricante, credenciais, perfis pessoais, cópias de segurança ou relatórios USB locais.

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
| Instalação, permissões e início no KDE | [Instalar](Linux/instalar.sh), [remover](Linux/remover.sh), [vincular](Linux/permitir-receptor.sh), [desktop](Linux/Desktop.cs) | [Procedimento no KDE](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde) |

## Decisões que evitam regressões

- **Interface.** Preserve as quatro abas na ordem Botões, Macros, Outros ajustes e Desempenho. As ferramentas específicas do Linux aparecem com **F8**. Ocultá-las mantém a aba, o rascunho e a gravação automática. **F7** pede uma leitura manual de bateria.
- **Perfil.** Na sessão automática, a escolha explícita pela janela ou pela bandeja aplica ajustes e botões compatíveis. Abrir, reconectar, criar ou importar um perfil não envia o perfil inteiro. Respeite a pausa e descarte edições pendentes do perfil anterior. Veja [gravação automática](GUIA.md#gravação-automática-e-memória-do-mouse).
- **Macros.** Mantenha a confirmação específica para envio e os limites por perfil e conexão. Os 213 bytes verificáveis cobrem ajustes e botões. O banco de eventos é separado. Gravar nele pode substituir macros inativas impossíveis de recuperar. Preserve a cópia local e a validação dos vínculos.
- **Bateria.** Mostre o valor válido enviado pela conexão atual e a hora da resposta. Evite compensar artificialmente diferenças de percentual entre receptor e cabo. Preserve o repouso sem consultas repetidas fora da base. Veja [a correção e as evidências](docs/VALIDACAO-PREVIEW-5.md#bateria-na-base).
- **Instalação.** Os identificadores históricos `~/.local/opt/m999-preview3` e `$XDG_CONFIG_HOME/M999-Preview3` (por padrão `~/.config/M999-Preview3`) mantêm o atalho e os dados entre prévias. O nome interno não indica qual versão está rodando. O removedor apaga a entrada de início automático. Confira essa opção depois de reinstalar.
- **Hardware.** Use o [procedimento de teste físico](AGENTS.md#como-repetir-o-teste-físico-com-o-usuário) somente quando necessário. Um VID/PID isolado não identifica o M999. Verifique modelo, revisão, interface, permissão e uma única conexão. Para mudar algo, combine o teste, guarde o estado anterior, limite a duração, restaure no final e confira por releitura. Nunca rode a interface como root.

## Limites conhecidos e trabalhos opcionais

A leitura dos eventos antigos de macros, a atualização de firmware e a configuração por uma conexão Bluetooth direta ficam fora da cobertura atual. Os campos de suspensão Bluetooth são ajustes do perfil enviados por USB ou pelo receptor. A opção do ponteiro abre as configurações do KDE. A coluna de atualizações da engrenagem é informativa.

O intercâmbio com o Windows é opcional. A exportação comum guarda o backup local completo em JSON. Outros formatos ficam no F8. Uma validação adicional pode usar o menu do software original e uma macro real dele. Não é necessário aguardar esses arquivos para terminar esta prévia. Para o alcance exato dos ensaios, consulte [a validação](docs/VALIDACAO-PREVIEW-5.md).

# King Ultra M999 • 3.0 Preview 3

Aplicativo independente em C# e Avalonia para o **Redragon King Ultra M999** no Linux. A janela de 1000 × 640 mantém as quatro abas do driver de Windows. Veja o [guia de uso e instalação](LEIA-ME.txt) para testar a versão portátil no CachyOS.

![Janela principal no modo real](Previews/M999-Principal.png)

A captura de abertura usa um dispositivo de teste. A seção de DPI inclui também duas capturas com o receptor físico. O topo fica sem percentual até receber uma leitura válida.

## Interface do M999

A interface reproduz as quatro abas e os menus observados diretamente no Redragon M999 para Windows. Os controles extras do Linux ficam recolhidos ao abrir. A primeira execução usa inglês. O idioma escolhido em instalações anteriores é preservado.

- **Engrenagem** abre [versões](Previews/06-Configuracoes.png). Em **Language and connection**, escolha **Português (Brasil)** e confirme em **OK**. Um clique com o botão direito na engrenagem abre as preferências diretamente. A tabela mostra a revisão USB disponível e a versão do aplicativo Linux. Ela não consulta atualizações.
- **F7** ou um clique na bateria pede uma leitura ao receptor confirmado. A tela fica sem percentual até receber um dado válido.
- **F8** ou **Show Linux tools** na engrenagem mostra os controles de teste. Com um receptor compatível, aparecem também **Ler do mouse** e **Aplicar no mouse** na lateral. Pressione **F8** novamente para recolher. Nenhum comando é enviado ao abrir a lateral.
- Para renomear o perfil, clique no lápis, edite o nome e pressione **Enter** ou clique no lápis de novo. **Esc** cancela a edição.

| Aba | O que conferir |
| --- | --- |
| [Botões](Previews/01-Botoes.png) | Passe o ponteiro sobre o desenho para ver a atribuição. Clique no botão desejado, escolha a função e salve no disquete. **Função padrão** restaura a ação original desse botão. |
| [Macros](Previews/03-Macros.png) | Crie uma macro com **+** para habilitar a gravação e os movimentos. Tecla, ação e espera ocupam três colunas iguais. Com uma macro selecionada, os controles de inserir e simular ficam acima da tabela. |
| [Outros ajustes](Previews/04-DPI.png) | Perfis novos ou restaurados começam em 800 DPI, com os níveis 400, 800, 1600, 2400 e 3200. Os perfis salvos preservam seus valores. |
| [Desempenho](Previews/05-Desempenho.png) | O intervalo inicial do clique é 8 ms. O menu de iluminação apresenta Fixa, Respiração e Desligada, nessa ordem. |

### Funções dos botões

O [menu de funções](Previews/02-Funcoes.png) tem as nove categorias do Windows. As imagens dessa seção usam o simulador. Clique no disquete para guardar o rascunho no perfil. A gravação no receptor tem uma revisão separada.

- **Função padrão**, **Botão do mouse** e **DPI** restauram ou configuram os cliques e os níveis de sensibilidade.
- Em [Disparo](Previews/02-Disparo.png), cada campo aceita de 1 a 255. Dois cliques com intervalo de 50 ms usam o comando de clique duplo já conhecido. Os outros valores ficam locais.
- Em [Teclado](Previews/02-Teclado.png), marque SHIFT, CTRL, ALT ou WIN e pressione uma tecla no campo. **None** limpa os modificadores. [Escritório](Previews/02-Atalho.png) inclui nove combinações com Ctrl e duas opções locais de zoom.
- **Multimídia** lista 18 ações. O projeto codifica volume, silenciar, reproduzir ou pausar e faixa anterior ou seguinte. As demais e as três opções de **Sistema** são salvas apenas no computador. Selecionar uma função de energia não a executa.
- Em [Macro](Previews/02-Repeticoes.png), escolha uma sequência e um dos cinco modos. A última opção abre o campo de 1 a 255 repetições. **F8 → Testar** simula a contagem na janela. O perfil guarda os modos de pressionar e soltar, mas o receptor ainda não executa essas macros. **Executar no Linux** continua com revisão e execução única.
- Com **F8** ficam disponíveis também **Desativar** e a rolagem local. Uma atribuição marcada como **Local profile only** impede a gravação do grupo de botões. Os outros grupos compatíveis continuam disponíveis.

O [fabricante informa até 45.000 DPI](https://novo.redragon.com.br/produto/king-ultra-c-dock). O editor aceita esse valor localmente. A gravação de novos valores no receptor continua limitada a 42.000 DPI. Se uma proposta ultrapassar esse limite, o grupo DPI fica indisponível na revisão. Outros grupos podem ser selecionados normalmente. Para abrir o perfil em uma versão anterior da Preview 3, mantenha os valores até 42.000 DPI.

A comparação incluiu as quatro abas, a engrenagem, os seletores de desempenho e os submenus de botões da versão Windows. Os campos e limites foram conferidos também nos arquivos locais de interface. A versão Linux usa Verdana quando disponível e Inter como alternativa. Os perfis exportados usam o JSON deste projeto. Não há dependência do executável do Windows.

## Continuar o projeto no Windows e no CachyOS

Use uma cópia do repositório em cada sistema. Entre na conta do GitHub com acesso ao repositório privado. Na primeira vez em cada computador, clone o projeto pelo GitHub Desktop ou pelo terminal.

```sh
git clone --branch codex/interface-m999-windows https://github.com/Kauanribeiro015/M999.git
cd M999
```

Abra no Codex a pasta que contém `M999.csproj`. O arquivo [AGENTS.md](AGENTS.md) registra os testes e o estado do projeto. Para compilar, instale o SDK .NET 10 e execute os comandos a seguir no PowerShell ou no terminal do CachyOS.

```sh
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --project M999.csproj -- --simulador
```

No Windows, use o simulador para trabalhar na interface. A comunicação com o mouse pelo receptor foi implementada para Linux x86-64. No CachyOS, use `dotnet run --project M999.csproj -- --real` para conferir o hardware.

**Ao trocar de computador**, salve e envie suas mudanças com um commit e um push. No outro computador, atualize a cópia com `git pull --ff-only` antes de editar. No GitHub Desktop, use **Commit** na sua branch, **Push origin** e, ao mudar de máquina, **Fetch origin** e **Pull origin**. O histórico de conversas e os perfis pessoais do mouse ficam separados do código.

## O que mudou na Preview 3

- O diagnóstico prioriza a interface HID 01 com uso `FF1C:0092` e relatório 04 de entrada e saída de 64 bytes. Os números em `/dev/hidrawN` são descobertos a cada conexão.
- O diagnóstico sugere a etapa correspondente ao código USB e mantém a escolha manual para registrar a base.
- A tecla **F7** e o botão **Consultar** solicitam uma leitura de bateria ao receptor confirmado. A leitura foi testada no CachyOS com o receptor Telink de revisão 0104. A varredura automática continua lendo dados do Linux a cada segundo sem fazer pedidos de bateria.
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

## Ler e aplicar ajustes

Com o M999 em 2,4 GHz, pressione **F8**, use **Ler do mouse** na barra lateral e confirme o receptor da sessão. O aplicativo carrega os ajustes compatíveis, preserva o perfil local anterior e mostra a hora da consulta. **F7** consulta a bateria separadamente.

![Perfil de exemplo na aba de DPI](Previews/M999-Perfil.png)

A leitura foi verificada no M999 físico com revisão 0104 e sensor 0070. O segundo nível estava ativo a 800 DPI e a taxa configurada era 1000 Hz. Os cinco níveis eram 400, 800, 1600, 2400 e 3200 DPI. Os dois pares de suspensão eram de 3 e 10 minutos. O intervalo do clique era 8 ms e o campo de iluminação indicava Respiração. Os cinco botões correspondiam à configuração de fábrica. São valores da consulta, não padrões fixos.

**Aplicar no mouse** primeiro lê os dados para comparação. Marque os grupos desejados e só use **Confirmar e gravar** se quiser mudar o aparelho. O aplicativo consulta o perfil novamente, interrompe se algo mudou e salva um JSON importável em `antes-de-aplicar/` na pasta de configurações. Envia os grupos selecionados e confere o resultado por uma nova leitura. Se a comunicação falhar, podem ocorrer alterações parciais. Leia de novo antes de decidir se deve restaurar a cópia.

![Revisão com mudança de taxa em receptor de teste](Previews/M999-Revisao.png)

### Como mudar o DPI

1. Clique em **Ler do mouse** e abra **Outros ajustes**.
2. Para escolher o nível ativo, marque o quadradinho à direita do nome da linha. Por exemplo, **Dpi3** seleciona 1600 DPI na tabela testada. A bolinha da esquerda serve para habilitar ou desabilitar o nível.
3. Para definir um valor personalizado, digite o número na caixa à direita da barra e aperte **Enter**. Confira qual linha está marcada.
4. Clique em **Aplicar no mouse**, marque apenas **DPI** e clique em **Confirmar e gravar**. Confira a linha marcada e o valor na lateral. Para voltar a 800 DPI com a tabela testada, selecione **Dpi2** e repita a aplicação.

**Teste físico no CachyOS** — O receptor confirmou a edição de 800 para 1200 DPI no nível 2 e a restauração para 800. A diferença de velocidade dessa edição não foi percebida no teste. Ao selecionar o nível 3 de 1600 DPI, o usuário confirmou que o ponteiro ficou mais rápido. A leitura seguinte confirmou o retorno ao nível 2 de 800 DPI. Nenhum outro campo do perfil ou da tabela de botões mudou. A verificação usou uma janela do aplicativo renderizada fora da tela, com o receptor físico e um perfil local isolado.

[Ver leitura em 1600 DPI](Previews/M999-DPI-1600.png) · [Ver leitura após restaurar 800 DPI](Previews/M999-DPI-800.png)

A gravação dos demais grupos continua experimental e foi verificada apenas com o transporte simulado. Os campos foram identificados pela comparação do software fornecido com o perfil lido no receptor. O projeto não inclui o executável do Windows. A presença do campo de iluminação por si só não comprova o efeito físico na base.

- Em **Botões**, salve no disquete antes de aplicar. O envio cobre os cinco comandos básicos, clique duplo, funções de DPI, multimídia, letras, números, F1 a F12 e teclas comuns de navegação. Mantenha o clique esquerdo em pelo menos um botão. Comandos desconhecidos, desativar, rolagem e macros ficam locais.
- Em **Macros**, o triângulo faz a prévia. **Executar no Linux** exibe os passos e pede confirmação para uma reprodução local. Confira toda a sequência antes de iniciar. Há três segundos para trocar de janela. A reprodução envia teclas e movimentos à sessão ativa e para ao voltar ao M999. Usa `libevdev.so.2` e a permissão existente em `/dev/uinput`. Não há captura global. A suíte testa os eventos em memória.
- Em **Outros ajustes**, o botão do ponteiro chama `kcmshell6 kcm_mouse` no modo real. No simulador, ele continua editando o perfil local.
- Em **Desempenho**, os tempos de suspensão de Bluetooth e 2,4 GHz são campos do perfil lido pelo receptor.

## Testar a bateria

![Exemplo com resposta de bateria simulada de 68%](Previews/USB-F7-exemplo.png)

A imagem acima usa um receptor simulado com 68%. No teste com o M999 físico em 2,4 GHz, o receptor informou **88% • Sem recarga** fora da base, **88% • Carregando** na base e **89% • Carregando** em uma nova consulta. O Linux não publicou um percentual para esse mouse naquela sessão.

1. Use o receptor na base ou no PC e ligue o mouse em 2,4 GHz. Solte o cabo direto do mouse. Clique na bateria da tela principal ou aperte **F7**, confirme seu receptor e clique em **Consultar**. Para os detalhes abaixo, abra **Engrenagem → Idioma e conexão → Diagnóstico USB**.
2. Confirme o receptor do M999 pela caixa à esquerda. **F5** atualiza a lista. **F6** confere apenas metadados pelo kernel.
3. Confira a linha **01**. Se ela estiver sem acesso, leia a seção de permissões antes de continuar. O acesso à linha 00 é desnecessário.
4. Com o mouse na mesa, clique em **Consultar** uma vez. Se o receptor responder, o percentual aparece no diagnóstico e, no modo real da mesma sessão, na tela principal e na bandeja. Para comparar, coloque o mouse na base, aguarde alguns segundos e aperte **F7** no teclado. O receptor pode repetir um valor antigo quando o mouse está inativo.
5. Para registrar cada resultado, clique em **Guardar leitura** e depois **Exportar JSON** antes da próxima consulta. As leituras são salvas em `~/M999-relatorios/`. Para compartilhar uma falha, copie também a mensagem que aparece no rodapé.

A consulta é bloqueada se houver um cabo 320f:22a4 ativo, mais de um receptor 320f:226f, revisão ou descritor incompatível, ausência de confirmação ou uma troca de conexão. O programa confere fabricante, produto, porta, número da conexão, mapa de relatórios, barramento USB e identidade do arquivo HID aberto. O cabeçalho da resposta precisa corresponder ao pedido. O prazo de leitura da resposta é de um segundo. A tela descarta a amostra em dois minutos, ao retirar o receptor ou ao revogar a confirmação. Uma nova solicitação depende de outra ação do usuário.

Se a consulta falhar ou a amostra expirar, o aplicativo volta a usar a bateria do próprio mouse publicada pelo Linux, caso exista. Sem uma fonte válida, o diagnóstico indica **Não informada**. Leituras guardadas para exportação permanecem como registros históricos com horário.

A exportação mantém o formato `m999-diagnostico-usb-v2`. O campo opcional `bateria_receptor` contém o percentual, a indicação de carga e a hora. Os campos `bateria_linux` e `carregando_linux` continuam reservados a informações publicadas pelo kernel. O relatório inclui apenas os dispositivos selecionados e eventos correspondentes, sem números de série, cliques, teclas ou pacotes HID brutos. Limpe o histórico antes de exportar se quiser omitir os eventos. Confira os nomes dos dispositivos antes de compartilhar o arquivo.

## Permissão temporária

O Linux pode deixar visível o descritor em `/sys` e negar acesso ao arquivo correspondente em `/dev`. O diagnóstico exibe essas duas informações separadamente. A detecção passiva funciona sem elevação de privilégios.

Se necessário, leia [Linux/permitir-receptor.sh](Linux/permitir-receptor.sh) e rode o script como usuário comum. Ele verifica se existe um único receptor Telink compatível e seleciona a interface 01. Depois de digitar M999 e autorizar o sudo, o utilitário [setfacl](https://man.archlinux.org/man/setfacl.1.en) concede leitura e escrita à conta atual naquele nó. O script interrompe o processo se já existirem permissões específicas. Requer os utilitários de acl e sudo.

**A permissão vale para todos os processos da sua conta.** A interface também declara funções de teclado. O aplicativo ignora relatórios alheios à consulta e não salva os pacotes recebidos. Ao terminar, retire e recoloque fisicamente o receptor para encerrar a permissão temporária. Fechar o app ou desligar só o mouse mantém o receptor conectado. O instalador não aplica permissões nem instala regras de sistema. Nunca execute M999 com sudo.

## Referências técnicas

O protocolo experimental usa as observações do projeto independente [Wireless Device Battery Monitor, de krisgfx9](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/2c90c5c0b35dce82df7c3b0258453d1f63767e13/src/drivers/redragon_evision.cpp) e o comportamento do [transporte para Linux](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/2c90c5c0b35dce82df7c3b0258453d1f63767e13/src/linux/hid_linux.cpp). A consulta de bateria usa o relatório 04, operação 1A 02, preenchendo o tamanho de 64 bytes anunciado pelo receptor. A documentação [hidraw do Linux](https://docs.kernel.org/hid/hidraw.html) explica o acesso aos relatórios.

## Arquivos principais

| Código | Responsabilidade |
| --- | --- |
| [Usb/LeitorUsb.cs](Usb/LeitorUsb.cs) | Filtrar aparelhos antes de consultar suas interfaces e baterias. |
| [Usb/DescritorHid.cs](Usb/DescritorHid.cs) | Interpretar os formatos de dados anunciados pela interface. |
| [Linux/HidLinux.cs](Linux/HidLinux.cs) | Consultar permissões, selecionar a interface do fabricante e conferir metadados. |
| [Usb/SessaoUsb.cs](Usb/SessaoUsb.cs) | Compartilhar as leituras assíncronas com as janelas e a bandeja. |
| [Telas/ConexaoReal.cs](Telas/ConexaoReal.cs) | Atualizar a tela e o estado da bateria sem perder a aba aberta. |
| [Linux/PerfilReceptor.cs](Linux/PerfilReceptor.cs) | Validar o modelo, ler os blocos do perfil e conferir as gravações. |
| [Core/PerfilMouse.cs](Core/PerfilMouse.cs) | Converter os campos e preservar os dados fora da seleção. |
| [Telas/PerfilReal.cs](Telas/PerfilReal.cs) | Carregar perfis e confirmar mudanças. |
| [Linux/MacroLinux.cs](Linux/MacroLinux.cs) | Reproduzir a sequência local após a confirmação. |
| [Usb/RelatorioUsb.cs](Usb/RelatorioUsb.cs) | Guardar as etapas e exportar dados selecionados. |

## Compilar e testar

Use o SDK .NET 10 no Linux x86-64. A primeira restauração precisa baixar as dependências do NuGet. Na pasta do projeto, execute os comandos abaixo.

```bash
dotnet restore Tests/Tests.csproj
dotnet run --project M999.csproj
```

Para iniciar em um modo específico, encerre a instância anterior, inclusive na bandeja.

```bash
dotnet run --project M999.csproj -- --real
dotnet run --project M999.csproj -- --simulador
dotnet run --project M999.csproj -- --diagnostico
dotnet run --project M999.csproj -- --listar-usb
dotnet run --project M999.csproj -- --verificar-hid
```

Com `--diagnostico`, o terminal mostra o resultado das ações manuais de F6 e F7, inclusive erros. Ao fechar essa janela independente, a sessão termina. Use `--real` e abra **Diagnóstico USB** dentro do aplicativo para compartilhar a leitura com a janela principal e a bandeja.

A opção `--verificar-hid` usa identificação automática. Para um receptor que exija confirmação manual, use F6 na janela do diagnóstico. No terminal, a saída 2 indica falha ao listar USB, a 3 indica ausência de um alvo identificado para a conferência e a 4 indica que a conferência não foi concluída.

A suíte abre janelas sem monitor físico, usa arquivos temporários e simula a resposta do sistema para conferir a identidade HID. No Windows, a simulação adapta os nomes das pastas USB e dispensa links simbólicos. O primeiro comando executa todos os testes. O segundo limita a execução ao diagnóstico e à integração USB. O último gera o pacote portátil no Linux em uma nova pasta dentro de Pacotes.

```bash
dotnet run --project Tests/Tests.csproj -- ./Capturas
dotnet run --project Tests/Tests.csproj -- ./Capturas --so-usb
bash Linux/publicar.sh
```

As variáveis opcionais `M999_TESTE_RADIO` e `M999_TESTE_CABO` aceitam os dois relatórios de referência da Preview 2, gerados sem acesso HID ou bateria publicada pelo Linux. A variável `M999_TESTE_RADIO` também aceita um relatório da Preview 3 com uma consulta do receptor na primeira etapa. A suíte verifica a confirmação, o percentual, o estado de recarga e o horário. Cada arquivo acrescenta três verificações. Os relatórios pessoais ficam fora do pacote.

A suíte também aceita um relatório de um aparelho incompatível para testar o filtro. Defina a variável `M999_TESTE_EXCLUIDO` com o caminho de um relatório contendo uma etapa e execute os testes. Essa amostra é opcional e não acompanha o projeto.

As marcas e as imagens do instalador fornecido para estudo pertencem aos seus respectivos titulares. Consulte a pasta Licencas para ver as licenças das bibliotecas.

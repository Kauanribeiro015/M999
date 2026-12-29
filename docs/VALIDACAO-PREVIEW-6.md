# Preview 6 em desenvolvimento

## Interface original do M999 · 29/12/2026

O instalador da Redragon fornecido pelo usuário contém o pacote `app.7z`. A comparação usou os arquivos de interface desse pacote. O instalador e os executáveis do fabricante ficam fora do projeto.

| Referência no instalador | Resultado no Linux |
| --- | --- |
| `Skin/main.xml` | Janela de 1000 × 640. O texto das abas inativas usa #CACACA. O texto da aba selecionada e da aba sob o ponteiro fica branco. |
| `Skin/XML/CustomControlXML/DeviceProfile.xml` | Seletor de perfil, botão de adição, quatro abas de 187 × 35, nome editável e cinco ações na base da lateral. |
| `Skin/menu.xml` e `Skin/lan_en.xml` | O menu padrão tem Settings, About e Exit nessa ordem. Em português, Configurações, Sobre e Sair. |
| Imagens de `Skin/` | Os 132 PNG das subpastas de `Assets/` têm os mesmos pixels dos arquivos correspondentes. O ícone do aplicativo foi excluído dessa contagem. |

A conferência cobre os recursos visuais acima. Ainda falta comparar o funcionamento de todas as telas lado a lado com o Windows.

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

Na primeira execução da suíte completa, a verificação de alternância entre eco e zero na base falhou. Uma repetição completa com os mesmos binários passou, sem alterações no código da bateria. A causa da falha intermitente permanece em aberto.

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

O SHA-256 abaixo identifica o pacote local com troca automática usado nas quatro rodadas por conexão. A suíte de 110 verificações de perfis também passou diretamente com a biblioteca desse pacote. A Preview 6 continua em desenvolvimento.

```text
0c635a61576c6e4e11671cf440d58caf18c321a7dad4cea8e8d879b08a233b53  M999-3.0-preview6-Linux-x64.tar.gz
```

As [verificações restantes](../CONTINUAR.md#proposta-para-a-preview-6) incluem a bateria ao iniciar e retomar o PC e a comparação lado a lado com o aplicativo original.

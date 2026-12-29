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

A seleção de outro perfil pode aplicar o DPI enquanto Voltar mantém a macro anterior. A [janela padrão](../Previews/M999-Perfil-Parcial.png) conserva o desenho da Redragon. Somente [com F8 ativo](../Previews/M999-Perfil-F8.png) a janela e a bandeja oferecem [Revisar botões](../GUIA.md#revisar-botões-ao-trocar-de-perfil). A revisão foi validada com respostas USB em memória. Falta medir a execução no M999 físico.

### Como repetir

Na raiz do código, em um terminal Bash com o SDK .NET 10, execute os comandos abaixo. As capturas usam perfis de teste.

```bash
area=$(mktemp -d)
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- "$area/troca" --so-troca
dotnet run --no-build --project Tests/Tests.csproj -- "$area/completa"
```

No CachyOS x86-64 com o SDK 10.0.405, a compilação terminou sem erros ou avisos. A suíte completa da Preview 6 passou em **995 verificações**, das quais **84** fazem parte do recorte de troca de perfis. A suíte inclui o menu em inglês e português, as cores das abas e a alternância do F8 com uma macro protegida.

### O que foi conferido em memória

| Ensaio | Resultado |
| --- | --- |
| Selecionar Trabalho pelo menu estendido da bandeja | Com F8 ativo, a dica identifica Voltar e preserva a bateria. A revisão abre com o envio bloqueado. Cancelar mantém a ação anterior. |
| Ocultar o F8 e mudar de aba | A lateral, a edição de Voltar e a bandeja mantêm a apresentação padrão. Atalhos antigos da bandeja ficam inativos. A pendência reaparece ao habilitar o F8, sem gravar. |
| Selecionar Jogo pela janela | O DPI passa de 800 a 1.600. A macro Movimento mantém o intervalo de 480 ms até o usuário reconhecer a cópia anterior e aceitar a troca para 960 ms. |
| Confirmar e editar | A transferência separa o botão do banco, envia os novos eventos e restabelece o vínculo. A cópia anterior fica no histórico. Uma edição posterior para 720 ms usa a autorização do mesmo perfil. |
| Selecionar uma cópia idêntica | O app confere os ajustes e vínculos novamente, sem regravar o banco. |
| Voltar ao perfil padrão | A revisão permite restaurar Voltar. Os 213 bytes de ajustes e botões voltam ao estado inicial. Os eventos continuam no banco sem vínculo. |
| Alterar o perfil, perder a cópia, trocar o receptor ou detectar ajuste externo | A confirmação anterior perde a validade. Os testes também verificam vínculos compartilhados, posições ocultas e botões sem suporte. |

Os [testes](../Tests/TrocaMacros.cs) usam a janela do Avalonia e os comandos do menu nativo com o receptor e o cabo simulados. A conferência dos intervalos examina os bytes do transporte de teste. O mouse só devolve a tabela de vínculos e os ajustes.

### Pacote e bandeja

O [script de publicação](../Linux/publicar.sh) gerou o pacote portátil em uma cópia limpa. A instalação em uma pasta de usuário temporária preservou todos os arquivos, passou em `desktop-file-validate` e recusou uma segunda instalação na mesma pasta. O executável informou `M999 3.0.0-preview.6 • USB`.

Em uma sessão virtual do KWin com XWayland, um observador de teste no D-Bus conferiu o menu exportado. O executável instalado abriu no modo simulador, minimizou, voltou pelo ícone, mostrou os atalhos com F8 e recuperou as três opções originais ao ocultá-los. O menu **Sair** encerrou o processo. Uma janela com a biblioteca do pacote e o transporte em memória confirmou que uma macro pendente só aparece na bandeja com F8 ativo. O ensaio cobriu cabo e receptor simulados, sem gravar no mouse do usuário.

O SHA-256 abaixo identifica apenas o pacote local desta rodada. A Preview 6 continua em desenvolvimento.

```text
6ce62fb21529338ed099b9189618248d42d47e0fc2ee2415c1126584949f3364  M999-3.0-preview6-Linux-x64.tar.gz
```

O próximo passo é o [ensaio físico combinado com o usuário](../CONTINUAR.md#proposta-para-a-preview-6). Gravar novas sequências pode substituir macros inativas que o aparelho não permite recuperar.

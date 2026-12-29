# Preview 6 em desenvolvimento

## Troca de perfis com macros · 29/12/2026

**Resultado.** A seleção de outro perfil pode aplicar o DPI enquanto Voltar mantém a macro anterior. Agora [a janela](../Previews/M999-Perfil-Parcial.png) e a bandeja oferecem [Revisar botões](../GUIA.md#revisar-botões-ao-trocar-de-perfil) até resolver a diferença. A revisão foi validada com respostas USB em memória. Falta medir a execução no M999 físico.

### Como repetir

Na raiz do código, em um terminal Bash com o SDK .NET 10, execute os comandos abaixo. As capturas usam perfis de teste.

```bash
area=$(mktemp -d)
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- "$area/troca" --so-troca
dotnet run --no-build --project Tests/Tests.csproj -- "$area/completa"
```

No CachyOS x86-64 com o SDK 10.0.405, a compilação terminou sem erros ou avisos. A suíte da Preview 5 passou em 911 verificações. O novo caso reproduziu a falta de indicação na bandeja antes da mudança. Na Preview 6, a suíte completa passou em **970 verificações**. O recorte de perfis com macros passou em **60 verificações**, incluindo uma verificação da instalação nova que já fazia parte da suíte.

### O que foi conferido em memória

| Ensaio | Resultado |
| --- | --- |
| Selecionar Trabalho pela bandeja com a janela oculta | O aviso identifica Voltar e preserva a bateria na dica. A revisão abre com o envio bloqueado. Cancelar mantém a ação anterior. |
| Selecionar Jogo pela janela | O DPI passa de 800 a 1.600. A macro Movimento mantém o intervalo de 480 ms até o usuário reconhecer a cópia anterior e aceitar a troca para 960 ms. |
| Confirmar e editar | A transferência separa o botão do banco, envia os novos eventos e restabelece o vínculo. A cópia anterior fica no histórico. Uma edição posterior para 720 ms usa a autorização do mesmo perfil. |
| Selecionar uma cópia idêntica | O app confere os ajustes e vínculos novamente, sem regravar o banco. |
| Voltar ao perfil padrão | A revisão permite restaurar Voltar. Os 213 bytes de ajustes e botões voltam ao estado inicial. Os eventos continuam no banco sem vínculo. |
| Alterar o perfil, perder a cópia, trocar o receptor ou detectar ajuste externo | A confirmação anterior perde a validade. Os testes também verificam vínculos compartilhados, posições ocultas e botões sem suporte. |

Os [testes](../Tests/TrocaMacros.cs) usam a janela do Avalonia e os comandos do menu nativo com o receptor e o cabo simulados. A conferência dos intervalos examina os bytes do transporte de teste. O mouse só devolve a tabela de vínculos e os ajustes.

### Pacote e bandeja

O [script de publicação](../Linux/publicar.sh) gerou o pacote portátil em uma cópia limpa. A instalação em uma pasta de usuário temporária preservou todos os arquivos, passou em `desktop-file-validate` e recusou uma segunda instalação na mesma pasta. O executável informou `M999 3.0.0-preview.6 • USB`.

Em um ensaio local adicional, uma sessão virtual do KWin com XWayland usou um observador de teste no D-Bus. Uma janela com a biblioteca do pacote e o transporte em memória exportou **⚠ Trabalho** e **Revisar botões (1)** com a janela oculta. Acionar a revisão pelo menu abriu a comparação sem gravar nas duas conexões simuladas. O executável instalado também abriu no modo simulador e fechou pelo menu **Sair**. Esses testes não exigiram mexer na sessão Plasma do usuário.

O SHA-256 abaixo identifica apenas o pacote local desta rodada. A Preview 6 continua em desenvolvimento.

```text
900ccd1d9e4dea18e8ebaf4cead9f8f6c856dd91eaa3ef477b3e62c33be00a30  M999-3.0-preview6-Linux-x64.tar.gz
```

O próximo passo é o [ensaio físico combinado com o usuário](../CONTINUAR.md#proposta-para-a-preview-6). Gravar novas sequências pode substituir macros inativas que o aparelho não permite recuperar.

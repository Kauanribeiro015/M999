<h1 align="center">M999 Ultra para Linux</h1>

<p align="center">
  Configure seu <strong>Redragon King Ultra M999</strong> pelo cabo USB ou pelo receptor de 2,4 GHz.<br>
  Troque de perfil com um clique e acompanhe a bateria pela bandeja do KDE.
</p>

<p align="center">
  <a href="https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.0"><img src="docs/badges/release.svg" alt="Versão estável 3.0.0"></a>
  <a href="#compatibilidade"><img src="docs/badges/linux.svg" alt="Linux x86-64"></a>
  <a href="#compilar-e-testar"><img src="docs/badges/avalonia.svg" alt="Avalonia e .NET 10"></a>
</p>

<p align="center">
  <strong><a href="#instalação">Instalação</a></strong> ·
  <a href="https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz">Baixar versão portátil</a> ·
  <a href="GUIA.md">Guia de uso</a> ·
  <a href="https://github.com/Kauanribeiro015/M999/issues">Suporte</a> ·
  <a href="docs/README.en.md">English</a>
</p>

<p align="center">
  <a href="Previews/M999-3.0-CachyOS.png"><img src="Previews/M999-3.0-CachyOS.png" width="740" alt="Janela do M999 Ultra no CachyOS com o mouse em 2,4 GHz e 95% de bateria"></a>
  <br><sub>Versão 3.0 no CachyOS com KDE Plasma. O receptor informou 95% de bateria.</sub>
</p>

O **M999 Ultra** é um aplicativo independente que configura o mouse diretamente no Linux, sem precisar do Windows ou do Wine. Você pode, por exemplo, usar um perfil de 800 DPI para o dia a dia e outro de 1.600 DPI para jogar. Com a gravação automática ativa, a escolha na lista aplica os ajustes compatíveis ao mouse.

| [Botões](GUIA.md#funções-dos-botões) | [Macros](GUIA.md#salvar-e-editar-macros) | [Outros ajustes](GUIA.md#dpi-do-sensor-0070) | [Desempenho](GUIA.md#recursos-locais-e-desempenho) |
| :---: | :---: | :---: | :---: |
| [![Atribuição de macro ao botão Voltar](Previews/M999-Voltar.png)](Previews/M999-Voltar.png) | [![Gravação de teclas e movimentos](Previews/M999-Macro-REC.png)](Previews/M999-Macro-REC.png) | [![Nível de 800 DPI ativo a 1.000 Hz](Previews/M999-Niveis.png)](Previews/M999-Niveis.png) | [![Suspensão, debounce e luz da base](Previews/M999-Desempenho.png)](Previews/M999-Desempenho.png) |

*Clique nas miniaturas para ampliar. Os exemplos das quatro abas usam o simulador.*

## Recursos

- **DPI e frequência** — configure cinco níveis de sensibilidade e escolha entre 125, 250, 500 ou 1.000 Hz.
- **Botões e macros** — atribua atalhos, grave teclas e cliques e ajuste a pausa entre as ações. As novas macros ficam disponíveis em todos os perfis, com atribuições independentes.
- **Desempenho** — ajuste o debounce do clique, os tempos de suspensão e a iluminação da base.
- **Perfis** — crie, duplique, importe e exporte configurações. As macros já autorizadas acompanham a troca de perfil na mesma sessão.
- **Bateria** — veja o nível, o estado de recarga e o horário da leitura na bandeja. Fora da base, as consultas periódicas param quando o mouse sem fio entra em repouso.

## Compatibilidade

Testado no **CachyOS x86-64 com KDE Plasma e Wayland**. Use uma conexão por vez.

| Conexão do M999 | Identificação USB | Suporte na 3.0 |
| --- | --- | --- |
| Receptor de 2,4 GHz no PC ou na base | `320f:226f` · Telink 0104 | Bateria, perfis, botões e macros |
| Cabo de dados direto no mouse | `320f:22a4` · EVISION 0104 | Bateria, perfis, botões e macros |
| Bluetooth direto | — | Sem suporte |

Outros modelos podem usar os mesmos identificadores. Confirme o modelo antes de autorizar a conexão. A versão 3.0 não faz pareamento nem atualiza o firmware.

## Instalação

Use Linux x86-64 com systemd e udev, Git, Make e o **SDK .NET 10**. Confira se `dotnet --list-sdks` mostra uma versão 10. A primeira compilação baixa dependências da internet. Veja os [utilitários necessários](GUIA.md#instalar-no-sistema) para instalações mínimas.

Se você já usou `./instalar.sh`, siga o [guia de migração](GUIA.md#trocar-a-instalação-pessoal-pela-do-sistema) antes de trocar de instalação.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
sudo make install
```

Abra **M999 Ultra 3.0** no menu ou execute `m999` sem sudo. Se aparecer **Sem acesso**, reconecte o receptor ou o cabo e confira a [permissão USB](GUIA.md#acesso-usb-automático).

A compilação usa sua conta. O instalador copia o aplicativo para `/usr/local` e configura o acesso USB da sessão local ativa para as duas conexões compatíveis. A gravação automática e o envio de macros continuam dependendo da sua autorização.

Para [desinstalar](GUIA.md#desinstalar-do-sistema), saia do aplicativo pela bandeja e rode o comando abaixo na mesma pasta do repositório.

```bash
sudo make uninstall
```

O comando remove o aplicativo do sistema e sua regra USB. **Desconecte e reconecte o USB** para encerrar o acesso concedido à conexão atual. Seus perfis, macros, vínculos manuais de porta e eventuais cópias pessoais ficam preservados.

### Como executar

**Versão portátil 3.0.0** — se preferir rodar sem compilar, use o pacote da versão publicada. Ele vem sem o Makefile e sem a configuração automática de permissões USB.

Baixe o [pacote Linux x86-64](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz) e seu [arquivo SHA-256](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz.sha256) na mesma pasta. O pacote inclui o runtime do .NET.

Confira o download no terminal. Se a verificação falhar, baixe os arquivos novamente.

```bash
sha256sum -c M999-3.0-Linux-x64.tar.gz.sha256
```

Com o resultado `OK`, extraia o pacote e execute o aplicativo como usuário comum.

```bash
tar -xzf M999-3.0-Linux-x64.tar.gz
cd M999-3.0-Linux-x64
./M999 --real
```

Para instalar uma cópia pessoal com atalho no menu, execute `./instalar.sh` na pasta extraída, sem sudo. Se já instalou uma prévia, consulte as [instruções de reinstalação](LEIA-ME.txt). As duas formas de instalação usam os mesmos perfis em `~/.config/M999-Preview3` por padrão.

### Primeira conexão

1. Conecte o receptor ou o cabo e mova o mouse. Pressione **F8** para mostrar as ferramentas do Linux.
2. Para mudar o idioma, abra a engrenagem, entre em **Language and connection** e selecione **Português (Brasil)**.
3. Confirme o dispositivo e use **Ler do mouse** para conferir o perfil. Na versão portátil, se aparecer **Sem acesso**, siga o [guia de permissão temporária](GUIA.md#permissão-temporária). Nunca execute o aplicativo com `sudo`.
4. Para aplicar as próximas edições, configure a [gravação automática](GUIA.md#gravação-automática-e-memória-do-mouse). Pressione **F8** de novo para ocultar as ferramentas. **F7** solicita uma leitura de bateria.

[Iniciar com o KDE](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde) · [Vincular o receptor](GUIA.md#vincular-a-porta-do-receptor-no-cachyos) · [Configurar o cabo](GUIA.md#gravar-ajustes-pelo-cabo-usb) · [Salvar perfis](GUIA.md#backup-local)

> [!IMPORTANT]
> O envio de macros exige autorização separada e pode substituir macros inativas. O mouse permite conferir as atribuições dos botões, mas não fornece os eventos antigos. Guarde uma cópia das suas sequências antes de gravar.

## Compilar e testar

Use Git e o **SDK .NET 10**. A suíte usa dispositivos de teste em memória e pode rodar sem o mouse conectado.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- ./Capturas
```

Para explorar as quatro abas com preferências temporárias, rode o simulador em Bash.

```bash
env XDG_CONFIG_HOME="$(mktemp -d)" dotnet run --no-build --project M999.csproj -- --simulador
```

Para usar o aparelho, encerre outra cópia aberta na bandeja e rode `dotnet run --project M999.csproj -- --real`. O comando `bash Linux/publicar.sh` gera o pacote portátil em `Pacotes/`.

A [validação da 3.0](docs/VALIDACAO-3.0.md) registra **1.090 verificações** e a leitura do M999 físico após a instalação. A [comparação das quatro abas](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/Comparacao-M999-3.0.html) abre no navegador. O programa original rodou no Wine com respostas reproduzidas em um receptor virtual.

## Intervalos das macros

A [macro de teste](Exemplos/Movimento-M999.json) move o ponteiro 80 unidades à direita e espera 480 ms antes de voltar. Com uma execução, o KDE registrou 480 ms tanto pelo cabo quanto pelo receptor de 2,4 GHz.

<details>
<summary>Ver as medições por cabo e pelo receptor</summary>

| Intervalo | Configurado | Cabo USB | Receptor 2,4 GHz |
| --- | ---: | ---: | ---: |
| Ida até a volta, uma repetição | 480 ms | 480 ms | 480 ms |
| Primeira ida até a volta, duas repetições | 480 ms | 480 ms | 479,8 ms |
| Entre o fim do primeiro ciclo e o início do segundo | 100 ms | 101,1 ms | 101,1 ms |
| Segunda ida até a volta | 480 ms | 479 ms | 479,9 ms |

Nos dois testes, a janela recebeu a pressão e a soltura de **Voltar** e **Avançar** após a restauração. A releitura confirmou os 213 bytes originais de ajustes e botões. A medição começa no primeiro movimento.

[Ver o ensaio da troca automática de macros entre perfis](docs/VALIDACAO-PREVIEW-6.md#medições-no-m999-físico)

</details>

## Suporte e contribuições

Ao [relatar um problema](https://github.com/Kauanribeiro015/M999/issues/new), informe a versão do aplicativo, a distribuição Linux, o ambiente gráfico, a conexão usada e os passos para reproduzir o erro. Remova dados pessoais de capturas e relatórios. Para contribuir com código, confira o [guia de desenvolvimento](CONTINUAR.md).

Projeto independente de [Kauanribeiro015](https://github.com/Kauanribeiro015), sem vínculo oficial com a Redragon. As marcas e artes pertencem aos respectivos titulares. Consulte as [referências técnicas](GUIA.md#referências-técnicas) e as [licenças das dependências](Licencas/).

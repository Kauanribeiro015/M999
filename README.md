# M999 Ultra para Linux

[English](docs/README.en.md) · [Guia de uso](GUIA.md) · [Versão portátil](https://github.com/Kauanribeiro015/M999/releases/latest)

Aplicativo nativo para configurar o **Redragon King Ultra M999** pelo cabo USB ou receptor de 2,4 GHz. Ajuste o DPI e a taxa de atualização, remapeie botões, grave macros e controle a luz da base. A bandeja do KDE mostra a bateria e permite trocar de perfil.

<p align="center">
  <img src="Previews/M999-3.0-CachyOS.png" width="620" alt="M999 Ultra 3.0 no KDE Plasma">
</p>

## Instalação

Requer Linux x86-64 com systemd e udev, Git, Make e o SDK .NET 10. Testado no CachyOS com KDE Plasma e Wayland. Bluetooth ainda não é suportado.

O pacote portátil não instala a regra de acesso USB automático. Se já usou `./instalar.sh`, veja [como migrar](GUIA.md#trocar-a-instalação-pessoal-pela-do-sistema).

```sh
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
sudo make install
```

Abra **M999 Ultra 3.0.2** pelo menu ou execute `m999` sem sudo. O instalador configura o [acesso USB](GUIA.md#acesso-usb-automático) para a sessão local ativa. Se aparecer **Sem acesso**, reconecte o cabo ou o receptor.

Na versão compilada deste repositório, pressione **F7**, confirme o receptor e clique em **Monitor** para acompanhar **somente a bateria em 2,4 GHz**. Para iniciar o monitor automaticamente ao entrar no KDE, [vincule a porta do receptor](GUIA.md#vincular-a-porta-do-receptor-no-cachyos) e configure o [início na bandeja](GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde). A gravação de ajustes pode continuar desligada. Essa opção foi adicionada após o pacote portátil 3.0.2.

Para [gravar as próximas edições](GUIA.md#gravação-automática-e-memória-do-mouse), pressione **F8 → Auto-save to mouse**, confira o dispositivo e clique em **Confirm and enable**. O app lê os ajustes primeiro. Para apenas consultar o perfil, use **Read mouse**.

## Desinstalação

Saia do aplicativo pela bandeja e rode o comando abaixo na pasta do projeto.

```sh
sudo make uninstall
```

Reconecte o USB para encerrar a permissão da conexão atual. Seus perfis e macros ficam no computador.

[Compilar e testar](GUIA.md#compilar-e-testar) · [Testes de hardware](docs/VALIDACAO-3.0.md#bateria-no-login-após-a-302) · [Relatar um problema](https://github.com/Kauanribeiro015/M999/issues/new)

## Licença

O código original do M999 está sob a [GNU GPL versão 3](LICENSE) (`GPL-3.0-only`). As [dependências](Licencas/) mantêm suas próprias licenças.

Projeto independente, sem vínculo com a Redragon. A licença do código não abrange marcas nem imagens de terceiros.

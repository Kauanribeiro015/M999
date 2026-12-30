#!/usr/bin/env bash
# Instalação do código-fonte. A conta que chamou sudo compila, o root só instala.
set -euo pipefail
umask 022
cd -- "$(dirname -- "$0")/.."

falha() { echo "$1" >&2; exit 1; }
acao=${1-}
[[ $acao == install || $acao == uninstall ]] || falha 'Use make install ou make uninstall.'
raiz=${DESTDIR-}
if [[ -n $raiz ]]; then
    [[ $raiz == /* ]] || falha 'DESTDIR precisa ser uma pasta absoluta.'
    raiz=$(realpath -m -- "$raiz")
    [[ $raiz != / ]] || falha 'Para instalar no sistema, omita DESTDIR.'
else
    (( EUID == 0 )) || falha "Use sudo make $acao."
    command -v udevadm >/dev/null || falha 'É necessário ter udevadm no sistema.'
fi

base=$raiz/usr/local
app=$base/lib/m999
bin=$base/bin/m999
destinos=(
    "$base/share/applications/m999-preview3.desktop"
    "$base/share/icons/hicolor/256x256/apps/m999-ultra.png"
    "$base/lib/udev/rules.d/71-m999-ultra.rules"
)
existe() { [[ -e $1 || -L $1 ]]; }
# Não substituir comandos, regras locais ou atalhos de outra instalação.
anterior=false
if existe "$app"; then
    [[ ! -L $app && -f $app/.make-install/71-m999-ultra.rules ]] ||
        falha "Instalação desconhecida em $app. Nada foi alterado."
    anterior=true
fi
if existe "$bin"; then
    [[ $anterior == true && -L $bin && $(readlink "$bin") == ../lib/m999/M999 ]] ||
        falha "Já existe outro comando em $bin."
fi
for alvo in "${destinos[@]}"; do
    if existe "$alvo"; then
        [[ $anterior == true && -f $alvo && ! -L $alvo ]] &&
            cmp -s -- "$alvo" "$app/.make-install/${alvo##*/}" ||
            falha "Arquivo diferente em $alvo. Nada foi alterado."
    fi
done

# Atualiza apenas os nós hidraw da interface 01 dos dois candidatos USB.
# A regra verifica também fabricante, produto e revisão. Ela não cria vínculos.
atualizar_usb() {
    [[ -z $raiz ]] || return 0
    local no iface usb
    udevadm control --reload-rules || return 1
    for no in /sys/class/hidraw/hidraw*; do
        iface=$(readlink -e "$no/device/..") || continue
        usb=${iface%/*}
        [[ -r $iface/bInterfaceNumber && $(<"$iface/bInterfaceNumber") == 01 &&
           -r $usb/idVendor && $(<"$usb/idVendor") == 320f &&
           -r $usb/idProduct && $(<"$usb/idProduct") =~ ^(226f|22a4)$ &&
           -r $usb/bcdDevice && $(<"$usb/bcdDevice") == 0104 ]] || continue
        udevadm trigger --action=change --settle "$no" || return 1
    done
}

if [[ $acao == uninstall ]]; then
    if ! $anterior; then echo 'O M999 não está instalado pelo Makefile.'; exit 0; fi
    rm -f -- "$bin" "${destinos[@]}"
    rm -rf -- "$app"
    atualizar_usb || falha 'Arquivos removidos. Reinicie para recarregar as regras USB.'
    echo 'M999 removido. Perfis, macros e vínculos manuais foram preservados.'
    echo 'Para encerrar os acessos USB anteriores, desconecte e reconecte o dispositivo.'
    exit 0
fi

[[ $(uname -m) == x86_64 ]] || falha 'Esta versão requer Linux x86-64.'
if command -v udevadm >/dev/null && grep -qw verify <<<"$(udevadm --help)"; then
    udevadm verify Linux/71-m999-ultra.rules
fi
compilacao=$(mktemp -d /tmp/m999-build.XXXXXXXX)
etapa=
ativando=false
recarregar=false
alterados=()
restaurar() {
    local alvo salvo ok=true
    # Se a troca já aconteceu, retire a versão nova sem apagar a anterior.
    if ! existe "$novo" && existe "$app"; then
        mv -T -- "$app" "$novo" || ok=false
    fi
    if existe "$etapa/anterior"; then
        mv -T -- "$etapa/anterior" "$app" || ok=false
    fi
    for alvo in "${alterados[@]}"; do
        salvo=$etapa/originais/${alvo##*/}
        if existe "$salvo"; then
            mv -Tf -- "$salvo" "$alvo" || ok=false
        else
            rm -f -- "$alvo" || ok=false
        fi
    done
    if $recarregar && ! atualizar_usb; then
        echo 'Reconecte o mouse após reiniciar para recarregar as regras USB.' >&2
        ok=false
    fi
    "$ok"
}
limpar() {
    trap '' HUP INT TERM
    if $ativando; then
        if restaurar; then
            echo 'Instalação interrompida. Estado anterior restaurado.' >&2
        else
            echo "Restauração incompleta. Arquivos de recuperação preservados em $etapa." >&2
            etapa=
        fi
    fi
    rm -rf -- "$compilacao"
    if [[ -n $etapa ]]; then rm -rf -- "$etapa"; fi
}
trap limpar EXIT
trap 'exit 129' HUP
trap 'exit 130' INT
trap 'exit 143' TERM
# O SDK pode estar instalado somente na conta do usuário, fora do PATH do sudo.
executar=()
if (( EUID == 0 )); then
    [[ ${SUDO_UID-} =~ ^[1-9][0-9]*$ ]] || falha 'Inicie sudo make install a partir de uma conta comum.'
    IFS=: read -r usuario _ uid _ _ casa _ < <(getent passwd "$SUDO_UID")
    [[ $uid == "$SUDO_UID" && $casa == /* ]] || falha 'Conta de compilação inválida.'
    chown "$uid" "$compilacao"
    executar=(runuser -u "$usuario" -- env -i HOME="$casa" USER="$usuario"
        PATH="/usr/local/bin:/usr/bin:/bin:$casa/.dotnet:$casa/.local/share/dotnetup/dotnet:$casa/.local/bin")
fi
"${executar[@]}" dotnet --list-sdks | grep -E '^10\.' ||
    falha 'Instale o SDK .NET 10 na conta que executa o make.'
"${executar[@]}" dotnet publish M999.csproj -c Release -r linux-x64 --self-contained true \
    -o "$compilacao/app" -p:DebugType=None -p:DebugSymbols=false

# Copie primeiro para uma área privada no mesmo sistema de arquivos. A instalação
# em uso permanece disponível até a conclusão da compilação e da validação.
mkdir -p -- "$base/lib" "${bin%/*}"
etapa=$(mktemp -d "$base/lib/.m999.XXXXXXXX")
novo=$etapa/app
cp -RP --no-preserve=ownership,mode -- "$compilacao/app" "$novo"
[[ ! -L $novo && -d $novo && -z $(find "$novo" ! -type f ! -type d -print -quit) ]] ||
    falha 'Publicação com arquivos inesperados.'
cp -R -- Licencas "$novo/"
find "$novo" -type f -exec chmod 0644 {} +
find "$novo" -type d -exec chmod 0755 {} +
chmod 0755 "$novo/M999" "$novo/createdump"
install -Dm644 Linux/m999-preview3.desktop "$novo/.make-install/m999-preview3.desktop"
install -m644 Assets/app.png "$novo/.make-install/m999-ultra.png"
install -m644 Linux/71-m999-ultra.rules "$novo/.make-install/"
mkdir -- "$etapa/originais"
for alvo in "$bin" "${destinos[@]}"; do
    mkdir -p -- "${alvo%/*}"
    if existe "$alvo"; then cp -a -- "$alvo" "$etapa/originais/"; fi
done

# O EXIT desfaz também uma cópia que falhou depois de tocar no destino.
ativando=true
if $anterior; then mv -T -- "$app" "$etapa/anterior"; fi
mv -T -- "$novo" "$app"
alterados+=("$bin")
ln -sfnT ../lib/m999/M999 "$bin"
for alvo in "${destinos[@]}"; do
    alterados+=("$alvo")
    install -m644 -T "$app/.make-install/${alvo##*/}" "$alvo"
done
recarregar=true
atualizar_usb || falha 'Não foi possível ativar as permissões USB.'
ativando=false
echo "M999 Ultra 3.0.1 instalado em $app."
echo 'Abra pelo menu ou execute m999 sem sudo. Se faltar acesso, reconecte o receptor ou o cabo.'

#!/usr/bin/env bash
# A permissão é temporária, exceto com --vincular-cabo e confirmação explícita.
set -euo pipefail
export PATH=/usr/bin:/bin
falha() { printf '%s\n' "$1" >&2; exit 1; }
(( EUID != 0 )) || falha 'Execute como usuário comum. O script pede sudo apenas para a autorização.'
opcao=${1-}
if (( $# == 0 )); then
    id=226f marca=Telink produto='2.4G Wireless Receiver' tipo='receptor'
    conflito='Retire o cabo de dados do mouse. Mantenha o receptor e a base conectados.'
elif (( $# == 1 )) && [[ $1 == --cabo || $1 == --vincular-cabo || $1 == --mostrar-regra-cabo ]]; then
    id=22a4 marca=EVISION produto='3-mode mouse' tipo='mouse por cabo'
    conflito='Desconecte o receptor e ligue o cabo de dados diretamente ao M999.'
else
    falha 'Uso: ./permitir-receptor.sh [--cabo | --vincular-cabo | --mostrar-regra-cabo]'
fi
buscar_usb_m999() {
    local porta hid caminho alvo arquivo codigo nome fabricante rev iface
    local total=0
    local -a nos=()
    for porta in /sys/bus/usb/devices/*; do
        [[ -r "$porta/idVendor" && -r "$porta/idProduct" ]] || continue
        [[ $(<"$porta/idVendor") == 320f ]] || continue
        codigo=$(<"$porta/idProduct")
        [[ $codigo == 22a4 || $codigo == 226f ]] || continue
        [[ $codigo == "$id" ]] || falha "$conflito"
        ((++total))
        [[ -r "$porta/manufacturer" && -r "$porta/product" && -r "$porta/bcdDevice" ]] || continue
        fabricante=$(<"$porta/manufacturer")
        nome=$(<"$porta/product")
        rev=$(<"$porta/bcdDevice")
        [[ "$fabricante" == "$marca" && "$nome" == "$produto" && "$rev" == 0104 ]] || continue
        for iface in "$porta"/*:*; do
            [[ -r "$iface/bInterfaceNumber" && -r "$iface/bInterfaceClass" ]] || continue
            [[ $(<"$iface/bInterfaceNumber") == 01 && $(<"$iface/bInterfaceClass") == 03 ]] || continue
            for hid in "$iface"/0003:*/hidraw/hidraw*; do
                [[ -d $hid ]] || continue
                arquivo=$(basename -- "$hid")
                [[ $arquivo =~ ^hidraw[0-9]{1,6}$ ]] || continue
                alvo="/dev/$arquivo"
                [[ -c $alvo && ! -L $alvo ]] || continue
                caminho=$(readlink -e -- "$hid")
                [[ $caminho == "$(readlink -e -- "/sys/class/hidraw/$arquivo")" ]] || continue
                nos+=("$alvo")
                conexao="$caminho/$(<"$porta/devnum")/$(stat -c '%d:%i:%t:%T' -- "$alvo")"
            done
        done
    done
    [[ $total == 1 && ${#nos[@]} == 1 ]] || falha "É necessário um único dispositivo $marca 320f:$id rev. 0104 com HID 01. Nada foi alterado."
    no=${nos[0]}
}
buscar_usb_m999
vincular_cabo_m999() {
    local propriedades porta_usb regra
    propriedades=$(udevadm info --query=property --name="$no")
    porta_usb=$(sed -n 's/^ID_PATH=//p' <<<"$propriedades")
    [[ $porta_usb =~ ^[a-zA-Z0-9._:-]+$ ]] || falha 'O caminho desta porta USB não é compatível.'
    grep -qx 'ID_BUS=usb' <<<"$propriedades" && grep -qx 'ID_USB_INTERFACE_NUM=01' <<<"$propriedades" ||
        falha 'Não foi possível validar a interface USB 01.'
    regra=$(cat <<EOF
# M999 Ultra EVISION 0104. Somente a interface de configuração do cabo confirmado.
ACTION=="add|change", SUBSYSTEM=="hidraw", KERNEL=="hidraw*", ENV{ID_BUS}=="usb", ENV{ID_USB_INTERFACE_NUM}=="01", ENV{ID_PATH}=="$porta_usb", ATTRS{idVendor}=="320f", ATTRS{idProduct}=="22a4", ATTRS{bcdDevice}=="0104", ATTRS{manufacturer}=="EVISION", ATTRS{product}=="3-mode mouse", SYMLINK+="m999/cabo-0104", TAG+="uaccess"
EOF
)
    if [[ $opcao == --mostrar-regra-cabo ]]; then printf '%s\n' "$regra"; exit 0; fi
    destino=/etc/udev/rules.d/71-m999-cabo.rules
    temporaria=$(mktemp -d)
    trap 'unlink "$temporaria/71-m999-cabo.rules"; rmdir "$temporaria"' EXIT
    arquivo_regra="$temporaria/71-m999-cabo.rules"
    printf '%s\n' "$regra" > "$arquivo_regra"
    udevadm verify "$arquivo_regra"
    if [[ -e $destino || -L $destino ]]; then
        [[ -f $destino && ! -L $destino ]] && cmp -s "$destino" "$arquivo_regra" ||
            falha 'Já existe outra regra de cabo. Ela foi preservada.'
    fi
    echo "M999 por cabo • EVISION 320f:22a4 • HID 01 • $porta_usb"
    echo 'A regra permanece após reiniciar. Programas da sessão local ativa poderão'
    echo 'ler e escrever na interface 01 deste modelo nesta porta. O aplicativo'
    echo 'poderá gravar edições automaticamente se essa opção estiver ligada.'
    echo "Regra de acesso em $destino. Não desconecte o mouse durante a autorização."
    read -r -p 'Se este é seu M999, digite M999 e pressione Enter: ' confirmar
    [[ $confirmar == M999 ]] || falha 'Cancelado. Nada foi alterado.'
    anterior="$conexao"
    sudo -v
    buscar_usb_m999
    [[ $conexao == "$anterior" ]] || falha 'A conexão mudou. Nenhum acesso foi concedido.'
    if [[ ! -e $destino && ! -L $destino ]]; then
        sudo /usr/bin/install -T -o root -g root -m 0644 -- "$arquivo_regra" "$destino"
    fi
    [[ ! -L $destino ]] && cmp -s "$arquivo_regra" "$destino" || falha 'Não foi possível conferir a regra.'
    sudo /usr/bin/udevadm control --reload-rules
    sudo /usr/bin/udevadm trigger --action=change --settle "/sys/class/hidraw/${no##*/}"
    [[ -r $no && -w $no && /dev/m999/cabo-0104 -ef $no ]] ||
        falha 'Regra salva. Reconecte o cabo na mesma porta e confira o acesso.'
    echo 'Cabo vinculado. Pode fechar o terminal.'
}
if [[ $opcao == --mostrar-regra-cabo ]]; then vincular_cabo_m999; fi
if [[ $opcao != --vincular-cabo && -r $no && -w $no ]]; then
    echo 'Sua conta já tem acesso.'
    exit 0
fi
command -v sudo >/dev/null || falha 'sudo indisponível. Não execute o app como administrador.'
if grep -Eq '^NoNewPrivs:[[:space:]]*1$' /proc/self/status; then
    echo 'Este terminal bloqueia o sudo. Abra o Konsole pelo menu do KDE e execute o comando abaixo.' >&2
    printf 'bash %q' "$(readlink -e -- "$0")" >&2
    if [[ -n $opcao ]]; then printf ' %q' "$opcao" >&2; fi
    printf '\n' >&2
    exit 1
fi
if [[ $opcao == --vincular-cabo ]]; then vincular_cabo_m999; exit 0; fi
command -v getfacl >/dev/null && command -v setfacl >/dev/null || falha 'Falta o pacote acl (getfacl e setfacl).'
validar_acl_m999() {
    local lista
    lista=$(getfacl -cpn -- "$no") || falha 'Não foi possível conferir as permissões.'
    if grep -Eq '^(user|group):[^:]+:|^mask:' <<<"$lista"; then
        falha 'Já existem permissões específicas neste dispositivo. Elas foram preservadas.'
    fi
}
validar_acl_m999
echo "M999 • $tipo • $marca 320f:$id • HID 01 • $no"
echo 'Até desconectar o USB, os programas da sua conta poderão ler e escrever nessa interface.'
if [[ $id == 226f ]]; then echo 'O receptor também declara funções de teclado nessa interface.'; fi
echo 'Só prossiga se for o seu M999 Ultra. Não troque o dispositivo durante o procedimento.'
read -r -p 'Para autorizar, digite M999 e pressione Enter: ' confirmar
[[ $confirmar == M999 ]] || falha 'Cancelado. Nada foi alterado.'
anterior="$conexao"
sudo -v
buscar_usb_m999
[[ $conexao == "$anterior" ]] || falha 'A conexão mudou. Nenhum acesso foi concedido.'
validar_acl_m999
sudo /usr/bin/setfacl -m "u:$EUID:rw-" -- "$no"
[[ -r $no && -w $no ]] || falha 'Não foi possível conferir o acesso. Retire e recoloque o USB.'
echo 'Permissão aplicada. Ao terminar, desconecte o USB para encerrar o acesso.'

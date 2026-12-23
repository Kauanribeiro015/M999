#!/usr/bin/env bash
# Opcional. A permissão pertence ao nó atual e some ao desconectar o USB.
set -euo pipefail
export PATH=/usr/bin:/bin
falha() { printf '%s\n' "$1" >&2; exit 1; }
(( EUID != 0 )) || falha 'Execute como usuário comum. Só a etapa setfacl precisa de sudo.'
if (( $# == 0 )); then
    id=226f marca=Telink produto='2.4G Wireless Receiver' tipo='receptor'
    conflito='Retire o cabo de dados do mouse. Mantenha o receptor e a base conectados.'
elif (( $# == 1 )) && [[ $1 == --cabo ]]; then
    id=22a4 marca=EVISION produto='3-mode mouse' tipo='mouse por cabo'
    conflito='Desconecte o receptor e ligue o cabo de dados diretamente ao M999.'
else
    falha 'Uso: ./permitir-receptor.sh [--cabo]'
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
if [[ -r $no && -w $no ]]; then
    echo 'Sua conta já tem acesso.'
    exit 0
fi
command -v getfacl >/dev/null && command -v setfacl >/dev/null || falha 'Falta o pacote acl (getfacl e setfacl).'
command -v sudo >/dev/null || falha 'sudo indisponível. Não execute o app como administrador.'
if grep -Eq '^NoNewPrivs:[[:space:]]*1$' /proc/self/status; then
    echo 'Este terminal bloqueia o sudo. Abra o Konsole pelo menu do KDE e execute o comando abaixo.' >&2
    printf 'bash %q' "$(readlink -e -- "$0")" >&2
    if [[ $id == 22a4 ]]; then printf ' --cabo' >&2; fi
    printf '\n' >&2
    exit 1
fi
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

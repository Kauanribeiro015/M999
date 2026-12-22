#!/usr/bin/env bash
# Opcional. A permissão pertence ao nó atual e some ao retirar o receptor.
set -euo pipefail
export PATH=/usr/bin:/bin
falha() { printf '%s\n' "$1" >&2; exit 1; }
(( EUID != 0 )) || falha 'Execute como usuário comum. Só a etapa setfacl precisa de sudo.'
(( $# == 0 )) || falha 'Uso: ./permitir-receptor.sh'
buscar_receptor_m999() {
    local porta hid caminho alvo arquivo codigo nome fabricante rev iface
    local total=0
    local -a nos=()
    for porta in /sys/bus/usb/devices/*; do
        [[ -r "$porta/idVendor" && -r "$porta/idProduct" ]] || continue
        [[ $(<"$porta/idVendor") == 320f ]] || continue
        codigo=$(<"$porta/idProduct")
        [[ $codigo != 22a4 ]] || falha 'Retire o cabo de dados do mouse. Mantenha o receptor e a base conectados.'
        [[ $codigo == 226f ]] || continue
        ((++total))
        [[ -r "$porta/manufacturer" && -r "$porta/product" && -r "$porta/bcdDevice" ]] || continue
        fabricante=$(<"$porta/manufacturer")
        nome=$(<"$porta/product")
        rev=$(<"$porta/bcdDevice")
        [[ "$fabricante" == Telink && "$nome" == '2.4G Wireless Receiver' && "$rev" == 0104 ]] || continue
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
    [[ $total == 1 && ${#nos[@]} == 1 ]] || falha 'Não encontrei um único receptor Telink 320f:226f rev. 0104 com HID 01. Nada foi alterado.'
    no=${nos[0]}
}
buscar_receptor_m999
if [[ -r $no && -w $no ]]; then
    echo 'Sua conta já tem acesso. Abra o diagnóstico e use F7.'
    exit 0
fi
command -v getfacl >/dev/null && command -v setfacl >/dev/null || falha 'Falta o pacote acl (getfacl e setfacl).'
command -v sudo >/dev/null || falha 'sudo indisponível. Não execute o app como administrador.'
validar_acl_m999() {
    local lista
    lista=$(getfacl -cpn -- "$no") || falha 'Não foi possível conferir as permissões.'
    if grep -Eq '^(user|group):[^:]+:|^mask:' <<<"$lista"; then
        falha 'Já existem permissões específicas neste dispositivo. Elas foram preservadas.'
    fi
}
validar_acl_m999
echo "Receptor Telink 320f:226f • HID 01 • $no"
echo 'Até retirar o receptor USB, os programas da sua conta poderão ler e escrever'
echo 'nessa interface, que também declara funções de teclado. Só prossiga se for'
echo 'o receptor do seu M999 Ultra. Não troque o dispositivo durante o procedimento.'
read -r -p 'Para autorizar, digite M999 e pressione Enter: ' confirmar
[[ $confirmar == M999 ]] || falha 'Cancelado. Nada foi alterado.'
anterior="$conexao"
sudo -v
buscar_receptor_m999
[[ $conexao == "$anterior" ]] || falha 'A conexão mudou. Nenhum acesso foi concedido.'
validar_acl_m999
sudo /usr/bin/setfacl -m "u:$EUID:rw-" -- "$no"
[[ -r $no && -w $no ]] || falha 'Não foi possível conferir o acesso. Retire e recoloque o receptor.'
echo 'Permissão aplicada. Use F7 no diagnóstico. Ao terminar, retire e recoloque o receptor para encerrar o acesso.'

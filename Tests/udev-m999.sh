#!/usr/bin/env bash
# Simula eventos no sysfs existente, sem instalar regras ou acionar os dispositivos.
set -euo pipefail
if (( EUID == 0 )); then echo 'Execute o teste sem sudo.' >&2; exit 1; fi
cd "$(dirname -- "$0")/.."
udevadm verify Linux/71-m999-ultra.rules
if ! udevadm test --help | grep -q -- '--extra-rules-dir'; then
    echo 'Este udevadm permite verificar a sintaxe, mas não testar uma regra externa.'
    exit 0
fi

# Desative os vínculos de porta apenas na simulação para testar a regra sozinha.
area=$(mktemp -d)
limpar() {
    for arquivo in "$area"/71-m999-*.rules; do
        if [[ -f $arquivo || -L $arquivo ]]; then unlink "$arquivo"; fi
    done
    rmdir "$area"
}
trap limpar EXIT
cp Linux/71-m999-ultra.rules "$area/"
ln -s /dev/null "$area/71-m999-cabo.rules"
ln -s /dev/null "$area/71-m999-receptor.rules"

identificar() {
    local interface usb
    interface=$(readlink -f "$1/device/..")
    usb=${interface%/*}
    if [[ -r $interface/bInterfaceNumber && $(<"$interface/bInterfaceNumber") == 01 &&
          -r $usb/idVendor && $(<"$usb/idVendor") == 320f && $(<"$usb/bcdDevice") == 0104 &&
          -r $usb/manufacturer && -r $usb/product ]]; then
        case "$(<"$usb/idProduct")/$(<"$usb/manufacturer")/$(<"$usb/product")" in
            '226f/Telink/2.4G Wireless Receiver') echo receptor ;;
            '22a4/EVISION/3-mode mouse') echo cabo ;;
        esac
    fi
}

shopt -s nullglob
for no in /sys/class/hidraw/hidraw*; do
    esperado=$(identificar "$no")
    for evento in add change; do
        resultado=$(SYSTEMD_LOG_LEVEL=err udevadm test --extra-rules-dir="$area" --action="$evento" "$no")
        obtido=$(sed -n 's/^[[:space:]]*M999_ULTRA=//p' <<<"$resultado")
        if [[ $obtido != "$esperado" ]]; then
            echo "$no ($evento) esperado ${esperado:-ignorado}, obtido ${obtido:-ignorado}" >&2
            exit 1
        fi
        if [[ -n $esperado ]] && ! grep -q 'CURRENT_TAGS=.*:uaccess:' <<<"$resultado"; then
            echo "$no ($evento) sem uaccess" >&2
            exit 1
        fi
    done
    echo "${no##*/} (add, change) — ${esperado:-ignorado}"
done

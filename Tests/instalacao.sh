#!/usr/bin/env bash
# Exercita os dois alvos em uma raiz temporária, sem sudo nem eventos no udev.
set -euo pipefail
(( EUID != 0 )) || { echo 'Use make test-install sem sudo.' >&2; exit 1; }
cd -- "$(dirname -- "$0")/.."
area=$(mktemp -d)
trap 'rm -rf -- "$area"' EXIT
raiz="$area/sistema de teste"
base="$raiz/usr/local"
app="$base/lib/m999"
bin="$base/bin/m999"
icone="$base/share/icons/hicolor/256x256/apps/m999-ultra.png"
desktop="$base/share/applications/m999-preview3.desktop"
regra="$base/lib/udev/rules.d/71-m999-ultra.rules"
manual="$raiz/etc/udev/rules.d/71-m999-receptor.rules"
perfil="$raiz/home/teste/.config/M999-Preview3/settings.json"
rodar() { make --no-print-directory DESTDIR="$raiz" "$1"; }
recusar() {
    if rodar "$1" >"$area/erro" 2>&1; then
        echo "O alvo $1 aceitou um conflito." >&2; exit 1
    fi
    grep -Fq -- "$2" "$area/erro" || { cat "$area/erro" >&2; exit 1; }
}

mkdir -p "${manual%/*}" "${perfil%/*}" "${bin%/*}"
echo 'vínculo independente' >"$manual"
echo 'dados do usuário' >"$perfil"
echo 'outro programa' >"$bin"
recusar install "$bin"
[[ $(<"$bin") == 'outro programa' ]]
rm "$bin"
mkdir -p "$app"
recusar uninstall "$app"
rmdir "$app"

for etapa in instalação atualização; do
    echo "Conferindo $etapa em DESTDIR"
    rodar install
    [[ $bin -ef $app/M999 && -x $bin && $("$bin" --version) == 'M999 3.0.0 • USB' ]]
    [[ -s $app/Exemplos/Movimento.mac && -d $app/Licencas ]]
    cmp LICENSE "$app/LICENSE"
    cmp Assets/app.png "$icone"
    cmp Linux/m999-preview3.desktop "$desktop"
    cmp Linux/71-m999-ultra.rules "$regra"
    grep -Fxq 'Exec=/usr/local/bin/m999' "$desktop"
    if command -v desktop-file-validate >/dev/null; then desktop-file-validate "$desktop"; fi
    [[ -z $(find "$base" -type f -perm /6022 -print -quit) ]]
done
echo '# ajuste local' >>"$regra"
recusar uninstall "$regra"
recusar install "$regra"
[[ -x $bin && $(tail -1 "$regra") == '# ajuste local' ]]
cp Linux/71-m999-ultra.rules "$regra"
rodar uninstall
rodar uninstall
for caminho in "$app" "$desktop" "$icone" "$regra" "$bin"; do
    [[ ! -e $caminho && ! -L $caminho ]]
done
[[ $(<"$manual") == 'vínculo independente' && $(<"$perfil") == 'dados do usuário' ]]
echo 'Instalação, atualização, conflitos e remoção verificados.'

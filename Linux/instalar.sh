#!/usr/bin/env bash
# Copia a versão portátil para a conta do usuário que executou este script.
set -euo pipefail
if (( EUID == 0 )); then echo 'Execute sem sudo.' >&2; exit 1; fi
src="$(cd -- "$(dirname -- "$0")" && pwd -P)"
# Manter os identificadores da Preview 3 evita duplicar o serviço e os perfis.
dest="$HOME/.local/opt/m999-preview3"
share="${XDG_DATA_HOME:-$HOME/.local/share}"
entry="$share/applications/m999-preview3.desktop"
icon="$share/icons/hicolor/256x256/apps/m999-preview3.png"
if [[ "$HOME" != /* || "$HOME" == / || "$share" != /* || "$HOME" =~ [[:cntrl:]] ]]; then
    echo 'Caminho local inválido.' >&2; exit 1
fi
if [[ -e "$dest" || -L "$dest" || -e "$entry" || -e "$icon" || -L "$entry" || -L "$icon" ]]; then
    echo 'Já existe uma instalação ou atalho M999 Preview. Consulte a seção de instalação no LEIA-ME.txt.' >&2
    exit 1
fi
[[ -x "$src/M999" && -f "$src/M999.dll" && -f "$src/m999-preview3.png" ]]
mkdir -p "$HOME/.local/opt" "$(dirname "$entry")" "$(dirname "$icon")"
mkdir "$dest"
cp -a "$src/." "$dest/"
printf '%s\n' "$dest" > "$dest/.installed-m999-preview3"
install -m 644 "$src/m999-preview3.png" "$icon"
app="$dest/M999"
escaped="$(printf '%s' "$app" | sed -e 's/\\/\\\\\\\\/g' -e 's/["$`]/\\\\&/g' -e 's/%/%%/g')"
{
    printf '%s\n' '[Desktop Entry]' 'Type=Application' 'Name=M999 Ultra Preview 5' 'Comment=Leitura USB e perfis locais do King Ultra M999'
    printf 'Exec="%s"\n' "$escaped"
    printf '%s\n' 'Icon=m999-preview3' 'Terminal=false' 'Categories=Utility;' 'X-M999-Managed=true'
} > "$entry"
echo "Instalado em $dest"
echo "Procure M999 Ultra Preview 5 no menu de aplicativos."

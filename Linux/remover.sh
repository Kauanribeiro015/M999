#!/usr/bin/env bash
# Remove apenas os arquivos que pertencem à instalação local.
set -euo pipefail
if (( EUID == 0 )); then echo 'Execute sem sudo.' >&2; exit 1; fi
dest="$HOME/.local/opt/m999-preview3"
share="${XDG_DATA_HOME:-$HOME/.local/share}"
entry="$share/applications/m999-preview3.desktop"
icon="$share/icons/hicolor/256x256/apps/m999-preview3.png"
auto="${XDG_CONFIG_HOME:-$HOME/.config}/autostart/m999-preview3.desktop"
if [[ "$HOME" != /* || "$HOME" == / || ! -d "$dest" || -L "$dest" || ! -f "$dest/.installed-m999-preview3" ]] || ! grep -Fqx "$dest" "$dest/.installed-m999-preview3"; then
    echo 'Nenhuma instalação local identificada.' >&2; exit 1
fi
if [[ -f "$entry" ]] && grep -Fqx 'X-M999-Managed=true' "$entry"; then rm -f -- "$entry"; fi
if [[ -f "$auto" ]] && grep -Fqx 'X-M999-Managed=true' "$auto" && grep -Fq '/.local/opt/m999-preview3/M999' "$auto"; then rm -f -- "$auto"; fi
if [[ -f "$icon" ]] && cmp -s "$icon" "$dest/m999-preview3.png"; then rm -f -- "$icon"; fi
rm -rf -- "$dest"
echo 'Instalação local removida. Perfis e macros foram preservados.'

#!/usr/bin/env bash
# Gera um pacote portátil em uma pasta de saída nova, sem instalar.
set -euo pipefail
cd "$(dirname "$0")/.."
nome="M999-3.0.2-Linux-x64"
mkdir -p Pacotes
area="$(mktemp -d "$PWD/Pacotes/publicacao-XXXXXX")"
dest="$area/$nome"
dotnet publish M999.csproj -c Release -r linux-x64 --self-contained true -o "$dest" -p:DebugType=None -p:DebugSymbols=false
cp -a Licencas LEIA-ME.txt Linux/instalar.sh Linux/remover.sh Linux/permitir-receptor.sh Linux/71-m999-receptor.rules.in "$dest/"
cp Assets/app.png "$dest/m999-preview3.png"
chmod 755 "$dest"/{instalar.sh,remover.sh,permitir-receptor.sh,M999,createdump}
tar -C "$area" --owner=0 --group=0 --numeric-owner -cf - "$nome" | gzip -4 > "$area/$nome.tar.gz"
(cd "$area" && sha256sum "$nome.tar.gz" > "$nome.tar.gz.sha256")
echo "Pacote criado em $area/$nome.tar.gz"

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
        echo "O alvo $1 teve sucesso inesperado." >&2; exit 1
    fi
    grep -Fq -- "$2" "$area/erro" || { cat "$area/erro" >&2; exit 1; }
}
conferir_remocao() {
    local caminho
    for caminho in "$app" "$desktop" "$icone" "$regra" "$bin"; do
        [[ ! -e $caminho && ! -L $caminho ]]
    done
}

# Execute os comandos reais e force o erro depois de escrever no destino.
# A segunda falha opcional bloqueia a volta do aplicativo anterior.
mkdir "$area/falhas"
cat >"$area/falhas/injetar" <<'SH'
#!/usr/bin/env bash
set -eu
export PATH="$PATH_NORMAL"
comando=${0##*/}
if [[ $comando == mv && ${!#} == "$BLOQUEAR_VOLTA" && ${*: -2:1} == */anterior ]]; then
    exit 1
fi
"$comando" "$@"
if [[ $comando != mv && ${!#} == "$FALHAR_EM" ]]; then
    echo "Falha injetada em $FALHAR_EM" >&2
    exit 1
fi
SH
chmod +x "$area/falhas/injetar"
for comando in install ln mv; do ln -s injetar "$area/falhas/$comando"; done
falhar_em() {
    echo "Interrompendo a instalação em ${1##*/}"
    PATH_NORMAL="$PATH" PATH="$area/falhas:$PATH" FALHAR_EM="$1" BLOQUEAR_VOLTA="${2-}" \
        recusar install "Falha injetada em $1"
    if [[ -z ${2-} ]]; then
        grep -Fq 'Estado anterior restaurado' "$area/erro"
        [[ -z $(find "$base/lib" -maxdepth 1 -name '.m999.*' -print -quit) ]]
    fi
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

falhar_em "$regra"
conferir_remocao
for etapa in instalação atualização; do
    echo "Conferindo $etapa em DESTDIR"
    rodar install
    [[ $bin -ef $app/M999 && -x $bin && $("$bin" --version) == 'M999 3.0.2 • USB' ]]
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

# Diferencie os arquivos da versão antiga dos que serão instalados.
echo 'anterior' >"$app/versao-teste"
for alvo in "$desktop" "$icone" "$regra"; do
    echo "Anterior ${alvo##*/}" >"$alvo"
    cp "$alvo" "$app/.make-install/"
done
for ponto in "$bin" "$icone" "$regra"; do
    falhar_em "$ponto"
    [[ $bin -ef $app/M999 && $(<"$app/versao-teste") == anterior ]]
    for alvo in "$desktop" "$icone" "$regra"; do
        grep -Fxq "Anterior ${alvo##*/}" "$alvo"
        cmp "$alvo" "$app/.make-install/${alvo##*/}"
    done
done

# Se faltava um componente, desfazer o reparo também deve removê-lo.
rm "$icone" "$bin"
falhar_em "$regra"
[[ ! -e $icone && ! -L $bin && ! -e $bin && -x $app/M999 ]]
falhar_em "$regra" "$app"
anteriores=("$base/lib"/.m999.*/anterior)
salvo=${anteriores[0]}
[[ ${#anteriores[@]} == 1 && -x $salvo/M999 && $(<"$salvo/versao-teste") == anterior ]]
grep -Fq "preservados em ${salvo%/*}" "$area/erro"
mv -T -- "$salvo" "$app"
rodar uninstall
rodar uninstall
conferir_remocao
[[ $(<"$manual") == 'vínculo independente' && $(<"$perfil") == 'dados do usuário' ]]
echo 'Instalação, atualização, recuperação, conflitos e remoção verificados.'

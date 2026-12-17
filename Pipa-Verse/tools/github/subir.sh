#!/bin/bash
# 28/11/2026 — sobe para https://github.com/Pipa-Verso/Pipa-Verso SÓ o que o jogo usa e os assets do Blender que importam.
# Eduardo 28/11: "Tu só vai colocar no github o que usamos no jogo e os assets do blender que são importantes, o que usamos uma vez só e
# nunca mais vamos usar não precisa" / "as engenharias reversas não entram no git" / arquivos > 100 MB: "Partir em pedaços".
# ENTRA (caminhos a partir de D:\Pipa Verse): Pipa-Verse/PipaVerse-Unity63/{Assets,Packages,ProjectSettings} (o jogo) e os assets do
#   Blender/fonte: Animacoes, cenarios, Avatar, Roupas, Npcs, Novos NPCs, Elementos Cenario, Elementos Lojas, Texturas gratuitas,
#   Texturas Drive, Objetos dos npcs, Digo 3D Original, Cenario_LowPoly, Audios do digo; ferramentas de sempre: tools/web (build) e
#   tools/animacao/*.py (biomecanica/colisao, obrigatórios em toda animação).
# FORA: compilações, Library/Temp, tudo de uso único (tools/agentes_*, pedidos_*, production, Backups), dentro das pastas que entram
#   backups/cópias "antes"/recuperados/tentativas/.blend1/APROVAR_/logs, e a ENGENHARIA REVERSA bruta achada dentro delas (busca 28/11 na
#   lista inteira por gta|pes|nba|2k14|3on3|genies|WardrobeGear|cache|ripper|extraído|0x…): pacote oficial Genies (Packages/com.genies…,
#   Assets/Genies), cache bruto do Genies (Scripts/cache, Scripts/Demo/cache), poses extraídas do PES (Resources/FutebolPES) e
#   tools/animacao/fila_gta4.py, diag_pes*.py. O que o jogo usa e nasceu de engenharia reversa SOBE (Eduardo 28/11: "Sobe (é do jogo)"):
#   AvatarProprio, AvataresOffline, Scripts/GTA4, Scripts/FutebolPES, Resources/GTA4 (configs nossas) e os .blend no esqueleto do Genies.
# Arquivo > 100 MB (o GitHub recusa): sobe em pedaços de 95 MB "<arquivo>.parteNNN"; JUNTAR_ARQUIVOS_GRANDES.bat (na raiz do repositório)
#   junta de volta e confere o md5 (lista em ARQUIVOS_GRANDES_PARTES.txt).
# Repositório próprio FORA do projeto (D:/PipaVerso_github.git, work-tree D:/Pipa Verse): não toca no git do Pipa-Verse.
# Envio em blocos de ~1,5 GB (limite do GitHub: 2 GB por push), retomável: o que já está no índice não se repete.
set -o pipefail
RAIZ="D:/Pipa Verse"; GD="D:/PipaVerso_github.git"; URL="https://github.com/Pipa-Verso/Pipa-Verso.git"; AQUI="$RAIZ/Pipa-Verse/tools/github"
export GIT_DIR="$GD" GIT_WORK_TREE="$RAIZ"
git config core.bigFileThreshold 1m; git config core.compression 1; git config pack.window 0; git config http.postBuffer 1048576000
G() { git -c credential.helper= -c "credential.helper=!gh auth git-credential" "$@"; }
cd "$RAIZ"
L="$GD/lista.txt"
if [ ! -s "$L" ]; then
  echo "$(date +%T) listando…"
  find Pipa-Verse/PipaVerse-Unity63/Assets Pipa-Verse/PipaVerse-Unity63/Packages Pipa-Verse/PipaVerse-Unity63/ProjectSettings \
       Pipa-Verse/Animacoes Pipa-Verse/cenarios Pipa-Verse/Avatar Pipa-Verse/Roupas Pipa-Verse/Npcs "Pipa-Verse/Novos NPCs" \
       "Pipa-Verse/Elementos Cenario" "Pipa-Verse/Elementos Lojas" "Pipa-Verse/Texturas gratuitas" "Pipa-Verse/Texturas Drive" \
       "Pipa-Verse/Objetos dos npcs" "Pipa-Verse/Digo 3D Original" Pipa-Verse/Cenario_LowPoly "Pipa-Verse/Audios do digo" Pipa-Verse/tools/web \
       -type f -printf "%s\t%p\n" 2>/dev/null > "$L.tmp"
  find Pipa-Verse/tools/animacao -maxdepth 1 -type f -name "*.py" -printf "%s\t%p\n" >> "$L.tmp"
  R='(?i)(backup|_bak|bak_|[/_ -]antes|_old|c[oó]pia|recuperad|tentativa|__pycache__|\.blend[0-9]+$|APROVAR_|/_?Recovery/|\.log$|\t(.*/)?(\.env[^/]*|[^/]*\.(pem|key|pfx|p12))$)'
  # engenharia reversa = dado bruto extraído / pacote oficial que não usamos (Eduardo 28/11: o que o jogo usa sobe, "é do jogo")
  RE='\tPipa-Verse/PipaVerse-Unity63/(Packages/com\.genies\.avatar-sdk\.client(/|\.meta$)|Assets/Genies(/|\.meta$)|Assets/PipaVerse/Scripts/(Demo/)?cache(/|\.meta$)|Assets/PipaVerse/Resources/FutebolPES(/|\.meta$))|\tPipa-Verse/tools/animacao/(fila_gta4|diag_pes[^/]*)\.py$'
  grep -P "$RE" "$L.tmp" > "$GD/fora_re.txt"; grep -v -P "$RE" "$L.tmp" > "$L.tmp2"; mv "$L.tmp2" "$L.tmp"
  grep -v -P "$R" "$L.tmp" | LC_ALL=C sort -t$'\t' -k2 > "$L"; grep -P "$R" "$L.tmp" > "$GD/fora_lixo.txt"; rm -f "$L.tmp"
fi
LIM=104857600; PARTE=99614720   # 100 MB (limite do GitHub) / pedaços de 95 MB
echo "$(date +%T) lista: $(wc -l < "$L") arquivos, $(awk -F'\t' '{s+=$1} END {printf "%.1f GB", s/1073741824}' "$L") | em pedaços (>100 MB): $(awk -F'\t' -v l=$LIM '$1>l' "$L" | wc -l) | fora (backups/antes/…): $(wc -l < "$GD/fora_lixo.txt") | fora (engenharia reversa bruta): $(wc -l < "$GD/fora_re.txt")"
# o que falta: arquivo normal = caminho no índice; grande = caminho.parte000 no índice
G ls-files -z | tr '\0' '\n' > "$GD/ja.txt"
awk -F'\t' -v l=$LIM -v P=$PARTE 'NR==FNR {ja[$0]=1; next} { k = ($1>l) ? sprintf("%s.parte%03d", $2, int(($1+P-1)/P)-1) : $2; if (!(k in ja)) print }' "$GD/ja.txt" "$L" > "$GD/falta.txt"
echo "$(date +%T) já no repositório: $(wc -l < "$GD/ja.txt") | faltam: $(wc -l < "$GD/falta.txt") arquivos, $(awk -F'\t' '{s+=$1} END {printf "%.1f GB", s/1073741824}' "$GD/falta.txt")"
awk -F'\t' -v lim=1610612736 'BEGIN{b=1;s=0} { if (s+$1 > lim && s > 0) { b++; s=0 } s+=$1; print b"\t"$1"\t"$2 }' "$GD/falta.txt" > "$GD/blocos.txt"
NB=$(tail -1 "$GD/blocos.txt" | cut -f1); [ -s "$GD/blocos.txt" ] || NB=0
empurra() {   # $1 = rótulo do commit
  local T C PAI; T=$(G write-tree) || return 1; PAI=$(G rev-parse -q --verify refs/heads/main)
  C=$(echo "Pipa Verse — $1" | G commit-tree "$T" ${PAI:+-p $PAI}) || return 1; G update-ref refs/heads/main "$C"
  for t in 1 2 3 4 5; do G push -q "$URL" refs/heads/main:refs/heads/main 2>"$GD/push_erro.txt" && return 0; echo "$(date +%T) $1: push falhou (tentativa $t): $(tail -2 "$GD/push_erro.txt" | tr '\n' ' ')"; sleep 60; done
  return 1
}
for b in $(seq 1 $NB); do
  [ -e "$AQUI/.PARAR" ] && { echo "$(date +%T) PARADO a pedido antes do bloco $b"; exit 0; }
  awk -F'\t' -v b=$b -v l=$LIM '$1==b && $2<=l {print $3}' "$GD/blocos.txt" > "$GD/bloco.txt"
  if [ -s "$GD/bloco.txt" ]; then
    paste -d'\t' <(G hash-object -w --no-filters --stdin-paths < "$GD/bloco.txt") "$GD/bloco.txt" | awk -F'\t' '{printf "100644 %s\t%s\0", $1, $2}' | G update-index -z --add --index-info || { echo "BLOCO $b FALHOU (hash/índice)"; exit 1; }
  fi
  # 28/11 19:46: Reelo_City.blend (3,55 GB) num push só passou dos 2 GB do GitHub ("remote end hung up") -> com arquivo grande no bloco,
  # o resto do bloco sobe antes, e os pedaços sobem em grupos de 10 (~950 MB), um push por grupo
  awk -F'\t' -v b=$b -v l=$LIM '$1==b && $2>l {print $3}' "$GD/blocos.txt" > "$GD/grandes_bloco.txt"
  if [ -s "$GD/grandes_bloco.txt" ] && ! G diff --cached --quiet refs/heads/main; then empurra "envio $b/$NB (arquivos menores)" || { echo "BLOCO $b NÃO SUBIU — parado"; exit 1; }; fi
  while IFS= read -r f; do
    split -b $PARTE -d -a 3 --filter='git hash-object -w --no-filters --stdin' "$f" x | awk -v p="$f" '{printf "100644 %s\t%s.parte%03d\n", $1, p, NR-1}' > "$GD/pedacos.txt" || { echo "BLOCO $b FALHOU (pedaços de $f)"; exit 1; }
    np=$(wc -l < "$GD/pedacos.txt")
    for ((i=0; i<np; i+=10)); do
      sed -n "$((i+1)),$((i+10))p" "$GD/pedacos.txt" | tr '\n' '\0' | G update-index -z --add --index-info || { echo "BLOCO $b FALHOU (índice de $f)"; exit 1; }
      empurra "envio $b/$NB: $(basename "$f") pedaços $i-$((i+9 < np-1 ? i+9 : np-1)) de $np" || { echo "BLOCO $b NÃO SUBIU ($f pedaços $i…) — parado"; exit 1; }
    done
    printf "%s\t%s\t%s\n" "$f" "$np" "$(md5sum "$f" | cut -c1-32)" >> "$GD/partes.txt"
  done < "$GD/grandes_bloco.txt"
  if ! G diff --cached --quiet refs/heads/main; then empurra "envio $b/$NB" || { echo "BLOCO $b NÃO SUBIU — parado"; exit 1; }; fi
  echo "$(date +%T) bloco $b/$NB no GitHub"
done
# lista dos arquivos em pedaços + os scripts que juntam (na raiz do repositório)
if [ -s "$GD/partes.txt" ]; then
  sort -u -t$'\t' -k1,1 "$GD/partes.txt" > "$GD/partes_ord.txt"
  for par in "ARQUIVOS_GRANDES_PARTES.txt:$GD/partes_ord.txt" "JUNTAR_ARQUIVOS_GRANDES.bat:$AQUI/JUNTAR_ARQUIVOS_GRANDES.bat" "juntar_arquivos_grandes.ps1:$AQUI/juntar_arquivos_grandes.ps1"; do
    printf "100644 %s\t%s\0" "$(G hash-object -w --no-filters "${par#*:}")" "${par%%:*}"
  done | G update-index -z --add --index-info
  G diff --cached --quiet refs/heads/main || empurra "lista dos arquivos em pedaços e o script que junta" || { echo "FINAL NÃO SUBIU"; exit 1; }
fi
echo "$(date +%T) FIM: $(G ls-files | wc -l) arquivos no repositório; main $(G rev-parse --short refs/heads/main)"

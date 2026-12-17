#!/bin/bash
# P09_DEVOLVER_CACHORRO (coordenador 25/11 23:5x): SEM Play, ≤ 4 min. Rodar SÓ quando o coordenador chamar, com a trava pega à mão
# (mkdir tools/.trava_unity + dono.txt "P09 — devolver Cachorro.cs — hora"; e tools/.trava_codigo). Nenhum laço: sem a trava, sai.
#  1. Demo/Cachorro.cs volta à versão aprovada (com a D, sem a S2 reprovada) a partir de antes/Cachorro_D_2026-11-25_1945.cs (fd8ff924);
#  2. confere com git diff contra o commit da D (95e3c4… ou o HEAD que tinha fd8ff924) que só ficou a D;
#  3. abre o editor só para a compilação real (0 error CS), fecha;  4. QualitySettings depois de fechar; commit por caminho; solta.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_devolver"; mkdir -p "$E"; LOG="$W/medidas/devolver_cachorro.log"
F="$REPO/$A/Scripts/Demo/Cachorro.cs"; COPIA="$W/antes/Cachorro_D_2026-11-25_1945.cs"
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null && grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "travas não estão com o P09 — nada feito"; exit 1; }
T0=$(date +%s); log "trava pega (devolver Cachorro.cs); antes: $(md5f "$F")"
if tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi unity.exe; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
[ "$(md5f "$COPIA")" = "fd8ff92486ef8c3bd8f151f189d30f1f" ] || { log "ABORTA: a cópia datada não é a versão com a D"; soltar; exit 1; }
cp "$COPIA" "$F"; rm -f "$W/s_aplicado.json"; log "devolvido: $(md5f "$F")"
# git diff: o commit que tinha a D (fd8ff924) é o de 15:59 (o P09 aplicou a D sem a S); o arquivo de agora tem de ser IGUAL a ele
C_D=$(cd "$REPO"; for h in $(git log --format=%h -- "$A/Scripts/Demo/Cachorro.cs" | head -15); do [ "$(git show "$h:$A/Scripts/Demo/Cachorro.cs" | md5sum | cut -c1-32)" = "$(md5f "$F")" ] && { echo "$h"; break; }; done)
log "git diff contra o commit com a D (${C_D:-não achado}): $(cd "$REPO"; [ -n "$C_D" ] && git diff --stat "$C_D" -- "$A/Scripts/Demo/Cachorro.cs" | tail -1 || echo '—') (vazio = igual)"
log "diff contra o HEAD (o que sai): $(cd "$REPO"; git diff --stat HEAD -- "$A/Scripts/Demo/Cachorro.cs" | tail -1)"
reiniciar || { fechar_editor; qs; soltar; exit 1; }
compilar; ok=$?
fechar_editor; qs; soltar
log "compilação real: $([ $ok = 0 ] && echo '0 error CS' || echo 'COM ERRO'); QualitySettings $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
( cd "$REPO"; Pp="tools/pedidos_2026-11-23/p09_animais_flutuando"; L=("$A/Scripts/Demo/Cachorro.cs" "$Pp/medidas/devolver_cachorro.log" "$Pp/devolver_cachorro.sh" "$Pp/estado_devolver")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "fix(p09): Demo/Cachorro.cs volta à versão aprovada com a D (sai a S2 reprovada que o desfazer do Play 10 deixou); compilação real

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )

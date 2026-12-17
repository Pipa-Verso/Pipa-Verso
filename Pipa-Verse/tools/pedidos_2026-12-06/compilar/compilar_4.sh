#!/bin/bash
# 06/12/2026 — 4ª compilação: chão (8bd9db477) + postes (3b10aea96) + calçadas do Centro + névoa mais forte (200/650 -> 90/450).
# Passos: espera a trava e nenhum Unity; pega a trava; névoa na cena (texto, 2 linhas); abre o Unity63; regera setores
# (o12f_gerar_cidade); fecha; solta a trava; build_limpa (sincroniza, WebOtimizar.Windows, confere, smoke).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-06/compilar"; P="$R/tools/pedidos_2026-12-04/build_perfeita"
CENA="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
echo "$(date '+%d/%m %T') === 4ª compilação ==="
for i in $(seq 1 720); do [ -d tools/.trava_unity ] || ! true; if [ ! -d tools/.trava_unity ] && ! tasklist | grep -qi "^Unity.exe"; then break; fi; sleep 10; done
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava ocupada"; echo "TUDO FIM"; exit 1; }
echo "compilar 4 06/12 $(date +%T)" > tools/.trava_unity/dono.txt
solta() { mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)"; }
cp -p "$CENA" "$C/ReeloCity_antes_nevoa.unity"
python - "$CENA" <<'PY'
import sys; p=sys.argv[1]; b=open(p,'rb').read(); h=b[:6000]
a=h.replace(b"m_LinearFogStart: 200\n",b"m_LinearFogStart: 90\n",1).replace(b"m_LinearFogEnd: 650\n",b"m_LinearFogEnd: 450\n",1)
assert a.count(b"m_LinearFogStart: 90\n")==1 and a.count(b"m_LinearFogEnd: 450\n")==1, "névoa não casou"
open(p,'wb').write(a+b[6000:]); print("névoa 90/450 aplicada")
PY
[ $? -eq 0 ] || { solta; echo "TUDO FIM"; exit 1; }
head -40 "$CENA" | grep -a "LinearFog"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$(cygpath -w "$R/PipaVerse-Unity63")" -logFile "$(cygpath -w "$C/editor_regerar.log")" &
EP=$!; echo "editor aberto (PID bash $EP)"
for i in $(seq 1 90); do sleep 20; bash tools/rs.sh tools/ue/rs/ping.cs 30 2>&1 | grep -q "ok False" && { echo "$(date +%T) editor pronto"; break; }; done
echo "$(date +%T) regerando setores"; bash tools/rs.sh tools/ue/rs/o12f_gerar_cidade.cs 3000 > "$C/regerar.txt" 2>&1; echo "regeração saiu $?"; tail -5 "$C/regerar.txt"
grep -a -c "error CS" "$C/editor_regerar.log" | sed 's/^/erros CS no editor: /'
bash tools/rs.sh tools/ue/rs/sair_editor_tardio.cs 60
for i in $(seq 1 60); do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
tasklist | grep -qi "^Unity.exe" && { echo "editor não fechou — encerrando o meu"; taskkill //F //IM Unity.exe; sleep 10; }
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings 2>/dev/null; git -C "$R" status --short PipaVerse-Unity63/ProjectSettings
solta; echo "trava solta"
W="D:/Pipa Verse/PipaVerse-Web/Build"
[ -d "$W/Windows" ] && mv "$W/Windows" "$W/Windows_antes_4a_$(date +%H%M)"
python "$R/tools/agentes_2026-11-12/build_o12/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
echo "$(date +%T) TUDO FIM"

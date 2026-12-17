#!/bin/bash
# 06/12/2026 15h — 4ª compilação refeita (a das 13:20 tinha caminho do relay duplicado: não regerou nem refez a lista).
# Molde: esperar_e_compilar.sh de 04/12. Névoa 90/450 já aplicada na cena às 13:20 (cópia antes em ReeloCity_antes_nevoa.unity).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-06/compilar"; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
solta() { [ -d tools/.trava_unity ] && mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)"; }
para() { echo "PARADO: $1"; solta; echo "$(date +%T) TUDO FIM"; exit 1; }
echo "$(date '+%d/%m %T') === 4ª compilação (refeita) ==="
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
tasklist | grep -q "^Unity.exe" && { echo "PARADO: há Unity aberto"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava ocupada"; echo "TUDO FIM"; exit 1; }
echo "compilar 5 06/12 $(date +%T)" > tools/.trava_unity/dono.txt
head -40 PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity | grep -a -q "m_LinearFogStart: 90" || para "névoa não está na cena"
powershell -NoProfile "Start-Process '$U' -ArgumentList '-projectPath','\"$R/PipaVerse-Unity63\"'"
ok=""; for i in $(seq 1 80); do sleep 15; r=$(timeout 60 bash tools/rs.sh so_play.cs 30 2>&1); echo "$r" | grep -q "compilando=False" && { ok=1; break; }; done
[ -n "$ok" ] || para "o editor não ficou pronto em 20 min"
echo "$(date +%T) editor pronto: $(echo "$r" | grep -o 'play=[A-Za-z]*' | head -1)"
echo "$r" | grep -q "play=True" && para "editor em Play"
ERR=$(grep -a -c "error CS" "$ELOG" 2>/dev/null); echo "erros CS no Editor.log: $ERR"
[ "${ERR:-0}" = 0 ] || { grep -a "error CS" "$ELOG" | head -5; para "FALHOU: erro de compilação"; }
echo "$(date +%T) regerando a cidade (o12f)"
timeout 3300 bash tools/rs.sh o12f_gerar_cidade.cs 3200 > "$C/regerar5.txt" 2>&1
grep -q '"success":true\|	true	' "$C/regerar5.txt" || { tail -c 1500 "$C/regerar5.txt"; para "FALHOU: regeração"; }
echo "$(date +%T) regeração: $(grep -o '"result":"[^"]\{0,300\}' "$C/regerar5.txt" | head -1)"
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt
DEP=$(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*"); echo "$(date +%T) $DEP"
N=$(echo "$DEP" | tr -dc 0-9); [ -n "$N" ] && [ "$N" -gt 0 ] || para "FALHOU: web_medir não deu a lista"
python tools/web/unir_dependencias.py
grep -c "RedeEletrica/I06/" tools/web/dependencias.txt | sed 's/^/vãos novos dos postes na lista: /'
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
tasklist | grep -q "^Unity.exe" && para "o editor não fechou (cena suja?)"
git checkout -- PipaVerse-Unity63/ProjectSettings 2>/dev/null
solta; echo "trava solta"
W="D:/Pipa Verse/PipaVerse-Web/Build"
[ -d "$W/Windows" ] && mv "$W/Windows" "$W/Windows_parcial_$(date +%H%M)"
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
ls "D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Cenario/RedeEletrica/I06" 2>/dev/null | wc -l | sed 's/^/arquivos I06 na cópia: /'
echo "$(date +%T) TUDO FIM"

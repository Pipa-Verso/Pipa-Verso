#!/bin/bash
# P05_LN (25/11): prende no isolador as 3 pontas da Laje Nova que passavam de 5 cm (Fios_LN_033_040: 18,8 cm no LN_033 e 14,8 cm no LN_040;
# Fios_LN_025_026: 7,5 cm no LN_025) com a MESMA operação DEF do remendo, SÓ nas cenas que têm esses cabos (Perto_0_5, Perto_-3_5,
# Medio_0_2, Medio_-2_2 — nada de gerar a cidade) e na fonte; depois acerta a marca (senão o Play volta a carregar a cidade inteira),
# refaz o censo dessas pontas pelo disco (antes × depois) e tira a foto de perto do isolador do PosteEnergia_LN_033 no Play.
# Quem chama já tem a trava ("P05 — LN — hora"). Para no 1º erro. Cópias datadas fora de Assets em antes/ln_<hora>/.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; U="$R/PipaVerse-Unity63/Assets/PipaVerse"
F="$U/Cenas/ReeloCity.unity"; SET="$U/Gerado/Cidade/Setores"
cd "$T"
livre() { powershell -NoProfile -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1KB)"; }
rs() { timeout $(( ${2:-60} + 60 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
rsa() { timeout $(( ${3:-900} + 60 )) bash "$RS/o12l_rs.sh" "$1" "$2" "${3:-900}" 2>&1 | grep -o '"result":"[^\]*\|"error[^,]*' | head -2; }
guarda() { l=$(livre); echo "  livre ${l} MB"; if [ "$l" -lt 4096 ]; then echo "GUARDA: livre < 4 GB → descarta sem gravar"; rs p05_descartar.cs 120; exit 3; fi; }
case "$(cat "$T/.trava_unity/dono.txt" 2>/dev/null)" in P05*) ;; *) echo "a trava não é do P05"; exit 3;; esac
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
l=$(livre); echo "livre ${l} MB"; [ "$l" -lt 12288 ] && { echo "menos de 12 GB livres (abrir a fonte come ~10 GB; guarda de 4 GB na gravação): não começo"; exit 3; }
cd "$P" && python ln_censo.py "ANTES $(date '+%d/%m %H:%M')" && cd "$T"
H=$(date +%Y%m%d_%H%M); B="$P/antes/ln_$H"; mkdir -p "$B"
for c in Perto_0_5 Perto_-3_5 Medio_0_2 Medio_-2_2; do cp -p "$SET/$c.unity" "$B/"; done; cp -p "$F" "$B/ReeloCity_fonte.unity"
echo "cópias em $B: $(ls "$B" | wc -l) arquivos"
# editor recém-aberto
powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
powershell -NoProfile -c "Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
sleep 30; for i in $(seq 1 60); do rs so_play.cs 20 | grep -q "play=False compilando=False" && break; sleep 8; done; echo "editor pronto $(date +%T)"
# setores (só as 4 cenas)
echo "setores medir: $(rsa p05_patch_ln.cs 'medir 1' 600)"; guarda
echo "setores aplicar: $(rsa p05_patch_ln.cs '1' 600)"; guarda
grep -q "DEF [1-9]" "$P/patch_ln_lote1_aplicar.txt" || { echo "o remendo não deformou nenhum cabo: paro"; cat "$P/patch_ln_lote1_aplicar.txt"; exit 6; }
# fonte
echo "abrir: $(rs p05_abrir.cs 900)"; guarda
echo "fonte medir: $(rsa p05_aplicar6.cs medir)"; guarda
echo "fonte aplicar: $(rsa p05_aplicar6.cs aplicar)"; guarda
echo "gravar: $(rs p05_gravar.cs 600)"; echo "md5 fonte $(md5sum "$B/ReeloCity_fonte.unity" | cut -c1-8) → $(md5sum "$F" | cut -c1-8)"
echo "voltar à Abertura: $(rs p05_abrir_abertura.cs 300)"
# conferências pelo disco
cd "$P" && python ln_censo.py "DEPOIS $(date '+%d/%m %H:%M')" && python conferir_fonte.py | tail -2
# marca: a fonte de antes desta rodada era a da marca; fonte = setores conferido acima
python p05_marca.py aplicar "$B/ReeloCity_fonte.unity" | tail -3
cd "$T" && E1=$(rs p05_estado_cidade.cs 30); echo "estado: $E1"
echo "$E1" | grep -q "em pedaços" && echo "$E1" | grep -q "derivados em dia" || { echo "a marca NÃO deixou os derivados em dia: paro antes do Play"; exit 7; }
# foto de perto do isolador do LN_033 no Play (o roteiro reabre o editor e aplica as guardas de 25/11)
# 1 nova tentativa só se a guarda cortar; cortou 2 vezes = foto "não fotografado por memória" (item fecha pela medida no disco)
for tent in 1 2; do G0=$(grep -c GUARDA "$P/medidas/guarda.log" 2>/dev/null || echo 0)
  PRE=ln FOTOS_CS=p05_fotos_ln.cs bash "$P/p05_play_postes.sh"
  G1=$(grep -c GUARDA "$P/medidas/guarda.log" 2>/dev/null || echo 0); [ "$G1" -gt "$G0" ] || break
  echo "guarda cortou o Play (tentativa $tent)"; [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: sem nova tentativa"; break; }
done
powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "== fim P05_LN $(date +%T)"

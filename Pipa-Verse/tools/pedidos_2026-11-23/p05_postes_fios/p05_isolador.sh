#!/bin/bash
# P05_VILA_ISOLADOR (25/11): leva à CRUZETA as 83 pontas de fio da rede da Vila que terminam no tronco liso (54 cabos), com a mesma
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
cd "$P" && python iso_censo.py "ANTES $(date '+%d/%m %H:%M')" && cd "$T"
H=$(date +%Y%m%d_%H%M); B="$P/antes/iso_$H"; mkdir -p "$B"
for c in $(sed "s/^LOTE [0-9]*: //" "$P/patch_cenas_isolador.txt"); do cp -p "$SET/$c.unity" "$B/"; done; cp -p "$F" "$B/ReeloCity_fonte.unity"
echo "cópias em $B: $(ls "$B" | wc -l) arquivos"
# editor recém-aberto (USAR_ABERTO=1: usa o editor deste projeto que já está abrindo — nunca 2 editores no mesmo projeto)
if [ -z "$USAR_ABERTO" ]; then
powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
powershell -NoProfile -c "Get-Process VBCSCompiler -EA SilentlyContinue | Stop-Process -Force"   # 26/11 03:35: compilador ocioso fora antes de abrir
powershell -NoProfile -c "Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
fi
sleep 30; for i in $(seq 1 60); do rs so_play.cs 20 | grep -q "play=False compilando=False" && break; sleep 8; done; echo "editor pronto $(date +%T)"
powershell -NoProfile -c "Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ?{ \$_.CommandLine -like '*AssetImportWorker*' } | %{ Stop-Process -Id \$_.ProcessId -Force }"; echo "AssetImportWorker fechados (memória: 2 × 1,7 GB ociosos)"
# setores (só as 4 cenas)
for L in $(grep -o "^LOTE [0-9]*" "$P/patch_cenas_isolador.txt" | cut -d' ' -f2); do
  echo "setores lote $L medir: $(rsa p05_patch_isolador.cs "medir $L" 900)"; guarda
  echo "setores lote $L aplicar: $(rsa p05_patch_isolador.cs "$L" 900)"; guarda
done
# fonte
echo "abrir: $(rs p05_abrir.cs 900)"; guarda
echo "fonte medir: $(rsa p05_aplicar7.cs medir)"; guarda
echo "fonte aplicar: $(rsa p05_aplicar7.cs aplicar)"; guarda
echo "gravar: $(rs p05_gravar.cs 600)"; echo "md5 fonte $(md5sum "$B/ReeloCity_fonte.unity" | cut -c1-8) → $(md5sum "$F" | cut -c1-8)"
echo "voltar à Abertura: $(rs p05_abrir_abertura.cs 300)"
# conferências pelo disco
cd "$P" && python atualizar_mapa.py >/dev/null && python iso_censo.py "DEPOIS $(date '+%d/%m %H:%M')" && python conferir_fonte.py | tail -2; python iso_fonte_setor.py
# marca: a fonte de antes desta rodada era a da marca; fonte = setores conferido acima
python iso_marca.py "$B/ReeloCity_fonte.unity"
cd "$T" && E1=$(rs p05_estado_cidade.cs 30); echo "estado: $E1"
echo "$E1" | grep -q "em pedaços" && echo "$E1" | grep -q "derivados em dia" || { echo "a marca NÃO deixou os derivados em dia: paro antes do Play"; powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"; exit 7; }   # 26/11 03:50: fecha o editor antes de sair
# fotos de perto: linha P05_VILA_JOGADOR (mesmo roteiro de fotos, com estes postes)
powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "== fim P05_VILA_ISOLADOR $(date +%T)"

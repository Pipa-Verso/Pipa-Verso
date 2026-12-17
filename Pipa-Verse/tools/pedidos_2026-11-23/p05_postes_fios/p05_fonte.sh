#!/bin/bash
# P05_FONTE (24/11): grava na cena FONTE ReeloCity.unity a mesma correção já aplicada nas cenas de setor (remendo d19df38e8),
# reaproveitando as malhas _P05I do remendo (malhas_P05I.txt). NÃO gera setores. Precisa da trava na mão (dono "P05_FONTE …").
# Guarda: se a memória LIVRE do PC cair abaixo de 4 GB em qualquer passo, descarta (abre a Abertura sem salvar) e para.
# À prova de queda: se a fonte já tem o md5 "depois" anotado em fonte_md5.txt, não faz nada (já gravada).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; F="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
cd "$T"
rs() { timeout $(( ${2:-60} + 60 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
rsa() { timeout $(( ${3:-900} + 60 )) bash "$RS/o12l_rs.sh" "$1" "$2" "${3:-900}" 2>&1 | grep -o '"result":"[^\]*\|"error[^,]*' | head -2; }
livre() { powershell -NoProfile -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1KB)"; }
guarda() { l=$(livre); echo "  livre ${l} MB"; if [ "$l" -lt 4096 ]; then echo "GUARDA: livre ${l} MB < 4096 → descarta sem gravar"; rs p05_descartar.cs 120; exit 3; fi; }
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe: não começo"; exit 3; }
ANTES=$(md5sum "$F" | cut -c1-32)
if [ -f "$P/fonte_md5.txt" ] && grep -q "depois $ANTES" "$P/fonte_md5.txt"; then echo "fonte já gravada pelo P05_FONTE ($ANTES): nada a fazer"; exit 0; fi
H=$(date +%Y%m%d_%H%M); mkdir -p "$P/antes"; cp -p "$F" "$P/antes/ReeloCity_fonte_${H}.unity"; echo "antes $ANTES $(date +%T)" >> "$P/fonte_md5.txt"
cmp "$F" "$P/antes/ReeloCity_fonte_${H}.unity" && echo "cópia de segurança: antes/ReeloCity_fonte_${H}.unity ($ANTES)"
r=$(rs so_play.cs 30); echo "$r" | grep -q "play=False compilando=False" || { echo "editor não está pronto: $r"; exit 4; }
guarda; echo "abrir: $(rs p05_abrir.cs 900)"; guarda
echo "H medir: $(rsa p05_aplicar3.cs medir)"; guarda
echo "H aplicar: $(rsa p05_aplicar3.cs aplicar)"; guarda
echo "I medir: $(rsa p05_aplicar4.cs medir)"; guarda
echo "I aplicar: $(rsa p05_aplicar4.cs aplicar)"; guarda
echo "órfãs: $(rs p05_apagar_orfas.cs 300)"; guarda
echo "gravar: $(rs p05_gravar.cs 600)"
DEPOIS=$(md5sum "$F" | cut -c1-32); echo "depois $DEPOIS $(date +%T)" >> "$P/fonte_md5.txt"; echo "md5 antes $ANTES → depois $DEPOIS"
echo "voltar à Abertura: $(rs p05_abrir_abertura.cs 300)"
cd "$P" && python conferir_fonte.py

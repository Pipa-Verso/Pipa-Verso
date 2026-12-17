#!/bin/bash
# P05_GERAR (24/11 21:10): regera os setores a partir da fonte já gravada. Quem chama já pegou a trava e ABRIU o Unity agora.
# Guardas: começa só com >= 16 GB livres; durante a geração, se o livre cair a 4 GB, MATA o Unity (o Gerar é síncrono e não dá para
# parar por dentro) e VOLTA o Gerado da cópia — o Dividir apaga TODAS as cenas de setor antes de gravar as novas, então parar no meio
# deixa Gerado/ pela metade; a marca geracao.json só é gravada no fim, então pela metade o Play continua "cidade inteira".
# Volta: Unity fechado, apaga Gerado/ e copia antes/Gerado_<hora>/ de volta (1,4 GB, 29.622 arquivos com os .meta).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; P="$T/pedidos_2026-11-23/p05_postes_fios"; G="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"
cd "$T"; [ -d "$T/.trava_unity" ] || { echo "sem trava"; exit 3; }; [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
livre() { powershell -NoProfile -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1KB)"; }
rs() { timeout $(( ${2:-60} + 60 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -3; }
l=$(livre); echo "livre ${l} MB"; [ "$l" -lt 16384 ] && { echo "menos de 16 GB livres: não começo"; exit 3; }
rs so_play.cs 30 | grep -q "play=False compilando=False" || { echo "editor não está pronto"; exit 4; }
H=$(date +%H%M); B="$P/antes/Gerado_$H"; echo "cópia de Gerado → $B"; cp -rp "$G" "$B" && cp -p "$G.meta" "$B.meta" 2>/dev/null
[ "$(find "$B" -type f | wc -l)" -ge 29000 ] || { echo "cópia incompleta: paro"; exit 5; }
voltar() { echo "VOLTANDO Gerado da cópia $B"; powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | Stop-Process -Force"; sleep 10
  rm -rf "$G"; cp -rp "$B" "$G"; echo "Gerado devolvido ($(find "$G" -type f | wc -l) arquivos); md5 da marca: $(md5sum "$G/Cidade/geracao.json" | cut -c1-8)"; }
( bash rs.sh p05_gerar.cs 2400 > "$P/medidas/gerar_saida.txt" 2>&1; touch "$P/medidas/gerar.fim" ) & GP=$!
rm -f "$P/medidas/gerar.fim"; PICO=99999
while [ ! -e "$P/medidas/gerar.fim" ]; do l=$(livre); [ "$l" -lt "$PICO" ] && PICO=$l
  if [ "$l" -lt 4096 ]; then echo "GUARDA $(date +%T): livre ${l} MB < 4 GB"; kill $GP 2>/dev/null; voltar; exit 6; fi; sleep 5; done
echo "geração terminou $(date +%T); menor livre ${PICO} MB"; grep -o '"result":"[^"]*' "$P/medidas/gerar_saida.txt" | tail -c 1500
# o que só existia em Gerado e a geração refaz do zero: REAPLICAR (só o T26 b20 guarnições; as caixas das escadas do T26 b20_escada
# ainda não foram aplicadas: 0 T26_ColisorEscada no disco em 24/11 21:30)
T26="$T/pedidos_2026-11-22/t26_pipa_parede"
echo "T26 b20 guarnições (tira os MeshCollider de novo): $(cd "$T" && rs "$T26/b20/t26_guarnicoes_colisor_desfazer.cs" 900)"
echo "estado do Play agora: $(cd "$T" && rs p05_estado_cidade.cs 30)"   # tem de dizer "cidade em pedaços"
# conferências pelo disco (sem Unity)
cd "$P" && python conferir_fonte.py                                                    # 126 postes / 158 cabos = fonte (0 diferenças)
python "$T26/b20/contar_disco.py" --saida "$P/medidas/guarnicoes_depois_gerar.txt"; tail -3 "$P/medidas/guarnicoes_depois_gerar.txt"   # 0 MeshCollider
python conferir_gerado.py                                                              # P03 frestas, P02 furo do bowl e deck, lâmpadas dos 7 postes
echo "a seguir, na mesma vaga: bash $P/p05_play_prova.sh (Play ≤ 5 min: cidade em pedaços, cenas, memória na Vila e na praça, fotos)"

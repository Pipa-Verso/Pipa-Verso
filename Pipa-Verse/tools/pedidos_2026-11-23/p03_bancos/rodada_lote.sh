#!/bin/bash
# 24/11/2026 (P03): lote CURTO no Play por setores (orçamento de memória do coordenador: Unity ≤ 7 GB, livre ≥ 6,5 GB).
# Uso: rodada_lote.sh <arquivo_lista (nome@Perto_x_y|...)> <script: todos|tipos|bater:<Banco>|o12> <parte>
# Entra no Play, roda UM lote, sai do Play, devolve o QualitySettings e fecha o editor se ele passou de 7 GB (quem chama reabre).
# Quem chama já tem a trava e a cópia do save. Para na hora se aparecer tools/.PARAR_MEMORIA.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; EVB="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos"
LISTA="$1"; MODO="$2"; PARTE="$3"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
mem_unity() { tasklist //FI "IMAGENAME eq Unity.exe" //FO CSV //NH 2>/dev/null | head -1 | awk -F'","' '{gsub(/[^0-9]/,"",$5); print int($5/1024)}'; }
livre() { powershell -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)"; }
parar() { [ -e "$T/.janela_blender" ] && { echo "janela do Blender: saindo"; return 0; }; [ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: saindo"; return 0; }; [ "$(livre)" -lt 6500 ] && { echo "livre < 6,5 GB: saindo"; return 0; }; return 1; }
echo "== $(date +%T) lote $PARTE ($MODO) unity=$(mem_unity) MB livre=$(livre) MB"
parar && exit 2
# guarda em segundo plano: a cada 5 s, Unity > 6,5 GB ou livre < 6,5 GB ou .PARAR_MEMORIA -> sai do Play na hora
( while [ ! -e "$T/.p03_fim_lote" ]; do m=$(mem_unity); l=$(livre); if [ "${m:-0}" -gt 6500 ] || [ "${l:-99999}" -lt 6500 ] || [ -e "$T/.PARAR_MEMORIA" ]; then echo "GUARDA: unity=$m MB livre=$l MB -> parar_play"; rs parar_play.cs 40; echo "$m" > "$T/.p03_guarda_disparou"; break; fi; sleep 5; done ) &
rm -f "$T/.p03_fim_lote" "$T/.p03_guarda_disparou"
rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 4; rs sem_cartao.cs 20
m=$(mem_unity); echo "entrou: unity=$m MB livre=$(livre) MB"
if [ "${m:-0}" -gt 6500 ] || parar; then echo "já entrou acima do limite: não roda o lote"; MODO=nada; E="$EVB/nada"; mkdir -p "$E"; echo ok > "$E/pronto.txt"; fi
inj() { python -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('@LISTA@',open(sys.argv[2],encoding='utf-8').read().strip());open(sys.argv[3],'w',encoding='utf-8').write(s)" "$1" "$2" "$3"; }
case "$MODO" in
  todos) inj "$RS/p03_todos.cs" "$LISTA" "$RS/p03tmp_todos.cs"; E="$EVB/todos"; rm -f "$E/pronto.txt"; rs p03tmp_todos.cs 60 ;;
  tipos) inj "$RS/p03_fotos_tipos.cs" "$LISTA" "$RS/p03tmp_tipos.cs"; E="$EVB/tipos"; rm -f "$E/pronto.txt"; rs p03tmp_tipos.cs 60 ;;
  bater:*) B="${MODO#bater:}"; E="$EVB/depois_bater_$B"; rm -f "$E/pronto.txt"
     sed -e "s#@PASTA@#depois_bater_$B#g" -e "s#@MODO@#bater#g" -e "s#@ALVO@#$B@610#g" "$RS/p03_sonda.cs" > "$RS/p03tmp_sonda.cs"; rs p03tmp_sonda.cs 60 ;;
  o12) E="$EVB/o12_objetos"; rm -f "$E/pronto.txt"; rs p03_fotos_objetos.cs 60 ;;
esac
for i in $(seq 1 180); do
  [ -f "$E/pronto.txt" ] && break
  parar && break
  m=$(mem_unity); [ "${m:-0}" -gt 6500 ] && { echo "Unity $m MB > 6,5 GB (limite do coordenador): interrompe o lote (o que já foi gravado fica)"; break; }
  sleep 10
done
[ -f "$E/andamento.txt" ] && cat "$E/andamento.txt"
[ "$MODO" = "todos" ] && cp "$E/todos.tsv" "$E/todos_$PARTE.tsv"
touch "$T/.p03_fim_lote"; rs parar_play.cs 40; sleep 8; rs so_play.cs 20; rs com_gravar.cs 30; [ -e "$T/.p03_guarda_disparou" ] && echo "a guarda tirou do Play com Unity=$(cat "$T/.p03_guarda_disparou") MB"; rm -f "$T/.p03_fim_lote" "$T/.p03_guarda_disparou"
cd "$R" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
m=$(mem_unity); echo "saiu do Play: unity=$m MB livre=$(livre) MB"
if [ "${m:-0}" -gt 6500 ]; then cd "$T"; rs o12c_sair_se_limpo.cs 30; sleep 20; P=$(tasklist //FI "IMAGENAME eq Unity.exe" //FO CSV //NH | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$P" ] && taskkill //PID $P //T //F; echo "editor fechado para reiniciar"; fi
echo "== fim lote $PARTE $(date +%T)"

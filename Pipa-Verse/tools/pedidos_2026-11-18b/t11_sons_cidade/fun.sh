# T11: funções de apoio (source fun.sh)
R="D:/Pipa Verse/Pipa-Verse"; T11="$R/tools/pedidos_2026-11-18b/t11_sons_cidade"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
pegar() { until mkdir "$R/tools/.trava_unity" 2>/dev/null; do sleep 30; done; echo "T11 sons da cidade (agente T11) $(date +%H:%M)" > "$R/tools/.trava_unity/dono.txt"; echo "trava pega $(date +%H:%M:%S)"; }
soltar() { rm -f "$R/tools/.trava_unity/dono.txt"; rmdir "$R/tools/.trava_unity" && echo "trava solta $(date +%H:%M:%S)"; }
rsa() { # rsa script.cs [ARG] [timeout]
  local f="$1" a="$2" t="${3:-120}"
  if [ -n "$a" ]; then sed "s#@ARG@#$a#" "$R/tools/ue/rs/$f" > "$R/tools/ue/rs/_t11_tmp.cs"; f=_t11_tmp.cs; fi
  bash "$R/tools/rs.sh" "$f" "$t"; }
esperar_fim() { for i in $(seq 1 ${1:-60}); do grep -q "^FIM" "$T11/gravar_status.txt" 2>/dev/null && { cat "$T11/gravar_status.txt"; return 0; }; sleep 5; done; echo "TEMPO ESGOTADO"; cat "$T11/gravar_status.txt"; return 1; }
save_guardar() { mkdir -p "$T11/save_antes"; cp -p "$SAVE/jogador.json" "$T11/save_antes/"; [ -f "$SAVE/jogador.json.bak" ] && cp -p "$SAVE/jogador.json.bak" "$T11/save_antes/"; md5sum "$SAVE/jogador.json"; }
save_devolver() { cp -p "$T11/save_antes/jogador.json" "$SAVE/jogador.json"; [ -f "$T11/save_antes/jogador.json.bak" ] && cp -p "$T11/save_antes/jogador.json.bak" "$SAVE/jogador.json.bak"; cmp "$T11/save_antes/jogador.json" "$SAVE/jogador.json" && md5sum "$SAVE/jogador.json"; }

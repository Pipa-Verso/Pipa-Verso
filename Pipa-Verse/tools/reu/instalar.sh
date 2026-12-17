#!/bin/bash
# 11/11/2026 (agentes 2A-reu-codigo + 2B-reu) — instala o RÉU inteiro numa pegada só da trava. Rodar SÓ com ordem do coordenador:
#   bash "D:/Pipa Verse/Pipa-Verse/tools/reu/instalar.sh"
# 1) trava livre (senão sai sem fazer nada) → pega e solta no fim (trap);  2) play=False e compilando=False;
# 3) os 4 .cs do réu no Assets estão como o 2A deixou (tools/reu/instalado) — se outro agente mexeu, para (fazer merge);
#    os ganchos nos arquivos de outros (Pipa.cs, PipasEnroscadas.cs, JogoDemo.cs) já estão lá (confere por grep, não copia);
# 4) cópia de segurança em tools/reu/antes_<data>;  5) animação do 2B: 4 poses + 2 .glb (otimizados → prefabs Resources/Reu);
# 6) .cs + reu_config.json do 2A;  7) espera compilar e confere "error CS" (≠0 → volta os .cs e o json da cópia de segurança).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; R="$T/reu"; U="$R/unity"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
TRAVA="$T/.trava_unity"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
CS="ReuFisica.cs PedraReu.cs ReuPipa.cs JogoReu.cs"
if ! mkdir "$TRAVA" 2>/dev/null; then echo "TRAVA OCUPADA ($(cat "$TRAVA/dono.txt" 2>/dev/null)) — nada feito"; exit 1; fi
echo "2A+2B réu: instalar (.cs, config, poses, glb) $(date '+%F %T')" > "$TRAVA/dono.txt"
soltar() { rm -f "$TRAVA/dono.txt"; rmdir "$TRAVA" 2>/dev/null; }
trap soltar EXIT
cd "$T" || exit 1
E=$(bash rs.sh so_play.cs 50); echo "$E" | grep -q "play=False compilando=False" || { echo "Unity em Play/compilando — nada copiado"; exit 2; }
for f in $CS; do cmp -s "$A/Scripts/$f" "$R/instalado/Scripts/$f" || { echo "MUDOU no Assets desde a instalação do 2A: $f — fazer merge, nada copiado"; exit 3; }; done
grep -q "PuxarNoPreso" "$A/Scripts/Pipa.cs" && grep -q "Todas =>" "$A/Scripts/PipasEnroscadas.cs" && grep -q "OferecerReu" "$A/Scripts/JogoDemo.cs" \
  || { echo "faltam os ganchos do réu em Pipa.cs/PipasEnroscadas.cs/JogoDemo.cs (outro agente tirou?) — nada copiado"; exit 4; }
BK="$R/antes_$(date +%Y%m%d_%H%M)"; mkdir -p "$BK"
for f in $CS; do cp "$A/Scripts/$f" "$BK/"; done; cp "$A/Resources/reu_config.json" "$BK/"
for f in pose_reu_pegar pose_reu_girar pose_reu_arremessar pose_reu_puxar; do [ -f "$A/Resources/$f.json" ] && cp "$A/Resources/$f.json" "$BK/"; done
# ---- 2B: poses e modelos aprovados
for f in pose_reu_pegar pose_reu_girar pose_reu_arremessar pose_reu_puxar; do cp "$U/Resources/$f.json" "$A/Resources/$f.json"; done
mkdir -p "$A/Resources/Reu"; cp "$U/Resources/Reu/reu_pedra.glb" "$U/Resources/Reu/reu_meada.glb" "$A/Resources/Reu/"
# ---- 2A: código e números
N0=$(wc -l < "$LOG")
for f in $CS; do cp "$U/Scripts/$f" "$A/Scripts/$f"; done
cp "$U/Resources/reu_config.json" "$A/Resources/reu_config.json"
echo "copiado: 4 poses, 2 glb, $CS, reu_config.json"
for i in $(seq 1 60); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && break; sleep 4; done
ERR=$(tail -n +"$N0" "$LOG" | grep "error CS" | sort -u)
if [ -n "$ERR" ]; then
  echo "ERRO DE COMPILAÇÃO — voltando os .cs e o json:"; echo "$ERR" | head -20
  for f in $CS; do cp "$BK/$f" "$A/Scripts/$f"; done; cp "$BK/reu_config.json" "$A/Resources/reu_config.json"
  for i in $(seq 1 60); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && break; sleep 4; done
  exit 5
fi
echo "compilou: 0 error CS"
# ---- 2B: .glb de Resources passam no otimiza_glb_resources (prefixo reu_) → prefabs Resources/Reu/reu_pedra|reu_meada
sed 's#@ARG@#fazer:0.5:reu_#g' "$T/ue/rs/otimiza_glb_resources.cs" > "$T/ue/rs/otimiza_glb_reu.cs"
bash rs.sh otimiza_glb_reu.cs 300 | tail -2
cp "$A/Scripts/"{ReuFisica,PedraReu,ReuPipa,JogoReu}.cs "$R/instalado/Scripts/"; cp "$A/Resources/reu_config.json" "$R/instalado/Resources/"
echo "pronto — trava solta"

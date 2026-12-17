#!/bin/bash
# 12/11/2026 (agente anim-perseguicao): leva ao Unity as animações APROVADAS do perseguicao_APROVADA_2026-11-12.blend.
# Rodar DENTRO da trava:  ./com_trava.sh "instalar" bash instalar_anim.sh
#  a) cães: Assets/PipaVerse/Animacoes/Animais/Cao_<raca>_galope_8ms.anim (cur, germanshepherd, pug, chihuahua) e
#     Cao_cur_pipa_boca_latindo.anim + estados Galope8 / GalopePipa nos Cao_<raca>.controller (perseg_anim_caes.cs, "aplicar")
#  b) morador: Assets/PipaVerse/Animacoes/Genies/genies_morador_correr_pipa.fbx → Resources/AnimacoesJogadorGenies/morador_correr_pipa.anim
#  c) Resources/perseguicao_pipa.json com os números medidos; d) 4 .cs da perseguição + Editor/ImportarClipesGenies.cs
#  Compila e confere "error CS"; se quebrar, devolve os .cs e o JSON de antes (tools/perseguicao/antes_anim) e recompila.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; R="$T/perseguicao"; U="$R/unity"; AN="$R/unity_anim"; ANTES="$R/antes_anim"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
CS="Perseguicao/AjustesPerseguicao.cs Perseguicao/CaoAtras.cs Perseguicao/CorredorPipa.cs Perseguicao/PerseguicaoPipas.cs"
cd "$T" || exit 1
esperar() { for i in $(seq 1 90); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && [ $i -gt 2 ] && return 0; sleep 4; done; return 1; }
# os .cs do Assets ainda são os que eu copiei para tools (ninguém mexeu neles depois)
for f in $CS; do cmp -s "$A/Scripts/$f" "$ANTES/$(basename $f)" || { echo "Assets/Scripts/$f mudou depois do meu backup — merge manual, nada feito"; exit 3; }; done
cmp -s "$A/Editor/ImportarClipesGenies.cs" "$ANTES/ImportarClipesGenies.cs" || { echo "ImportarClipesGenies.cs mudou — nada feito"; exit 3; }
cmp -s "$A/Resources/perseguicao_pipa.json" "$ANTES/perseguicao_pipa.json" || { echo "perseguicao_pipa.json mudou — nada feito"; exit 3; }
echo "== a) cães"; bash rs.sh perseg_anim_caes_aplicar.cs 900 | grep -E "GRAVADO|ERRO|===|pior|deslize|folga" | head -60
[ -f "$AN/unity_caes_aplicar.json" ] || { echo "sem unity_caes_aplicar.json"; exit 4; }
echo "== b) morador"; cp "$AN/export/genies_morador_correr_pipa.fbx" "$A/Animacoes/Genies/genies_morador_correr_pipa.fbx"
sed "s#@ARG@#importar#" "$AN/perseg_anim_morador.cs" > "$T/ue/rs/perseg_anim_morador_importar.cs"; bash rs.sh perseg_anim_morador_importar.cs 300
echo "== c) ajustes"; python "$AN/ajustes_json.py" || exit 5
N0=$(wc -l < "$LOG")
echo "== d) scripts"; for f in $CS; do cp "$U/Scripts/$f" "$A/Scripts/$f"; done; cp "$U/Editor/ImportarClipesGenies.cs" "$A/Editor/ImportarClipesGenies.cs"
cp "$U/Resources/perseguicao_pipa.json" "$A/Resources/perseguicao_pipa.json"
bash rs.sh refresh.cs 180 >/dev/null 2>&1 || true
esperar || echo "AVISO: compilação demorou"
ERR=$(tail -n +"$N0" "$LOG" | grep "error CS" | sort -u)
if [ -n "$ERR" ]; then
  echo "ERRO DE COMPILAÇÃO — desfazendo os .cs e o JSON:"; echo "$ERR" | head -20
  for f in $CS; do cp "$ANTES/$(basename $f)" "$A/Scripts/$f"; done; cp "$ANTES/ImportarClipesGenies.cs" "$A/Editor/ImportarClipesGenies.cs"; cp "$ANTES/perseguicao_pipa.json" "$A/Resources/perseguicao_pipa.json"
  bash rs.sh refresh.cs 180 >/dev/null 2>&1 || true; esperar; exit 6
fi
echo "compilou: 0 error CS (desde a linha $N0 do Editor.log)"
echo "== e) medir o morador"; sed "s#@ARG@#medir#" "$AN/perseg_anim_morador.cs" > "$T/ue/rs/perseg_anim_morador_medir.cs"; bash rs.sh perseg_anim_morador_medir.cs 600
mkdir -p "$R/instalado/Scripts/Perseguicao" "$R/instalado/Resources" "$R/instalado/Editor"
for f in $CS; do cp "$A/Scripts/$f" "$R/instalado/Scripts/$f"; done; cp "$A/Resources/perseguicao_pipa.json" "$R/instalado/Resources/"; cp "$A/Editor/ImportarClipesGenies.cs" "$R/instalado/Editor/"
echo "INSTALADO"

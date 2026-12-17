#!/bin/bash
# varrer_variantes.sh (04/11/2026): em Play, põe o jogador no centro de cada bairro e gira a câmera em 8 direções, nos 3 níveis
# de qualidade e à noite, para o editor registrar as variantes de shader que a cidade usa (depois: c/var_salvar.cs)
cd "$(dirname "$0")/.."
B=("0 -50" "371 371.5" "771 40" "-10 323" "778 354" "371 49" "4 56.5")
for hora in 12 21; do for q in 0 1 2; do
  [ $hora = 21 ] && [ $q != 2 ] && continue
  for b in "${B[@]}"; do set -- $b
    for k in 0 1 2 3 4 5 6 7; do
      cat > ue/c/_var_passo.cs <<CS
var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var jg = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
if ($k == 0) { typeof(PipaVerse.Jogo).GetMethod("Qualidade", BF).Invoke(jg, new object[] { $q }); PipaVerse.CicloDiaNoite.DefinirHora(${hora}f); }
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3($1f, 80f, $2f), UnityEngine.Vector3.down, out var h, 200f) ? h.point.y : 0f;
j.Teleportar(new UnityEngine.Vector3($1f, y + 0.1f, $2f));
var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", BF).GetValue(jg); rig.yaw = $k * 0.785f; rig.pitch = 0.05f;
return "ok";
CS
      bash ue.sh c/_var_passo.cs 20 > /dev/null 2>&1; sleep 1
    done
  done
  echo "hora $hora nível $q feito"
done; done

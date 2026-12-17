#!/bin/bash
# BB (05/11/2026) — SÓ DEPOIS DO "APROVADO" DO EDUARDO NO BLENDER (Animacoes/Blender/segurar_foto_cima_2026-11-05.blend).
# Com a trava tools/.trava_unity pega e o editor PARADO (bash tools/ue.sh c/estado.cs 15 → "parado").
# 1) os 4 JSON novos vão para Resources (os antigos estão em tools/agentes_2026-11-05/BB_braco/antes/);
# 2) JogoPrologo.cs: a imagem da foto do CHÃO fica girada 180° (a mão pega a borda de longe, que agora é a de BAIXO da imagem,
#    e ao subir a foto já fica de pé e direita, com a mão por baixo apontando para cima).
set -e
R="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources"; B="/d/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco"
cp "$B/unity_stage/pose_segurar_foto.json" "$B/unity_stage/foto_na_mao_quadros.json" "$B/unity_stage/pose_pegar_foto_chao.json" "$B/unity_stage/pegar_foto_chao_quadros.json" "$R/"
python -I - <<'P'
p = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoPrologo.cs"
s = open(p, encoding="utf-8", newline="").read()
a = "go.transform.localRotation = Quaternion.LookRotation(-normal, -E(a2));   // o quad mostra a frente para −Z local; em pé para quem olha da porta"
b = ("go.transform.localRotation = Quaternion.LookRotation(-normal, E(a2));    // o quad mostra a frente para −Z local\n"
     "                // 05/11/2026 (BB, mão para cima): imagem girada 180° no chão — a mão pega a borda de longe, que é a de BAIXO da imagem,\n"
     "                // e a foto sobe de pé e direita, presa por baixo entre o polegar (frente) e o indicador/médio (atrás)")
assert s.count(a) == 1, "trecho não encontrado"
open(p, "w", encoding="utf-8", newline="").write(s.replace(a, b)); print("JogoPrologo.cs: foto do chão girada 180°")
P
echo "aplicado — agora: compilar (0 erros), Play, OlharFoto, ScreenCapture (play_fotos.sh depois)"

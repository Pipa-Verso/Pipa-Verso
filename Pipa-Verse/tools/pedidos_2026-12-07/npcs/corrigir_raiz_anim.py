# 07/12/2026 (NPCs que empinam "piscando/flutuando"): os 3 clipes base da pipa regravados em 02/12 (1ecca72c8, item 14) vieram do FBX
# das maos i14 com a raiz do Blender fora da origem: RootT = (-5,05; 7,35; -59,27) em unidades humanoides, com "Bake Into Pose" e
# "Based Upon: Original" -> o corpo era desenhado ~59 m x humanScale atras, ~5 m x hs ao lado e ~6,4 m x hs acima da raiz do NPC.
# Correcao: so os ajustes de raiz do clipe (nenhuma curva muda): XZ e Y SEM bake (o deslocamento do esqueleto do Blender vira
# movimento de raiz, descartado porque Animator.applyRootMotion = false, Personagem.Preparar), XZ pelo centro de massa e Y pelos pes.
# Uso: python -I corrigir_raiz_anim.py <entrada.anim> <saida.anim>
import re, sys
src, dst = sys.argv[1], sys.argv[2]
t = open(src, encoding="utf-8", newline="").read()
troca = {"m_LoopBlendPositionY": "0", "m_LoopBlendPositionXZ": "0", "m_KeepOriginalPositionY": "0",
         "m_KeepOriginalPositionXZ": "0", "m_HeightFromFeet": "1"}
for k, v in troca.items():
    t, n = re.subn(r"(\n    " + k + r": )\d", r"\g<1>" + v, t)
    assert n == 1, (k, n)
open(dst, "w", encoding="utf-8", newline="").write(t)

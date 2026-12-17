# Eduardo (13/10): "o chute da bola de futebol ... ta aprovado" → trava a versão e exporta para o Unity
import bpy, shutil, sys
for src, dst in (("fut_chute_forte", "fut_chute_forte_APROVADA"), ("bola_fut_chute_forte", "bola_fut_chute_forte_APROVADA")):
    if src not in bpy.data.actions: print("FALTA", src); continue
    a = bpy.data.actions.get(dst)
    if a: bpy.data.actions.remove(a)
    c = bpy.data.actions[src].copy(); c.name = dst; c.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy2(bpy.data.filepath, bpy.data.filepath.replace("gestos_genies.blend", "gestos_genies_chute_aprovado_2026-10-13.blend"))
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'; src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
sys.argv = ["blender", "--", UN + "pose_fut_chute_forte.json", "fut_chute_forte_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
G.animation_data.action = antes
# bola: posição por quadro no referencial do corpo (x direita, y cima, z frente), em metros do esqueleto
import json
from mathutils import Matrix
B = bpy.data.objects.get("Bola"); ab = bpy.data.actions.get("bola_fut_chute_forte_APROVADA")
if B and ab:
    sc = bpy.context.scene; ant = B.animation_data.action if B.animation_data else None; B.animation_data.action = ab
    M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0))); pts = []
    for f in range(int(ab.frame_range[1]) + 1):
        sc.frame_set(f); p = M @ B.matrix_world.translation; pts += [round(p.x, 4), round(p.y, 4), round(p.z, 4)]
    B.animation_data.action = ant; sc.frame_set(0)
    json.dump({"quadros": int(ab.frame_range[1]) + 1, "raio": round(B.scale[0], 4), "pos": pts}, open(UN + "bola_fut_chute_forte.json", "w"))
    print("bola exportada", int(ab.frame_range[1]) + 1, "q")
print("chute travado e exportado")

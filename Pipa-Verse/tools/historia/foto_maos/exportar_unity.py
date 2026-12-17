# 16/10/2026 — exporta a ação APROVADA segurar_foto para o Unity:
#   Resources/pose_segurar_foto.json (formato do PoseCalculadaGenies, com a torção do antebraço)
#   Resources/foto_na_mao_quadros.json: por quadro, o centro da foto no espaço da origem do Genies, eixo do Unity
#   (vetor (x,y,z) → (−x, z, −y); quatérnion (w,x,y,z) → (x, −z, y, w)); identidade = foto de pé, imagem para −Z do Blender.
import bpy, json
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
UN = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos/unity_stage/"
import os; os.makedirs(UN, exist_ok=True)
G = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
d = exportar("segurar_foto_APROVADA", G, UN + "pose_segurar_foto.json")
f = bpy.data.objects["foto_ref"]; sc = bpy.context.scene; Gi = G.matrix_world.inverted()
fa = bpy.data.actions["segurar_foto_APROVADA_foto"]; f.animation_data.action = fa
q = []
for fr in range(int(fa.frame_range[0]), int(fa.frame_range[1]) + 1):
    sc.frame_set(fr); M = Gi @ f.matrix_world; p, r, s = M.decompose()
    w, x, y, z = r.w, r.x, -r.z, r.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    q += [round(-p.x, 5), round(p.z, 5), round(-p.y, 5), round(x, 6), round(y, 6), round(z, 6), round(w, 6)]
json.dump(dict(quadros=len(q) // 7, largura_m=0.15, altura_m=round(0.15 * 920 / 1280, 5), q=q), open(UN + "foto_na_mao_quadros.json", "w"))
print("exportado", d.get("quadros") if isinstance(d, dict) else d, "quadros; foto", len(q) // 7)

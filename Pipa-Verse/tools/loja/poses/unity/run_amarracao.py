import bpy
from mathutils import Matrix
sc = bpy.context.scene; F = bpy.data.objects["amarracao_feixe"]; Lh = bpy.data.objects["amarracao_linha_esticada"]
def pts(o):
    dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh(); r = [o.matrix_world @ v.co for v in me.vertices]; o.evaluated_get(dg).to_mesh_clear(); return r
sc.frame_set(0); P0 = pts(Lh); F0i = F.matrix_world.inverted(); err = 0
for fr in range(0, 60, 5):
    sc.frame_set(fr); D = F.matrix_world @ F0i; P = pts(Lh)
    err = max(err, max(((D @ a) - b).length for a, b in zip(P0, P)))
print("linha esticada levada rígida com o feixe: erro máx (mm)", round(err * 1000, 2))
ACAO = "segurar_amarracao"; SAIDA_NOME = "segurar_amarracao"; PAI = "amarracao_feixe"; GLB = True; ESCALA = 1.0
OBJ = ["amarracao_feixe", "amarracao_linha_esticada"]
exec(open("D:/Pipa Verse/Pipa-Verse/tools/loja/poses/unity/exportar_loja_unity.py", encoding="utf-8").read())
PREF = OBJ; FR = [0, 30]
exec(open("D:/Pipa Verse/Pipa-Verse/tools/loja/poses/unity/dentro.py", encoding="utf-8").read())

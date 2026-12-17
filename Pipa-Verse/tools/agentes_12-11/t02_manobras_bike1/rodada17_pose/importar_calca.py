# t02 rodada17-pose — cria no Blender a calça do jogador (calca_unity.json, de ler_calca_unity.py) presa ao esqueleto Genies:
# vértices do espaço do Unity → espaço do armature (inverso da troca de eixos do exportador: x_U=-x_B, y_U=z_B, z_U=-y_B),
# grupos de vértices com os pesos do próprio Unity nos mesmos ossos *Bind (os bindposes do Unity = repouso do Blender, conferido
# osso a osso: diferença 0). Modificador Armature → deforma igual ao jogo (sem a FormaCorpo, que no menino padrão é neutra).
import bpy, json
from mathutils import Matrix, Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t02_manobras_bike1\rodada17_pose\calca_unity.json"
NOME = "Calca_jogo_d506_m"
d = json.load(open(D)); G = bpy.data.objects['Genies']
M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0))); Mi = M.transposed()
vs = [tuple(Mi @ Vector(p)) for p in d['pos']]; t = d['tri']; fs = [tuple(t[i:i + 3]) for i in range(0, len(t), 3)]
if NOME in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[NOME])
me = bpy.data.meshes.new(NOME); me.from_pydata(vs, [], fs); me.update()
o = bpy.data.objects.new(NOME, me)
col = bpy.data.collections.get('Ref_Unity_t02') or bpy.context.scene.collection
col.objects.link(o); o.parent = G; o.matrix_parent_inverse.identity(); o.matrix_basis.identity()
grupos = [o.vertex_groups.new(name=n) for n in d['ossos']]
for i, (ws, ix) in enumerate(zip(d['pesos'], d['idx'])):
    for w, b in zip(ws, ix):
        if w > 0: grupos[b].add([i], w, 'ADD')
m = o.modifiers.new('Armature', 'ARMATURE'); m.object = G
mat = bpy.data.materials.get('calca_jogo_ref') or bpy.data.materials.new('calca_jogo_ref'); mat.diffuse_color = (0.15, 0.2, 0.35, 1)
me.materials.append(mat)
result_calca = {"vert": len(vs), "tri": len(fs), "col": col.name}

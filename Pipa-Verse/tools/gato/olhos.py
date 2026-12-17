# Centraliza o gato entre as patas e cria os olhos (globos r=8,5 mm com a íris Image_0, projeção frontal), encaixados no lugar
# dos pontos pretos da textura e afundados até ficar só a calota para fora da pele.
import bpy, bmesh, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
g = bpy.data.objects["Gato"]
vs = [v.co for v in g.data.vertices]; pe = [v for v in vs if v.z < 0.02]
yc = (min(v.y for v in pe) + max(v.y for v in pe)) / 2
g.data.transform(Matrix.Translation(Vector((0, -yc, 0))))
olhos = [Vector(g["olho_E"]) - Vector((0, yc, 0)), Vector(g["olho_D"]) - Vector((0, yc, 0))]
g["olho_E"] = list(olhos[0]); g["olho_D"] = list(olhos[1])
for n in ("Olho_E", "Olho_D"):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
bvh = BVHTree.FromObject(g, bpy.context.evaluated_depsgraph_get())
R = 0.0085; mat = bpy.data.materials["SHD_eye"]
for nome, c, lado in (("Olho_E", olhos[0], -1), ("Olho_D", olhos[1], 1)):
    # direção do olhar: frente (-Y) virada 6° para fora e 5° para cima
    olhar = (Quaternion((0, 0, 1), math.radians(-6 * lado)) @ Quaternion((1, 0, 0), math.radians(5))) @ Vector((0, -1, 0))
    # superfície da pele na frente do ponto preto: afunda o centro 0,55 R atrás dela
    hit = bvh.ray_cast(c - olhar * 0.02, olhar, 0.05)
    sup = hit[0] if hit[0] else c
    centro = sup - olhar * (R * 0.55)
    me = bpy.data.meshes.new(nome); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=R)
    uvl = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            p = l.vert.co / R; l[uvl].uv = (0.5 + 0.5 * p.x, 0.5 + 0.5 * p.z)   # íris na frente (-Y local)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); bpy.data.collections["Gato"].objects.link(o); me.materials.append(mat)
    rot = Vector((0, -1, 0)).rotation_difference(olhar)
    o.matrix_world = Matrix.Translation(centro) @ rot.to_matrix().to_4x4()
    print(nome, "centro", tuple(round(x, 4) for x in centro), "pele", tuple(round(x, 4) for x in sup))
bpy.ops.wm.save_mainfile()
OVERLAYS = False; SHADING = 'MATERIAL'
for v, nm in (("rosto", "olhos_rosto"), ("rosto34", "olhos_rosto34")):
    COL="Gato"; VISTA=v; NOME=nm; OBJS=["Olho_E", "Olho_D"]; FIXO=(Vector((-0.06, -0.33, 0.24)), Vector((0.06, -0.2, 0.37)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())

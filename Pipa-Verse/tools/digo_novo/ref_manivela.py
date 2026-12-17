# Carretel de manivela (o mesmo do jogador, de pipa_genies.blend) + linha tambor→mão direita→pipa, só para referência visual.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
SRC = r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/pipa_genies.blend"
if "carretel_manivela" not in bpy.data.objects:
    with bpy.data.libraries.load(SRC, link=False) as (de, para):
        para.objects = [n for n in de.objects if n == "carretel_manivela"]
    for o in para.objects:
        if o: bpy.context.scene.collection.objects.link(o)
car = bpy.data.objects["carretel_manivela"]; car.rotation_mode = 'QUATERNION'
if car.animation_data: car.animation_data.action = None
F = Vector((0, -1, 0)); U = Vector((0, 0, 1)); Lv = Vector((1, 0, 0)); K = 0.145 / 0.165
def colocar(C):
    B = Matrix((F, U, -Lv)).transposed()
    car.matrix_world = Matrix.Translation(C) @ B.to_4x4() @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0, -0.049))
def linha(C, mao_dir, dir_pipa, R_TAMBOR=0.041 * K):
    lin = bpy.data.objects.get("linha_ref_digo")
    if lin is None:
        cu = bpy.data.curves.new("linha_ref_digo", 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = 0.0012
        sp = cu.splines.new('POLY'); sp.points.add(2)
        lin = bpy.data.objects.new("linha_ref_digo", cu); bpy.context.scene.collection.objects.link(lin)
        m = bpy.data.materials.new("linha_ref_mat"); m.diffuse_color = (0.95, 0.95, 0.95, 1); cu.materials.append(m)
    for p, v in zip(lin.data.splines[0].points, (C + U * R_TAMBOR, mao_dir, mao_dir + dir_pipa * 3.0)): p.co = (*v, 1)
    return lin

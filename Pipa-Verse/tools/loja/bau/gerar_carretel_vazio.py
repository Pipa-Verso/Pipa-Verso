# 19/10/2026: carretel VAZIO da loja (Reelo Pipas, "Carretel nível N"): o carretel do jogo (Acessorios/carretel) sem a linha e com o
# miolo de madeira que falta no modelo original (lá a linha cobre o vão entre os dois discos). Miolo torneado: cilindro com
# chanfro, ressalto nas pontas encostando nos discos e um furo/entalhe para amarrar a linha. Mesma madeira (carretel_tex0).
import bpy, bmesh, math, os
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
SRC = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Acessorios", "carretel", "carretel.gltf")
COL = "Carretel_Vazio"
for c in list(bpy.data.collections):
    if c.name.startswith(COL):
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
for o in list(bpy.context.scene.objects):
    if o.type in ("MESH", "EMPTY") and not any(c.name.startswith("Bau_Loja") for c in o.users_collection): bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.new(COL); bpy.context.scene.collection.children.link(col)
antes = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=SRC)
novos = [o for o in bpy.data.objects if o not in antes]
car = [o for o in novos if o.type == "MESH"][0]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
car.name = "Carretel_madeira"
# tira a linha (material "linha") e guarda a madeira
mad = None
for i, m in enumerate(car.data.materials):
    if m and m.name.startswith("madeira"): mad = m
bm = bmesh.new(); bm.from_mesh(car.data)
idx_linha = [i for i, m in enumerate(car.data.materials) if m and m.name.startswith("linha")]
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in idx_linha], context="FACES")
bm.to_mesh(car.data); bm.free()
for i in sorted(idx_linha, reverse=True): car.data.materials.pop(index=i)
# miolo: no espaço local do carretel o eixo é Z (o glTF Y vira Z no Blender); discos em y≈0 e y≈0,098 (raio 5,5 cm); a linha ia de y 0,006 a 0,092 com raio 4,1 cm
R, R2, Y0, Y1 = 0.020, 0.026, 0.0055, 0.0925
bm = bmesh.new()
def anel(y, r, n=48): return [bm.verts.new((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), y)) for k in range(n)]
perfil = [(Y0, R2), (Y0 + 0.006, R2), (Y0 + 0.010, R), (Y1 - 0.010, R), (Y1 - 0.006, R2), (Y1, R2)]   # ressalto torneado nas pontas
aneis = [anel(y, r) for y, r in perfil]
for a, b in zip(aneis, aneis[1:]):
    for k in range(len(a)):
        bm.faces.new((a[k], a[(k + 1) % len(a)], b[(k + 1) % len(b)], b[k]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("Carretel_miolo"); bm.to_mesh(me); bm.free()
mio = bpy.data.objects.new("Carretel_miolo", me); col.objects.link(mio)
mio.parent = car; mio.matrix_parent_inverse.identity()
me.materials.append(mad)
for p in me.polygons: p.use_smooth = True
# UV cilíndrica (a textura corre ao longo do miolo, como veio torneado)
me.uv_layers.new(); uv = me.uv_layers.active.data
for p in me.polygons:
    for li in p.loop_indices:
        v = me.vertices[me.loops[li].vertex_index].co
        uv[li].uv = ((math.atan2(v.y, v.x) / (2 * math.pi)) % 1.0, v.z * 6)
b = mio.modifiers.new("chanfro", "BEVEL"); b.width = 0.0015; b.segments = 2; b.limit_method = "ANGLE"
# entalhe para amarrar a linha: um furo passante pequeno no miolo (cilindro escuro rente à superfície)
bpy.ops.mesh.primitive_cylinder_add(radius=0.0022, depth=0.0005, vertices=20)
furo = bpy.context.active_object; furo.name = "Carretel_furo"
for c in list(furo.users_collection): c.objects.unlink(furo)
col.objects.link(furo); furo.parent = car; furo.matrix_parent_inverse.identity()
furo.location = (R + 0.0002, 0, (Y0 + Y1) / 2); furo.rotation_euler = (0, math.pi / 2, 0)
esc = bpy.data.materials.get("Carretel_furo") or bpy.data.materials.new("Carretel_furo"); esc.use_nodes = True
esc.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.015, 0.01, 1)
furo.data.materials.append(esc)
# vista
for a in bpy.context.window_manager.windows[0].screen.areas:
    if a.type == "VIEW_3D":
        s3 = a.spaces[0]; s3.shading.type = "MATERIAL"; s3.overlay.show_overlays = False
        r3 = s3.region_3d; r3.view_perspective = "PERSP"
        from mathutils import Vector
        c = sum((car.matrix_world @ Vector(v) for v in car.bound_box), Vector()) / 8
        r3.view_location = c; r3.view_distance = 0.42
        r3.view_rotation = Vector((0.6, -0.7, 0.35)).normalized().to_track_quat("Z", "Y")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, "cenarios", "Lojas", "Carretel_Vazio.blend"))
print("ok", car.name, len(car.data.polygons), "faces madeira;", len(me.polygons), "faces miolo")

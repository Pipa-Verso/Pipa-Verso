# Trava a recolher_pipa aprovada (05/10/2026), exporta o FBX do clipe e o carretel com manivela para o Unity,
# e mede a posição do carretel em relação à raiz do personagem (o corpo fica parado no clipe).
import bpy, os, shutil, math
from mathutils import Vector, Matrix
sc = bpy.context.scene; arm = bpy.data.objects["Genies"]; car = bpy.data.objects["carretel_manivela"]
old = bpy.data.actions.get("recolher_pipa_APROVADA")
if old: bpy.data.actions.remove(old)
a = bpy.data.actions["recolher_pipa"]; a.name = "recolher_pipa_APROVADA"; a.use_fake_user = True
arm.animation_data.action = a
ca = car.animation_data.action; ca.name = "carretel_recolher_pipa_APROVADA"; ca.use_fake_user = True
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_recolher_aprovada_2026-10-05.blend"))
# ---- medida: centro do tambor e eixo no referencial da raiz (frente F, esquerda L, cima U)
sc.frame_set(0)
O = arm.matrix_world.translation.copy(); O.z = 0
F = (arm.matrix_world @ arm.pose.bones["LeftToeBase"].head - arm.matrix_world @ arm.pose.bones["LeftFoot"].head); F.z = 0; F.normalize()
U = Vector((0, 0, 1)); L = U.cross(F)
M = car.matrix_world
C = M @ Vector((0, 0, 0.049)); eixo = (M.to_3x3() @ Vector((0, 0, 1))).normalized(); man = (M.to_3x3() @ Vector((0, 1, 0))).normalized()
d = C - O
print(f"CENTRO frente {d.dot(F):.4f} esquerda {d.dot(L):.4f} cima {d.dot(U):.4f}")
print(f"EIXO(lado manivela) F {eixo.dot(F):.3f} L {eixo.dot(L):.3f} U {eixo.dot(U):.3f}; MANIVELA q0 F {man.dot(F):.3f} L {man.dot(L):.3f} U {man.dot(U):.3f}")
sc.frame_set(4); man4 = (car.matrix_world.to_3x3() @ Vector((0, 1, 0))).normalized()
print(f"MANIVELA q4 F {man4.dot(F):.3f} U {man4.dot(U):.3f}  (manivela sobe->frente->desce)")
# ---- FBX do clipe
saida = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animacoes\Genies\genies_recolher_pipa.fbx"
mw = arm.matrix_world.copy(); arm.matrix_world.identity()
for o in sc.objects: o.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active = arm
f0, f1 = map(int, a.frame_range); sc.frame_start = f0; sc.frame_end = f1
bpy.ops.export_scene.fbx(filepath=saida, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
arm.matrix_world = mw
print("FBX", saida, f0, f1)
sc.frame_start = 0; sc.frame_end = 17
# ---- carretel com manivela: malha na escala do jogo, centro do tambor na origem, eixo +X = lado da manivela,
#      manivela em +Z no ângulo 0 (Blender); o glTF leva Z para cima (Y)
me = car.data.copy(); me.name = "carretel_manivela_exp"
K = 0.145 / 0.165
R = Matrix((Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0)))).transposed()   # colunas: x->y, y->z, z->x
me.transform(R.to_4x4() @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0, -0.049)))
ob = bpy.data.objects.new("carretel_manivela", me); sc.collection.objects.link(ob)
for o in sc.objects: o.select_set(False)
ob.select_set(True); bpy.context.view_layer.objects.active = ob
pasta = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Acessorios\carretel_manivela"
os.makedirs(pasta, exist_ok=True)
bpy.ops.export_scene.gltf(filepath=os.path.join(pasta, "carretel_manivela.glb"), export_format='GLB', use_selection=True, export_animations=False)
bpy.data.objects.remove(ob, do_unlink=True); bpy.data.meshes.remove(me)
print("GLB ok")

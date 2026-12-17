# 18/10/2026 — Manual, nose manual e casper no formato do player novo (vm_*). O shape do nose manual entrava 5 cm no chão e o do
# casper 2 cm (ninguém media): em cada quadro o conjunto inteiro (boneco + shape, rígido) sobe/desce até o vértice mais baixo da
# MALHA do shape (rodas/tail) ficar no chão real (0,3 mm). No casper o pé da frente segura o nose POR BAIXO (dedos sob o nose):
# ele não conta como "pé sobre o shape" (sem_folga).
import bpy
from mathutils import Vector, Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
MS = [o for o in SK.children_recursive if o.type == 'MESH']
G0 = Matrix.Translation(Vector((4.0, 48.09960174560547, 0.0)))


def zmin():
    dg = bpy.context.evaluated_depsgraph_get(); z = 9.0
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; z = min(z, min((M @ v.co).z for v in me.vertices)); ev.to_mesh_clear()
    return z


for nome in ("manual", "nose_manual", "casper"):
    a = bpy.data.actions["mn_" + nome]; b = bpy.data.actions["mn_" + nome + "_skate"]; N = int(a.frame_range[1]) + 1
    G.matrix_world = G0; G.animation_data.action = a; SK.animation_data.action = b; Ms = []; dz = []
    for f in range(N):
        sc.frame_set(f); upd(); d = CHAO + 0.0003 - zmin(); Ms.append(SK.matrix_world.copy()); dz.append(d)
    for x in ("vm_" + nome, "vm_" + nome + "_skate"):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    va = a.copy(); va.name = "vm_" + nome; va.use_fake_user = True; vb = bpy.data.actions.new("vm_" + nome + "_skate"); vb.use_fake_user = True
    G.animation_data.action = va; SK.animation_data.action = vb
    for f in range(N):
        X = Matrix.Translation(Vector((0, 0, dz[f])))
        G.matrix_world = X @ G0; SK.matrix_world = X @ Ms[f]
        G.keyframe_insert('location', frame=f); G.keyframe_insert('rotation_euler', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    va['manobra'] = nome
    if 'pe_por_baixo' in a: va['pe_por_baixo'] = list(a['pe_por_baixo'])     # casper: pé da frente segura o nose por baixo
    if 'sem_folga' in va: del va['sem_folga']
    print(f"vm_{nome}: {N} q | conjunto subiu {min(dz) * 1000:.0f}..{max(dz) * 1000:.0f} mm para o shape encostar no chão")
G.animation_data.action = None; SK.animation_data.action = None; G.matrix_world = G0
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

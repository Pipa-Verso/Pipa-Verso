# Centraliza cada falange do Digo_genies no centro dos vértices do dedo da malha (sem mudar a orientação do osso)
# e refaz os pesos dos dedos (dedos_digo.py). Duas passadas.
import bpy
from mathutils import Vector
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
DED = ("Thumb", "Index", "Middle", "Ring", "Pinky")
FALANGES = [f"{L}Hand{d}{k}" for L in ("Left", "Right") for d in DED for k in (1, 2, 3)]
SCRIPT_PESOS = r"D:\Pipa Verse\Pipa-Verse\tools\digo_bike\dedos_digo.py"

def zerar_pesos():
    gi = {g.index: g for g in C.vertex_groups}
    for L in ("Left", "Right"):
        mao = C.vertex_groups[f"{L}Hand"]; dg = [C.vertex_groups[n] for n in FALANGES if n.startswith(L) and n in C.vertex_groups]
        idx = {g.index for g in dg}
        for v in C.data.vertices:
            s = sum(g.weight for g in v.groups if g.group in idx)
            if s <= 0: continue
            h = next((g.weight for g in v.groups if g.group == mao.index), 0.0)
            mao.add([v.index], min(1.0, h + s), 'REPLACE')
            for g in dg: g.remove([v.index])

area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
for passada in (1, 2):
    N.data.pose_position = 'REST'; bpy.context.view_layer.update()
    gi = {g.index: g.name for g in C.vertex_groups}
    soma = {n: [Vector(), 0] for n in FALANGES}
    for v in C.data.vertices:
        if not v.groups: continue
        n = gi[max(v.groups, key=lambda x: x.weight).group]
        if n in soma: soma[n][0] += C.matrix_world @ v.co; soma[n][1] += 1
    desl = {}
    for n, (s, c) in soma.items():
        if c < 5: continue
        b = N.data.bones[n]; h = N.matrix_world @ b.head_local; u = (N.matrix_world.to_3x3() @ (b.tail_local - b.head_local)).normalized()
        cen = s / c; d = cen - h; desl[n] = d - u * d.dot(u)
    for o in bpy.context.selected_objects: o.select_set(False)
    N.select_set(True); bpy.context.view_layer.objects.active = N
    with bpy.context.temp_override(window=win, area=area, active_object=N, object=N):
        bpy.ops.object.mode_set(mode='EDIT')
        inv = N.matrix_world.inverted().to_3x3()
        for e in N.data.edit_bones:
            base = next((n for n in desl if e.name == n or e.name == n + "Bind"), None)
            if base is None: continue
            dl = inv @ desl[base]; r = e.roll
            e.head += dl; e.tail += dl; e.roll = r
        bpy.ops.object.mode_set(mode='OBJECT')
    print("passada", passada, "deslocamento máx (mm):", round(max(v.length for v in desl.values()) * 1000, 1))
    zerar_pesos()
    exec(open(SCRIPT_PESOS, encoding="utf-8").read(), {"__name__": "x"})
N.data.pose_position = 'POSE'; bpy.context.view_layer.update()

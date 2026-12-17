# Passo 1 (Digo novo, 09/10): escala o Digo.glb para o tamanho do Digo atual (1,62 m; mesmas proporções) e monta o esqueleto
# de pose T (cópia do Digo_rig antigo, 24 ossos) com cada articulação CENTRADA na seção da malha nova.
import bpy, sys, importlib, numpy as np
from mathutils import Vector, Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
N = bpy.data.objects["Digo_novo_malha"]; D = bpy.data.objects["Digo_rig"]; C = bpy.data.objects["char1.001"]
# --- escala uniforme e encaixe no lugar do antigo
cv = np.array([tuple(C.matrix_world @ v.co) for v in C.data.vertices]); cmin, cmax = cv.min(0), cv.max(0)
N.matrix_world = Matrix.Identity(4); bpy.context.view_layer.update()
nv = np.empty(len(N.data.vertices) * 3); N.data.vertices.foreach_get("co", nv); nv = nv.reshape(-1, 3)
s = (cmax[2] - cmin[2]) / (nv[:, 2].max() - nv[:, 2].min())
nv = nv * s; d = np.array([(cmin[0] + cmax[0]) / 2 - (nv[:, 0].min() + nv[:, 0].max()) / 2, (cmin[1] + cmax[1]) / 2 - (nv[:, 1].min() + nv[:, 1].max()) / 2, cmin[2] - nv[:, 2].min()])
nv = nv + d
N.data.vertices.foreach_set("co", nv.ravel()); N.data.update()
print("escala", round(s, 4), "desloc", d.round(3), "novo min", nv.min(0).round(3), "max", nv.max(0).round(3), "| antigo min", cmin.round(3), "max", cmax.round(3))
# --- mapa antigo→novo por eixo (caixas) e centragem na seção
lo, hi = nv.min(0), nv.max(0)
def mapa(p): p = np.array(p); return lo + (p - cmin) / (cmax - cmin) * (hi - lo)
def meio(pts, eixos):
    r = {}
    for e in eixos: r[e] = (pts[:, e].min() + pts[:, e].max()) / 2
    return r
BRACO = {"LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand"}
PERNA = {"LeftLeg", "LeftFoot", "RightLeg", "RightFoot"}
def centrar(nome, p):
    p = p.copy()
    if nome in BRACO or nome.endswith("HandFim"):
        m = (np.abs(nv[:, 0] - p[0]) < 0.006) & (np.abs(nv[:, 2] - p[2]) < 0.13) & (np.sign(nv[:, 0]) == np.sign(p[0]))
        if m.sum() > 20: c = meio(nv[m], (1, 2)); p[1], p[2] = c[1], c[2]
    elif nome in PERNA:
        m = (np.abs(nv[:, 2] - p[2]) < 0.006) & (np.abs(nv[:, 0] - p[0]) < 0.14) & (np.sign(nv[:, 0]) == np.sign(p[0])) & (np.abs(nv[:, 0]) > 0.015)
        if m.sum() > 20: c = meio(nv[m], (0, 1)); p[0], p[1] = c[0], c[1]
    return p
heads = {}
for b in D.data.bones:
    heads[b.name] = centrar(b.name, mapa(D.matrix_world @ b.head_local))
fim = {}
for L in ("Left", "Right"):
    fim[f"{L}Hand"] = centrar(f"{L}HandFim", mapa(D.matrix_world @ D.data.bones[f"{L}Hand"].tail_local))
FILHO = {"Hips": "Spine", "Spine": "Spine1", "Spine1": "Spine2", "Spine2": "Neck", "Neck": "Head"}
for L in ("Left", "Right"):
    FILHO.update({f"{L}UpLeg": f"{L}Leg", f"{L}Leg": f"{L}Foot", f"{L}Foot": f"{L}ToeBase", f"{L}Shoulder": f"{L}Arm", f"{L}Arm": f"{L}ForeArm", f"{L}ForeArm": f"{L}Hand"})
# --- esqueleto novo
R = bpy.data.objects.get("Digo_novo_rig")
if R: bpy.data.objects.remove(R, do_unlink=True)
R = D.copy(); R.data = D.data.copy(); R.name = "Digo_novo_rig"; R.data.name = "Digo_novo_rig"; R.animation_data_clear(); R.parent = None; R.matrix_world = Matrix.Identity(4)
col = bpy.data.collections["Digo_novo"]
for c in list(R.users_collection): c.objects.unlink(R)
col.objects.link(R)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, R.name)); o.select_set(False)
R.select_set(True); bpy.context.view_layer.objects.active = R
with bpy.context.temp_override(window=win, area=area, active_object=R, object=R):
    bpy.ops.object.mode_set(mode='EDIT')
    for e in R.data.edit_bones:
        velho_t = mapa(D.matrix_world @ D.data.bones[e.name].tail_local); velho_h = mapa(D.matrix_world @ D.data.bones[e.name].head_local)
        h = heads[e.name]
        t = heads[FILHO[e.name]] if e.name in FILHO else (fim[e.name] if e.name in fim else h + (velho_t - velho_h))
        rolo = e.roll; e.head = Vector(h); e.tail = Vector(t); e.roll = rolo
    bpy.ops.object.mode_set(mode='OBJECT')
for n in ("LeftArm", "LeftForeArm", "LeftHand", "LeftLeg", "LeftFoot", "Head", "Hips"):
    print(n, "antes(mapa)", mapa(D.matrix_world @ D.data.bones[n].head_local).round(3), "centrado", heads[n].round(3))
R.show_in_front = True; R.data.display_type = 'STICK'
bpy.context.view_layer.update()
foto_lib.foto("01_rig_frente", (0, 0, 0.82), 2.6, 0, 0, 'MATERIAL')
foto_lib.foto("01_rig_lado", (0, 0, 0.82), 2.6, 90, 0, 'MATERIAL')

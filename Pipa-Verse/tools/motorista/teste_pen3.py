import bpy
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
G = g["G"]; G.animation_data.action = None
for o in [G] + list(g["PECA"].values()):
    for t in o.animation_data.nla_tracks: t.mute = True
for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca"):
    o = g["PECA"][k]
    if o.animation_data: o.animation_data.action = None
g["colocar_pe_sem_entrar"] = g["colocar_pe"]
g["quadro"](0.5, g["CLIPES"]["frear_chevette"][1](30))
o = g["PECA"]["Pedal_Freio"]; print("caixa sapata freio (local):", [round(x, 3) for x in g["CAIXA"]["Pedal_Freio"]])
vs = [v.co for v in o.data.vertices]; print("pedal local x", round(min(v.x for v in vs), 3), round(max(v.x for v in vs), 3), "y", round(min(v.y for v in vs), 3), round(max(v.y for v in vs), 3), "z", round(min(v.z for v in vs), 3), round(max(v.z for v in vs), 3))
CORPO = g["CORPO"]; dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
inv = o.matrix_world.inverted(); pts = [inv @ (M @ me.vertices[i].co) for i in g["VPE"]["Right"]]; ev.to_mesh_clear()
perto = sorted(pts, key=lambda q: (Vector((q.x, 0, q.z)) - Vector((0.017, 0, -0.14))).length)[:12]
for q in perto: print("  pé (local do pedal)", tuple(round(x, 3) for x in q))
print("vértices do pé:", len(pts))
O = g["O"]
dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh()
pw = [M @ me.vertices[i].co for i in g["VPE"]["Right"]]; ev.to_mesh_clear()
cm = sum(pw, Vector()) / len(pw)
print("média malha pé dir (rel O)", tuple(round(x, 3) for x in cm - O), "osso RightToeBase", tuple(round(x, 3) for x in g["P"]("RightToeBase") - O), "RightFoot", tuple(round(x, 3) for x in g["P"]("RightFoot") - O))
print("CORPO pai", CORPO.parent.name if CORPO.parent else None, "modificadores", [(m.type, getattr(m, 'object', None) and m.object.name) for m in CORPO.modifiers])

for o in [G] + list(g["PECA"].values()):
    for t in o.animation_data.nla_tracks: t.mute = False
b, n = g["ponto_sapata"]("Pedal_Freio"); print("sapata freio (rel O)", tuple(round(x, 3) for x in b - O), "pedal origem", tuple(round(x, 3) for x in o.matrix_world.translation - O), "raiz carro", tuple(round(x, 3) for x in o.parent.matrix_world.translation - O))
cal, bola = g["pe_no_pedal"]("Right", "Pedal_Freio"); print("alvo calcanhar", tuple(round(x, 3) for x in cal - O), "bola", tuple(round(x, 3) for x in bola - O))

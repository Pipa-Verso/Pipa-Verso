import bpy, os, json
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
bpy.app.driver_namespace["clipes_motorista"] = ["__nenhum__"]
g = {"__name__": "__x__", "bpy": bpy}; exec(compile(open(D + r"\dirigir_clipes.py", encoding="utf-8").read(), "dc", "exec"), g)
bpy.app.driver_namespace["clipes_motorista"] = None
G = g["G"]; O = g["O"]; P = g["P"]
for o in [G] + list(g["PECA"].values()):
    if o.animation_data:
        o.animation_data.action = None
        for t in o.animation_data.nla_tracks: t.mute = True
CARRO = g["CARRO"]; c = CARRO.lower()
est = g["CLIPES"][f"dirigir_{c}"][1](0); g["quadro"](0.0, est)
for l in ("Left", "Right"): print(l, "tornozelo %.1f" % g["flexao"](l), "mão-aro: nó dedo médio", tuple(round(x, 3) for x in P(l + "HandMiddle1") - O))
print("quadril", tuple(round(x, 3) for x in P("Hips") - O), "ombro D", tuple(round(x, 3) for x in P("RightArm") - O))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; rv = sp.region_3d; sp.lens = 35
X = g["C"]["quadril"][0]; Y = g["C"]["quadril"][1]; Z = g["C"]["quadril"][2]
for nome, loc, dist, dd in (("lado", (X, Y - 0.25, Z - 0.1), 2.6, (1, 0.25, 0.3)), ("frente", (X, Y - 0.3, Z), 2.4, (0.15, -1, 0.35))):
    rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dd).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(D, "fotos", f"previa_{c}_{nome}.png"))

bpy.app.driver_namespace["tag_foto"] = "cheve"
exec(compile(open(D + r"\foto_maos.py", encoding="utf-8").read(), "fm", "exec"), {"__name__": "__x__", "bpy": bpy})

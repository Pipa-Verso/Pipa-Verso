# Escala real e frente para +Y em todos: Fusca 4,07 m (VW 1300), Chevette 4,12 m (já certo), Kia Sportage 4,66 m (NQ5),
# ônibus Caio Apache Vip IV como veio (10,5 m; pneu 1,04 m = 275/80R22.5). Lixo: placa de vidro solta do ônibus (48 x 107 m).
import bpy, math
from mathutils import Matrix, Vector
bpy.data.batch_remove(ids=[bpy.data.objects["Object_11.001"]])
CONF = {"Fusca": (4.07, 0.0, 0.0), "Chevette": (4.12, math.pi, 8.0), "Kia": (4.66, -math.pi / 2, 16.0), "Onibus": (None, 0.0, 26.0)}
for nome, (compr, giro, x) in CONF.items():
    obs = [o for o in bpy.data.collections[nome].all_objects if o.type == 'MESH']
    def caixa():
        cs = [v.co for o in obs for v in o.data.vertices]
        return Vector([min(c[k] for c in cs) for k in range(3)]), Vector([max(c[k] for c in cs) for k in range(3)])
    mn, mx = caixa(); c0 = (mn + mx) / 2
    R = Matrix.Rotation(giro, 4, 'Z') @ Matrix.Translation(Vector((-c0.x, -c0.y, -mn.z)))
    for o in obs: o.data.transform(R)
    mn, mx = caixa()
    s = compr / (mx.y - mn.y) if compr else 1.0
    c0 = (mn + mx) / 2
    M = Matrix.Translation(Vector((x, 0, 0))) @ Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation(Vector((-c0.x, -c0.y, -mn.z)))
    for o in obs: o.data.transform(M)
    mn, mx = caixa()
    print(nome, "escala %.3f" % s, "tamanho final", tuple(round(v, 2) for v in mx - mn))
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
rv = a.spaces.active.region_3d
rv.view_location = Vector((13, 0, 1.2)); rv.view_distance = 30; rv.view_rotation = Vector((0.55, -0.7, 0.35)).normalized().to_track_quat('Z', 'Y')
with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\carros\f_norm.png")
bpy.ops.wm.save_mainfile()

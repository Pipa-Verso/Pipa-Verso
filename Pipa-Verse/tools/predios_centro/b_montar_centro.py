# [19/10/2026] Blender (fila_predios): monta o Centro para aprovação — prédios novos (limpos/) na posição de
# distribuicao.json; lotes antigos que ficam = caixas cinza; protegidos (lojas com interior etc.) = caixas rosa; chão.
# Unity (x, y, z) → Blender (−x, −z, y); giro Unity θ → Blender Z = −θ. Fotos aéreas em fotos_centro/. Salva Centro_predios_novos.blend.
import bpy, os, json, math
D = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro"
L = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios\limpos"
BL = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios\Centro_predios_novos.blend"
F = os.path.join(D, "fotos_centro"); os.makedirs(F, exist_ok=True)
dist = json.load(open(os.path.join(D, "distribuicao.json"), encoding="utf8"))
Q = {x["nome"]: x for x in json.load(open(os.path.join(D, "predios_q.json"), encoding="utf8"))}
bpy.data.batch_remove(list(bpy.data.objects))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
bpy.ops.outliner.orphans_purge(do_recursive=True)
def col(n):
    c = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(c); return c
def mat(n, cor):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.diffuse_color = cor; return m
cn, ca, cp = col("Predios_novos"), col("Lotes_antigos_ficam"), col("Lotes_protegidos")
def caixa(nome, x, c, cor):
    mn, mx = x["min"], x["max"]
    bpy.ops.mesh.primitive_cube_add(size=1, location=(-(mn[0] + mx[0]) / 2, -(mn[2] + mx[2]) / 2, (mn[1] + mx[1]) / 2))
    o = bpy.context.object; o.name = nome; o.scale = (mx[0] - mn[0], mx[2] - mn[2], mx[1] - mn[1]); o.data.materials.append(cor)
    for cc in o.users_collection: cc.objects.unlink(o)
    c.objects.link(o)
for n in dist["lotes_antigos_que_ficam"]: caixa(n, Q[n], ca, mat("antigo", (0.55, 0.55, 0.55, 1)))
for n in dist["protegidos"]: caixa(n, Q[n], cp, mat("protegido", (1, 0.6, 0.6, 1)))
xs = [q["min"][0] for q in Q.values() if "Bairro_Centro/" in q["caminho"]] + [q["max"][0] for q in Q.values() if "Bairro_Centro/" in q["caminho"]]
zs = [q["min"][2] for q in Q.values() if "Bairro_Centro/" in q["caminho"]] + [q["max"][2] for q in Q.values() if "Bairro_Centro/" in q["caminho"]]
bpy.ops.mesh.primitive_plane_add(size=1, location=(-(min(xs) + max(xs)) / 2, -(min(zs) + max(zs)) / 2, 0))
chao = bpy.context.object; chao.name = "Chao_ref"; chao.scale = (max(xs) - min(xs) + 40, max(zs) - min(zs) + 40, 1); chao.data.materials.append(mat("chao", (0.35, 0.37, 0.33, 1)))
for p in dist["plano"]:
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(L, p["modelo"] + ".glb"))
    novos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new("NOVO_" + p["modelo"][:50], None); cn.objects.link(raiz)
    for o in novos:
        for cc in list(o.users_collection): cc.objects.unlink(o)
        cn.objects.link(o)
        if o.parent is None: o.parent = raiz
    raiz.location = (-p["x"], -p["z"], 0); raiz.rotation_euler = (0, 0, math.radians(-p["giro"]))
bpy.ops.wm.save_as_mainfile(filepath=BL)
# fotos aéreas pela viewport (texturas)
win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == "VIEW_3D")
reg = next(r for r in area.regions if r.type == "WINDOW"); sp = area.spaces.active
sp.shading.type = "SOLID"; sp.shading.color_type = "TEXTURE"; sp.shading.light = "STUDIO"; sp.overlay.show_overlays = False; sp.clip_end = 5000
sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
cx, cy = -(min(xs) + max(xs)) / 2, -(min(zs) + max(zs)) / 2
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 28; cam.data.clip_end = 5000
from mathutils import Vector
for nome, off in [("aerea_sul", (0, -330, 260)), ("aerea_leste", (-330, 0, 260)), ("aerea_norte", (0, 330, 260)), ("aerea_oeste", (330, 0, 260))]:
    cam.location = (cx + off[0], cy + off[1], off[2]); cam.rotation_euler = (Vector((cx, cy, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sp.region_3d.view_perspective = "CAMERA"
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=False, view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(F, nome + ".jpg"))
print("montado", len(dist["plano"]))

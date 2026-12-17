# Monta Malha_Viaria.blend (07/10/2026): a malha viária aprovada (tools/malha/malha.json, de geometria.py) + bairros na
# posição nova como referência (retângulos com o nome) + grama. Só para ver/aprovar no Blender; o Unity recebe a malha depois.
import bpy, bmesh, json, math, random
from mathutils import Vector
J = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\malha.json"))
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
def mat(nome, cor, rug=0.8):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug
    m.diffuse_color = (*cor, 1); return m
MATS = {"asfalto": mat("asfalto", (0.05, 0.05, 0.055), 0.9), "calcada": mat("calcada", (0.55, 0.52, 0.47)),
        "grama_canteiro": mat("grama_canteiro", (0.13, 0.28, 0.08)), "tinta_branca": mat("tinta_branca", (0.85, 0.85, 0.83), 0.6),
        "grama": mat("grama", (0.16, 0.24, 0.07)), "lote": mat("lote", (0.45, 0.4, 0.33)), "predio": mat("predio_novo", (0.85, 0.72, 0.55), 0.7), "bairro": mat("bairro_ref", (0.62, 0.52, 0.38)), "bairro_hoje": mat("bairro_hoje", (0.6, 0.12, 0.1)),
        "asfalto_bairro": mat("asfalto_bairro", (0.012, 0.02, 0.07), 0.9), "tinta_amarela": mat("tinta_amarela", (0.85, 0.55, 0.02), 0.6),
        "predio_recuado": mat("predio_recuado", (0.9, 0.45, 0.1), 0.7)}      # ruas internas: mesmo azul-escuro do asfalto dos bairros
def col(n):
    c = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(c); return c
cm = col("Malha_Viaria"); cr = col("Bairros_novos_ref"); ch = col("Bairros_hoje_ref"); ca = col("Arvores_ref")
for nome, m in J.items():
    if nome.startswith("_"): continue
    me = bpy.data.meshes.new(nome); me.from_pydata(m["v"], [], m["t"]); me.update()
    me.materials.append(MATS[m["mat"]]); o = bpy.data.objects.new(nome, me); cm.objects.link(o)
    print(nome, len(me.polygons), "faces")
# grama da cidade
bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1)
me = bpy.data.meshes.new("Grama_ref"); bm.to_mesh(me); bm.free(); me.materials.append(MATS["grama"])
g = bpy.data.objects.new("Grama_ref", me); cm.objects.link(g); g.location = (397, 214, -0.12); g.scale = (700, 420, 1)
# bairros: vista de cima REAL de cada um (ortofoto tirada do Unity: tools/malha/orto/<bairro>_c.jpg), na posição nova
import os
ORTO = r"D:\Pipa Verse\Pipa-Verse\tools\malha\orto"
for nome, r in J["_bairros_novos"].items():
    img = bpy.data.images.load(os.path.join(ORTO, nome + "_a.png"), check_existing=True)
    img.reload()                                                       # sempre a versão do disco (orto_recorte.py muda o arquivo)
    m = bpy.data.materials.new("Orto_" + nome); m.use_nodes = True; nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]
    tx = nt.nodes.new("ShaderNodeTexImage"); tx.image = img; tx.interpolation = 'Cubic'
    nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 1.0
    nt.links.new(tx.outputs["Alpha"], bsdf.inputs["Alpha"])          # grama do Unity fora do bairro recortada (orto_recorte.py)
    try: m.blend_method = 'CLIP'
    except Exception: pass
    me = bpy.data.meshes.new("Bairro_" + nome)
    me.from_pydata([(r[0], r[2], 0.0), (r[1], r[2], 0.0), (r[1], r[3], 0.0), (r[0], r[3], 0.0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new()
    for li, c in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)]): uv.data[li].uv = c
    me.materials.append(m); o = bpy.data.objects.new("Bairro_" + nome, me); cr.objects.link(o)
# árvores (marcador simples)
bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=2.2)
me = bpy.data.meshes.new("Copa"); bm.to_mesh(me); bm.free(); me.materials.append(MATS["grama_canteiro"])
for i, (x, y) in enumerate(J["_arvores"]):
    o = bpy.data.objects.new(f"Arvore_{i:03d}", me); ca.objects.link(o); o.location = (x, y, 4.0)
# prédios recuados (posição nova, caixa baixa laranja) — o original está na ortofoto
cp_ = col("Predios_recuados")
for i, pol in enumerate(J.get("_predios_recuados_pol", [])):
    bm = bmesh.new(); vs = [bm.verts.new((x, y, 0.2)) for x, y in pol[:-1]]; f = bm.faces.new(vs); bm.normal_update()
    bmesh.ops.extrude_face_region(bm, geom=[f]); top = [v for v in bm.verts if v not in vs]
    for v in top: v.co.z = 4.0
    me = bpy.data.meshes.new(f"Recuado_{i}"); bm.to_mesh(me); bm.free(); me.materials.append(MATS["predio_recuado"])
    cp_.objects.link(bpy.data.objects.new(J["_predios_recuados"][i][0], me))
# sinalização vertical (CONTRAN): R-1, R-2, R-19 e semáforo — modelos simples instanciados
cs_ = col("Sinalizacao_vertical")
def mt(n, c, em=0.0):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*c, 1); m.diffuse_color = (*c, 1)
    if em: b.inputs["Emission Color"].default_value = (*c, 1); b.inputs["Emission Strength"].default_value = em
    return m
M_POSTE, M_VERM, M_BRANCO, M_PRETO = mt("placa_poste", (0.35, 0.35, 0.36)), mt("placa_vermelho", (0.75, 0.03, 0.03)), mt("placa_branco", (0.92, 0.92, 0.9)), mt("placa_preto", (0.02, 0.02, 0.02))
M_LUZ = [mt("sem_verm", (1, 0.05, 0.02), 3), mt("sem_amar", (1, 0.6, 0.0), 0.3), mt("sem_verde", (0.1, 1, 0.3), 0.3)]
def placa_malha(nome, tipo, valor=None):
    """placa virada para +Y local (frente = +Y), poste na origem"""
    bm = bmesh.new()
    def disco(n, r, y, z0, rot0=0.0):
        vs = [bm.verts.new((r * math.cos(rot0 + 2 * math.pi * k / n), y, z0 + r * math.sin(rot0 + 2 * math.pi * k / n))) for k in range(n)]; return bm.faces.new(vs if y > 0 else vs[::-1])
    bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.04, radius2=0.04, depth=3.4 if tipo == "semaforo" else 2.6, matrix=__import__("mathutils").Matrix.Translation((0, 0, 1.7 if tipo == "semaforo" else 1.3)))
    for f in bm.faces: f.material_index = 0
    if tipo == "R-1":
        f = disco(8, 0.40, 0.06, 2.5, math.pi / 8); f.material_index = 2; f = disco(8, 0.34, 0.065, 2.5, math.pi / 8); f.material_index = 1
    elif tipo == "R-2":
        vs = [bm.verts.new((x, 0.06, z)) for x, z in [(-0.45, 2.75), (0.45, 2.75), (0.0, 1.97)]]; bm.faces.new(vs).material_index = 1
        vs = [bm.verts.new((x, 0.065, z)) for x, z in [(-0.33, 2.69), (0.33, 2.69), (0.0, 2.12)]]; bm.faces.new(vs).material_index = 2
    elif tipo == "R-19":
        f = disco(32, 0.40, 0.06, 2.5); f.material_index = 1; f = disco(32, 0.32, 0.065, 2.5); f.material_index = 2
    elif tipo == "semaforo":
        bmesh.ops.create_cube(bm, size=1.0, matrix=__import__("mathutils").Matrix.Diagonal((0.32, 0.25, 0.95, 1)) @ __import__("mathutils").Matrix.Translation((0, 0.3, 3.55 / 0.95)))
        for f in bm.faces:
            if f.material_index == 0 and f.calc_center_median().z > 3.0: f.material_index = 3
        for k, zz in enumerate((3.85, 3.55, 3.25)):
            f = disco(16, 0.10, 0.20, zz); f.material_index = 4 + k
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for m in (M_POSTE, M_VERM, M_BRANCO, M_PRETO, *M_LUZ): me.materials.append(m)
    return me
MODELOS = {t: placa_malha("Modelo_" + t, t) for t in ("R-1", "R-2", "R-19", "semaforo")}
TEXTOS = {}
def texto(txt, cor):
    if txt in TEXTOS: return TEXTOS[txt]
    cu = bpy.data.curves.new("Txt_" + txt, "FONT"); cu.body = txt; cu.size = 0.30 if len(txt) > 2 else 0.36; cu.align_x = "CENTER"; cu.align_y = "CENTER"; cu.extrude = 0.0
    cu.materials.append(cor); TEXTOS[txt] = cu; return cu
for i, s_ in enumerate(J.get("_sinais", [])):
    t = s_["tipo"]; ox, oy = s_["olha"]; ang = math.atan2(oy, ox) - math.pi / 2
    o = bpy.data.objects.new(f"{t}_{i:03d}", MODELOS[t]); cs_.objects.link(o); o.location = (s_["pos"][0], s_["pos"][1], s_.get("z", 0.02)); o.rotation_euler = (0, 0, ang)
    if t in ("R-1", "R-19"):
        tx = bpy.data.objects.new(f"{t}_{i:03d}_txt", texto("PARE" if t == "R-1" else str(s_["valor"]), M_BRANCO if t == "R-1" else M_PRETO)); cs_.objects.link(tx)
        tx.parent = o; tx.location = (0, 0.07, 2.5); tx.rotation_euler = (math.pi / 2, 0, math.pi); tx.scale = (0.7, 0.7, 0.7) if t == "R-1" else (1, 1, 1)
print("sinais:", len(J.get("_sinais", [])), "| recuados:", len(J.get("_predios_recuados_pol", [])))
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Malha_Viaria.blend")
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; sp = a.spaces.active
sp.shading.type = 'MATERIAL'; sp.clip_end = 5000; rv = sp.region_3d; rv.view_perspective = 'ORTHO'
rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Vector((0, 0, 1)).to_track_quat('Z', 'Y')
print("Malha_Viaria.blend salvo")

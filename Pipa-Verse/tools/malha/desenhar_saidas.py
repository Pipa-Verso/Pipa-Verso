# Desenha no Malha_Viaria.blend as ruas internas dos bairros (asfalto real, posição nova) e as saídas na borda:
# verde = ligada a uma avenida; vermelho = sem ligação; laranja = ligação chegando onde não há rua. (07/10/2026)
import bpy, bmesh, json, math
from mathutils import Vector
S = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\saidas.json", encoding="utf-8"))
def mat(nome, cor):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*cor, 1); m.diffuse_color = (*cor, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (*cor, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 0.6; return m
M_RUA = mat("rua_bairro", (0.10, 0.12, 0.22)); M_OK = mat("saida_ok", (0.05, 0.85, 0.15))
M_NAO = mat("saida_sem", (0.95, 0.05, 0.05)); M_SOLTA = mat("ligacao_solta", (1.0, 0.5, 0.0)); M_ISO = mat("entrada_isolada", (1.0, 0.9, 0.0))
c = bpy.data.collections.get("Saidas_bairros")
if c:
    for o in list(c.objects): bpy.data.objects.remove(o)
else:
    c = bpy.data.collections.new("Saidas_bairros"); bpy.context.scene.collection.children.link(c)
for n, m in S["malhas"].items():
    me = bpy.data.meshes.new("Ruas_" + n); me.from_pydata([(x, y, 0.3) for x, y in m["v"]], [], m["t"]); me.update()
    me.materials.append(M_RUA); o = bpy.data.objects.new("Ruas_" + n, me); c.objects.link(o)
def disco(nome, p, mt, r=7.0):
    bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=24, radius=r)
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free(); me.materials.append(mt)
    o = bpy.data.objects.new(nome, me); c.objects.link(o); o.location = (p[0], p[1], 0.6)
    t = bpy.data.curves.new(nome + "_txt", 'FONT'); t.size = 9; t.align_x = 'CENTER'; t.align_y = 'CENTER'
    t.body = nome.split("_", 1)[1]; to = bpy.data.objects.new(nome + "_txt", t); c.objects.link(to); to.location = (p[0], p[1] + r + 6, 0.7)
    to.data.materials.append(mt)
i = 0
for s in S["saidas"]:
    i += 1
    if s.get("isolada"): disco("S%02d_entrada sem rua por dentro" % i, s["p"], M_ISO)
    else: disco("S%02d_%s" % (i, "ok" if s["conectada"] else "SEM LIGACAO"), s["p"], M_OK if s["conectada"] else M_NAO)
for s in S["ligacoes_soltas"]:
    i += 1; disco("L%02d_ligacao sem rua" % i, s["p"], M_SOLTA)
bpy.ops.wm.save_mainfile()
print("desenhado:", len(S["malhas"]), "bairros,", len(S["saidas"]), "saídas,", len(S["ligacoes_soltas"]), "ligações soltas")

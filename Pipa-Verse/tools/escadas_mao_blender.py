# Escadas de agarrar (01/10/2026): escada vertical de vergalhão pintado presa na parede, que acaba RENTE à laje
# (as laterais terminam no piso da laje; último degrau 25 cm abaixo dele), igual à escada da animação aprovada.
# Laterais: tubo de 2 cm de raio a 0,22 m do centro; degraus: tubo de 1,5 cm a cada 25 cm (contados da laje para baixo);
# degraus a 18 cm da parede; mãos-francesas até a parede a cada ~1,5 m; sapatas no chão.
# Lê tools/escadas_mao_plano.json (EscadasMaoPlanejar no Unity). Coordenadas: Blender (X, Y, Z) = Unity (x, z, y).
# Saída: Cenario/blender_revisao/escadas_mao.blend + Cenario/EscadasMao/escada_mao_<id>.bytes (espaço Unity).
import bpy, bmesh, json, os, math, struct
from mathutils import Vector, Matrix

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PLANO = json.load(open(os.path.join(RAIZ, "tools", "escadas_mao_plano.json"), encoding="utf-8-sig"))
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
SAIDA = os.path.join(UNI, "Cenario", "EscadasMao"); os.makedirs(SAIDA, exist_ok=True)
BLEND = os.path.join(UNI, "Cenario", "blender_revisao", "escadas_mao.blend")

def B(p): return Vector((p[0], p[2], p[1]))          # Unity (x, y, z) -> Blender
def U(x, y, z): return Vector((x, y, z))

def mat(nome, cor, rug, met):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.diffuse_color = (*cor, 1); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf: bsdf.inputs["Base Color"].default_value = (*cor, 1); bsdf.inputs["Roughness"].default_value = rug; bsdf.inputs["Metallic"].default_value = met
    return m

def tubo(bm, p0, p1, r, lados=10):
    """tubo redondo entre dois pontos (Unity)"""
    a, b = B(p0), B(p1); d = b - a
    if d.length < 1e-4: return
    ret = bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=r, radius2=r, depth=d.length)
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) * 0.5) @ rot, verts=ret["verts"])

def caixa(bm, c, ex, ey, ez, ax, ay, az):
    vs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                vs.append(bm.verts.new(B(c + ax * (sx * ex) + ay * (sy * ey) + az * (sz * ez))))
    for q in [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]:
        try: bm.faces.new([vs[i] for i in q])
        except ValueError: pass

def gravar(ob, arq):
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).to_mesh(); me.calc_loop_triangles()
    vs, ns, tris = [], [], []
    for lt in me.loop_triangles:
        base = len(vs)
        for li in reversed(lt.loops):
            v = me.vertices[me.loops[li].vertex_index].co
            nn = me.corner_normals[li].vector if hasattr(me, "corner_normals") else me.loops[li].normal
            w = ob.matrix_world @ v; nw = (ob.matrix_world.to_3x3() @ nn).normalized()
            vs.append((w.x, w.z, w.y)); ns.append((nw.x, nw.z, nw.y))
        tris += [base, base + 1, base + 2]
    with open(arq, "wb") as fh:
        fh.write(struct.pack("<ii", len(vs), len(tris)))
        for v in vs: fh.write(struct.pack("<3f", *v))
        for n in ns: fh.write(struct.pack("<3f", *n))
        fh.write(struct.pack("<%di" % len(tris), *tris))
    ob.evaluated_get(dg).to_mesh_clear()

for _o in list(bpy.data.objects): bpy.data.objects.remove(_o)
for _c in list(bpy.data.collections): bpy.data.collections.remove(_c)
M_FERRO = mat("vergalhao_pintado", (0.10, 0.11, 0.12), 0.5, 0.75)
for f in os.listdir(SAIDA):
    if f.endswith(".bytes"): os.remove(os.path.join(SAIDA, f))
UP = U(0, 1, 0)
log = []
for e in PLANO["escadas"]:
    eid = e["id"]; topo, chao, passo = e["topo"], e["chao"], e["passo"]
    n = U(e["nx"], 0, e["nz"]); tg = U(n.z, 0, -n.x)               # lateral (Unity: up x n)
    pe = U(e["px"], 0, e["pz"]); plano = pe + n * e["afasta"]; ml = e["meia_largura"]
    col = bpy.data.collections.new(f"EscadaMao_{eid}"); bpy.context.scene.collection.children.link(col)
    bm = bmesh.new()
    for s in (-1, 1):
        base = plano + tg * (ml * s)
        tubo(bm, U(base.x, chao, base.z), U(base.x, topo, base.z), 0.02)                         # lateral até o piso da laje
        sap = U(base.x, chao + 0.01, base.z); caixa(bm, sap, 0.05, 0.01, 0.05, tg, UP, n)          # sapata no chão
        # mãos-francesas até a parede (a cada ~1,5 m e uma perto do topo)
        alturas = [chao + 0.35 + k * 1.5 for k in range(int((topo - chao - 0.6) / 1.5) + 1)] + [topo - 0.12]
        for y in alturas:
            a = U(base.x, y, base.z); w = a - n * e["afasta"]
            tubo(bm, a, w, 0.012, 6); caixa(bm, w + n * 0.004, 0.035, 0.035, 0.004, tg, UP, n)       # chapa na parede
    for m in range(1, e["degraus"] + 1):
        y = topo - passo * m; c = U(plano.x, y, plano.z)
        tubo(bm, c - tg * ml, c + tg * ml, 0.015, 8)
    me = bpy.data.meshes.new(f"escada_mao_{eid}"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(f"escada_mao_{eid}", me); col.objects.link(ob); me.materials.append(M_FERRO)
    gravar(ob, os.path.join(SAIDA, f"escada_mao_{eid}.bytes"))
    log.append(f"{eid} {e['predio']}: {e['degraus']} degraus, {topo - chao:.2f} m" + (f", vão na mureta {e['mureta']}" if e.get("mureta") else ""))
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("\n".join(log[:6])); print("ESCADAS_MAO_BLENDER", len(log), "salvo", BLEND)

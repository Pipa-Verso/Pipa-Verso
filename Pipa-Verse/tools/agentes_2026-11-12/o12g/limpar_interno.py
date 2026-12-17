# O12G — "nada dentro" (pedido do Eduardo, 13/11): apaga toda face que não pode ser vista de fora.
# Teste por face: de um ponto 5 mm à frente do centro da face, lança 13 raios (a normal + 12 num cone de 75°) contra a
# casca OPACA do mesmo objeto/conjunto (BVH). Se TODOS batem em alguma coisa, a face está fechada (interior, laje sob o
# telhado, parede interna, móvel escondido) e sai. Faces de recorte com alfa (guarda-corpo, árvore, portão) não tapam nada.
# Observação, não veredito: o relatório traz o antes/depois e o que saiu, para conferir.
import bpy, bmesh, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree


def _alfa(m):
    """Material com recorte/transparência de verdade: a entrada Alpha do BSDF ligada a textura ou < 1."""
    if m is None or not m.use_nodes: return False
    for n in m.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            a = n.inputs['Alpha']
            return a.is_linked or a.default_value < 0.999
    return False


def _direcoes(n, k=12, cone=math.radians(75)):
    n = n.normalized()
    a = Vector((1, 0, 0)) if abs(n.x) < 0.9 else Vector((0, 1, 0))
    u = n.cross(a).normalized(); v = n.cross(u)
    ds = [n]
    for anel, ang in ((0, cone * 0.5), (1, cone)):
        for i in range(k // 2):
            t = 2 * math.pi * (i + 0.5 * anel) / (k // 2)
            ds.append((n * math.cos(ang) + (u * math.cos(t) + v * math.sin(t)) * math.sin(ang)).normalized())
    return ds


def limpar(objs, apagar=True, alfa_tapa=False, dupla=False, alcance=1e6):
    """objs: lista de objetos MESH que formam UM conjunto (prédio = 1 objeto; mansão = várias peças).
    Devolve dict nome -> (tri_antes, tri_depois, faces_apagadas)."""
    dg = bpy.context.evaluated_depsgraph_get()
    # casca opaca do conjunto, em coordenadas de mundo
    bm_all = bmesh.new()
    for o in objs:
        me = o.data; mats = [s.material for s in o.material_slots]
        b = bmesh.new(); b.from_mesh(me); b.transform(o.matrix_world)
        if not alfa_tapa:
            fora = [f for f in b.faces if f.material_index < len(mats) and _alfa(mats[f.material_index])]
            bmesh.ops.delete(b, geom=fora, context='FACES')
        t = bpy.data.meshes.new('_casca'); b.to_mesh(t); b.free(); bm_all.from_mesh(t); bpy.data.meshes.remove(t)
    bvh = BVHTree.FromBMesh(bm_all); bm_all.free()
    rel = {}
    for o in objs:
        me = o.data; mw = o.matrix_world; nm = mw.to_3x3().inverted().transposed()
        t0 = sum(len(p.vertices) - 2 for p in me.polygons)
        bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        dentro = []
        for f in bm.faces:
            if f.calc_area() < 1e-8: dentro.append(f); continue
            # a face só sai se o centro E pontos perto de cada canto estiverem todos fechados
            # (uma faixa saliente na frente do centro não pode apagar um pano que aparece em cima e embaixo)
            n = (nm @ f.normal).normalized(); c0 = f.calc_center_median()
            pts = [c0] + [c0.lerp(v.co, 0.9) for v in f.verts]
            lados = (n, -n) if dupla else (n,)   # dupla: malha baixada com normais trocadas -> fechada dos DOIS lados
            if all(all(all(bvh.ray_cast(mw @ p + m_ * 0.005, d, alcance)[0] is not None for d in _direcoes(m_)) for p in pts) for m_ in lados):
                dentro.append(f)
        if apagar and dentro:
            bmesh.ops.delete(bm, geom=dentro, context='FACES')
            soltos = [v for v in bm.verts if not v.link_faces]
            bmesh.ops.delete(bm, geom=soltos, context='VERTS')
            bm.to_mesh(me); me.update()
        bm.free()
        t1 = sum(len(p.vertices) - 2 for p in me.polygons)
        rel[o.name] = (t0, t1, len(dentro))
    return rel

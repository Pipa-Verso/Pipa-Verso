# Casas novas (16/10/2026): importa os .glb leves de cenarios/Casas/leves no Blender aberto,
# cada modelo sob um Empty CASA_<id> com a origem no pé (centro da base), em fila para o
# Eduardo ver. Mede tamanho, triângulos e materiais (para achar as paredes que mudam de cor).
import bpy, os, json
from mathutils import Vector, Matrix

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
LEVES = os.path.join(RAIZ, "cenarios", "Casas", "leves")
SAIDA = os.path.join(RAIZ, "tools", "casas_novas", "catalogo.json")
MODELOS = [  # (id, arquivo)
    ("Praca_Casa1", "Casa1 Praça do vento.glb"),
    ("Praca_Casa2", "Casa2 Praça do vento.glb"),
    ("Vila_Casa1", "Casa1 Vila Relo e Laje Nova.glb"),
    ("Vila_Casa2", "Casa2 Vila Relo e Laje Nova.glb"),
    ("Vila_Casa3", "Casa3 Vila Relo e Laje Nova.glb"),
    ("Galpao", "Galpão Vila Relo e Laje Nova.glb"),
    ("Loterica", "Loterica Vila Relo e Laje Nova.glb"),
    ("Mecanica", "Mecanica Vila Relo e Laje Nova.glb"),
    ("Predio1", "Predio1 Vila Relo e Laje Nova.glb"),
]
FOLGA = 8.0


def caixa(obs):
    lo = Vector((1e18,) * 3); hi = Vector((-1e18,) * 3)
    for o in obs:
        if o.type != 'MESH': continue
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    return lo, hi


def cor_media(mat):
    if not mat or not mat.use_nodes: return None
    for n in mat.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            e = n.inputs['Base Color']
            tex = [l.from_node for l in e.links]
            return {"cor": [round(v, 3) for v in e.default_value[:3]],
                    "textura": tex[0].image.name if tex and getattr(tex[0], "image", None) else None}
    return None


def importar(ident, arq):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(LEVES, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new("MOD_" + ident)
    bpy.context.scene.collection.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    bpy.context.view_layer.update()
    lo, hi = caixa(novos)
    tam = hi - lo
    esc = 0.01 if max(tam) > 300 else 1.0  # modelos em centímetros
    raiz = bpy.data.objects.new("CASA_" + ident, None)
    raiz.empty_display_type = 'CUBE'; raiz.empty_display_size = 0.5
    col.objects.link(raiz)
    pe = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for o in novos:
        if o.parent is None:
            mw = o.matrix_world.copy()
            o.parent = raiz
            o.matrix_world = Matrix.Translation(-pe) @ mw
    raiz.scale = (esc,) * 3
    return raiz, novos, col, tam * esc


def main():
    for c in [c for c in bpy.data.collections if c.name.startswith("MOD_")]:
        bpy.data.batch_remove([o for o in c.all_objects] + [c])
    info = {}; x = 0.0
    for ident, arq in MODELOS:
        raiz, novos, col, tam = importar(ident, arq)
        raiz.location = (x + tam.x / 2, 0, 0)
        x += tam.x + FOLGA
        bpy.context.view_layer.update()
        malhas = [o for o in novos if o.type == 'MESH']
        tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in malhas)
        mats = {}
        for o in malhas:
            for s in o.material_slots:
                if s.material and s.material.name not in mats:
                    mats[s.material.name] = cor_media(s.material)
        lo, hi = caixa(malhas)
        info[ident] = {"arquivo": arq, "escala": raiz.scale.x, "tam_m": [round(v, 2) for v in (hi - lo)],
                       "tris": tris, "objetos": len(novos), "materiais": mats}
        print(ident, "tam", info[ident]["tam_m"], "tris", tris, "escala", raiz.scale.x)
    with open(SAIDA, "w", encoding="utf-8") as f:
        json.dump(info, f, ensure_ascii=False, indent=1)
    # enquadra tudo no viewport, sólido com cor de material
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces.active
                sp.shading.type = 'MATERIAL'
                sp.clip_end = 5000
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    bpy.ops.view3d.view_all()


main()

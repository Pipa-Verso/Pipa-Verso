# P01c 23/11/2026 — calça o avatar do arquivo de aprovação com o tênis REAL do jogo: Tenis_T2 ("Tênis Reelo Wear panda", o que já
# vem no guarda-roupa do jogador: tools/roupas/unity/pecas.json, guarda=true, preço 0), aprovado em 30/10 no
# Roupas/Quebrada/Tenis_QuebradaStore.blend. Nada é modelado: a malha e os pesos são os do arquivo aprovado.
# O tênis está ligado ao esqueleto do catálogo (Esq_F / Esq_M). Aqui ele é religado ao esqueleto do avatar do skate como o jogo faz
# (pose de ligação do catálogo → junta do avatar): v' = Σ peso_i · (junta_avatar_i + escala · (v − junta_catálogo_i)), escala = razão do
# tamanho do pé (tornozelo → ponta). Medido: as juntas do pé são IGUAIS nos dois esqueletos (pé 0,1556 m, tornozelo z 0,0765), escala 1. Depois recebe o modificador de armadura do "Genies".
import bpy, math
from mathutils import Vector, Matrix
ARQ = "D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Tenis_QuebradaStore.blend"
G = bpy.data.objects['Genies']; CORPO = bpy.data.objects['Default']; sc = bpy.context.scene
for n in ('Tenis_P01c',):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
antes = set(bpy.data.objects)
with bpy.data.libraries.load(ARQ, link=False) as (src, dst):
    dst.objects = [n for n in src.objects if n in ('Tenis_T2', 'Tenis_T2_M')]
novos = [o for o in bpy.data.objects if o not in antes]
info = {}
for o in dst.objects:
    esq = next((m.object for m in o.modifiers if m.type == 'ARMATURE' and m.object), o.parent)
    pe = (esq.data.bones['LeftToeBaseBind'].head_local - esq.data.bones['LeftFootBind'].head_local).length
    info[o.name] = (esq, pe, len(o.data.vertices))
    print(o.name, "esqueleto", esq.name, "escala esq", tuple(round(s, 3) for s in esq.scale), "pé (tornozelo→ponta)", round(pe, 4), "tornozelo z", round(esq.data.bones['LeftFootBind'].head_local.z, 4), "vértices", len(o.data.vertices), "mods", [m.type for m in o.modifiers])
peG = (G.data.bones['LeftToeBaseBind'].head_local - G.data.bones['LeftFootBind'].head_local).length
print("avatar do skate: pé", round(peG, 4), "tornozelo z", round(G.data.bones['LeftFootBind'].head_local.z, 4))
# escolhe a versão cujo pé é mais parecido com o do avatar
fonte = min(dst.objects, key=lambda o: abs(info[o.name][1] - peG)); esq = info[fonte.name][0]; k = peG / info[fonte.name][1]
print("usando", fonte.name, "escala", round(k, 4))
# malha na pose de ligação, no espaço do esqueleto do catálogo
for m in fonte.modifiers:
    if m.type == 'ARMATURE': m.show_viewport = False
sc.collection.objects.link(fonte) if fonte.name not in sc.collection.objects else None
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(fonte.evaluated_get(dg))
me.transform(esq.matrix_world.inverted() @ fonte.matrix_world)
ob = bpy.data.objects.new('Tenis_P01c', me); sc.collection.objects.link(ob)
for g in fonte.vertex_groups: ob.vertex_groups.new(name=g.name)
gn = {g.index: g.name for g in fonte.vertex_groups}
S = Matrix.Diagonal((k, k, k, 1.0)); falt = set()
for v in me.vertices:
    src_v = fonte.data.vertices[v.index] if len(fonte.data.vertices) == len(me.vertices) else None
    ws = [(gn[g.group], g.weight) for g in (src_v.groups if src_v else v.groups) if g.weight > 1e-4 and gn[g.group] in esq.data.bones]
    tot = sum(w for _, w in ws); p = Vector((0, 0, 0))
    for nome, w in ws:
        if nome not in G.data.bones: falt.add(nome); continue
        hE = esq.data.bones[nome].head_local; p += (w / tot) * (G.data.bones[nome].head_local + k * (v.co - hE))
        ob.vertex_groups[nome].add([v.index], w / tot, 'REPLACE')
    v.co = p
print("ossos do tênis que não existem no avatar:", falt or "nenhum", "| mesma contagem de vértices:", len(fonte.data.vertices) == len(me.vertices))
ob.parent = G; ob.matrix_parent_inverse = Matrix(); md = ob.modifiers.new('Armature', 'ARMATURE'); md.object = G
for p_ in me.polygons: p_.use_smooth = True
# tira as cópias do catálogo (ficam só a malha nova e o material)
for o in novos:
    if o is not ob:
        try: bpy.data.objects.remove(o)
        except Exception: pass
for a in list(bpy.data.objects):
    if a.name in ('Esq_F', 'Esq_M') and a.users <= 1 and a not in antes: bpy.data.objects.remove(a)
# pele do pé escondida debaixo do tênis (como o escondeBase do jogo): grupo + máscara no corpo
zs = [v.co.z for v in me.vertices]; ztopo = max(zs)
gi = {g.index: g.name for g in CORPO.vertex_groups}
vg = CORPO.vertex_groups.get('P01c_sob_tenis') or CORPO.vertex_groups.new(name='P01c_sob_tenis')
vg.remove(range(len(CORPO.data.vertices))); esc = []
for v in CORPO.data.vertices:
    dono = gi[max(v.groups, key=lambda x: x.weight).group] if v.groups else ''
    if dono.replace('Bind', '').endswith(('Foot', 'ToeBase')) and v.co.z < ztopo - 0.006: esc.append(v.index)
vg.add(esc, 1.0, 'REPLACE')
mk = CORPO.modifiers.get('P01c_mascara') or CORPO.modifiers.new('P01c_mascara', 'MASK')
mk.vertex_group = vg.name; mk.invert_vertex_group = True; mk.show_viewport = True
print("tênis: altura do cano", round(ztopo, 4), "m | sola mais baixa", round(min(zs), 4), "| largura x", round(min(v.co.x for v in me.vertices), 4), round(max(v.co.x for v in me.vertices), 4), "| y", round(min(v.co.y for v in me.vertices), 4), round(max(v.co.y for v in me.vertices), 4))
print("pele do pé escondida:", len(esc), "vértices | materiais", [m.name for m in me.materials])

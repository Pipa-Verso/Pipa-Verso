import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_pistas_vento.py', encoding='utf-8').read()
i = t.index('L = 3.2; HF = 1.85')
j = t.index('fld.location = (L / 2, -1.5, 1.2)')
novo = r'''L = 3.35; HF = 1.85
cilindro("Varal_Poste_A", (0, 0, 0), (0, 0, 2.0), 0.035, m_madeira, V)
cilindro("Varal_Poste_B", (L, 0, 0), (L, 0, 2.0), 0.035, m_madeira, V)
cilindro("Varal_Fio", (0, 0, HF), (L, 0, HF - 0.03), 0.004, m_fio, V, 6)
fio_z = lambda px: HF - 0.03 * px / L
VARAL_DIR = r"C:SERSSUÁRIODOCUMENTSPIPA VERSEPIPA-VERSENARIOSVARAL"


def pregador(nome, px):
    cilindro(nome, (px, 0, fio_z(px) + 0.025), (px, 0, fio_z(px) - 0.05), 0.008, m_pregador, V, 6)


def camiseta_dele(arq, escala, nome, xc, forca, semente):
    """Camiseta do Eduardo (cenarios/Varal): sai do formato 'vestida', fica achatada como roupa pendurada, presa pelos
    ombros no fio e com a barra soprada pelo vento (sem esticar o tecido). Peças duplicadas do arquivo saem."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(VARAL_DIR, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    partes, vistos = [], []
    for o in novos:
        if o.type != "MESH":
            continue
        me = o.data.copy(); me.transform(o.matrix_world)
        assinatura = (len(me.vertices), tuple(round(c, 3) for c in me.vertices[0].co) if len(me.vertices) else ())
        if assinatura in vistos:
            bpy.data.meshes.remove(me); continue                   # duplicada (malha dentro de malha) — fora
        vistos.append(assinatura)
        p = bpy.data.objects.new(f"{nome}_{len(partes)}", me); COL.objects.link(p); partes.append(p)
    for o in novos:
        bpy.data.objects.remove(o, do_unlink=True)
    # escala, achatamento (pendurada) e posição: ombros no fio
    vs_all = [v for p in partes for v in p.data.vertices]
    for v in vs_all: v.co *= escala
    xs = [v.co.x for v in vs_all]; ys = [v.co.y for v in vs_all]; zs = [v.co.z for v in vs_all]
    cx, cy, top, bot = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, max(zs), min(zs)
    h = top - bot
    for v in vs_all:
        v.co = Vector((v.co.x - cx + xc, (v.co.y - cy) * 0.38, v.co.z - top + fio_z(xc) - 0.008))
    r = random.Random(semente); f1 = r.uniform(0, 6.3)
    for p in partes:
        p["arestas_repouso"] = [(p.data.vertices[e.vertices[0]].co - p.data.vertices[e.vertices[1]].co).length for e in p.data.edges]
        orig = [v.co.copy() for v in p.data.vertices]
        topo = fio_z(xc) - 0.008
        for v in p.data.vertices:
            d = max(0.0, (topo - v.co.z) / h)
            v.co.y += forca * h * d ** 1.3 + 0.02 * h * d * math.sin((v.co.x - xc) * 12 + d * 4 + f1)
            v.co.z += 0.12 * forca * h * d * d
        # tecido não estica: arestas voltam ao comprimento (ombros presos no fio)
        vs = p.data.vertices
        preso = {v.index for v in vs if orig[v.index].z > topo - 0.03}
        ar = [(e.vertices[0], e.vertices[1], (orig[e.vertices[0]] - orig[e.vertices[1]]).length) for e in p.data.edges]
        for _ in range(40):
            for a_i, b_i, L0 in ar:
                a_, b_ = vs[a_i].co, vs[b_i].co; dd = b_ - a_; Lr = dd.length
                if Lr <= L0 * 1.02 or Lr < 1e-9 or (a_i in preso and b_i in preso): continue
                corr = dd * ((Lr - L0) / Lr)
                if a_i in preso: b_ -= corr
                elif b_i in preso: a_ += corr
                else: a_ += corr * 0.5; b_ -= corr * 0.5
        p.data.update(); p.parent = V
        for pl in p.data.polygons: pl.use_smooth = True
    for k, dx in enumerate((-0.15, 0.15)):
        pregador(f"Pregador_{nome}_{k}", xc + dx)
    return partes


# toalhas com texturas reais (atoalhado felpudo e tecido xadrez de toalha) e as duas camisetas do Eduardo
m_toalha = mat_ph("Toalha_Atoalhada", "terry_cloth", 2.5, None, 0.7)
m_xadrez = mat_ph("Toalha_Xadrez", "fabric_pattern_07", 2.0, None, 0.5)
pecas_varal = []          # cada item = lista de objetos de UMA peça
x = 0.12
for tipo, arg in (("toalha", ("Toalha_Atoalhada", 0.62, 0.9, m_toalha)), ("camiseta", ("camiseta.glb", 1.0, "Camiseta_Branca", 0.672)),
                  ("toalha", ("Toalha_Xadrez", 0.9, 1.05, m_xadrez)), ("camiseta", ("camiseta 2.glb", 0.001, "Camiseta_Vermelha", 0.667))):
    if tipo == "toalha":
        nome, w, h, m = arg
        o = grade(nome, w, h, int(w / 0.02), int(h / 0.02), m, V)
        o.location = (x + w / 2, 0.0, fio_z(x + w / 2) - 0.005)
        soprar(o, w, h, 0.35 if w < 0.8 else 0.42, len(pecas_varal))
        pecas_varal.append([o])
        for k, px in enumerate((x + 0.05, x + w - 0.05)):
            pregador(f"Pregador_{nome}_{k}", px)
    else:
        arq, esc, nome, w = arg
        pecas_varal.append(camiseta_dele(arq, esc, nome, x + w / 2, 0.22, len(pecas_varal)))
    x += w + 0.07
roupas = [p for peca in pecas_varal for p in peca]
'''
t = t[:i] + novo + t[j:]
# conferidor: cruzamento só entre peças diferentes; presa no fio por peça
a = '''# roupas não se cruzam (bounding entre vizinhas + teste de interseção BVH)
for i in range(len(roupas) - 1):
    a, _ = bvh(roupas[i]); b, _ = bvh(roupas[i + 1])
    cruz = a.overlap(b)
    if cruz: rel.append(f"  CRUZAM: {roupas[i].name} × {roupas[i + 1].name} ({len(cruz)} pares)"); erros += len(cruz)
# presas no fio: a borda de cima tem que continuar na altura do fio (±2 cm)
for o in roupas:
    topo = max((o.matrix_world @ v.co).z for v in o.data.vertices)
    alvo = HF - 0.03 * o.location.x / L
    if abs(topo - alvo) > 0.02: rel.append(f"  SOLTA DO FIO: {o.name} topo {topo:.3f} × fio {alvo:.3f}"); erros += 1'''
b = '''# peças diferentes não se cruzam (interseção de malhas, BVH)
for i in range(len(pecas_varal) - 1):
    for pa in pecas_varal[i]:
        for pb in pecas_varal[i + 1]:
            a, _ = bvh(pa); b, _ = bvh(pb); cruz = a.overlap(b)
            if cruz: rel.append(f"  CRUZAM: {pa.name} × {pb.name} ({len(cruz)} pares)"); erros += len(cruz)
# presas no fio: o ponto mais alto de cada peça fica na altura do fio (±2 cm)
for peca in pecas_varal:
    pts = [o.matrix_world @ v.co for o in peca for v in o.data.vertices]
    alto = max(pts, key=lambda p: p.z)
    alvo = fio_z(alto.x)
    if abs(alto.z - alvo) > 0.02: rel.append(f"  SOLTA DO FIO: {peca[0].name} topo {alto.z:.3f} × fio {alvo:.3f}"); erros += 1'''
assert a in t; t = t.replace(a, b)
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write(t)
print('ok')

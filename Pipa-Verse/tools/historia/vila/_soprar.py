import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_pistas_vento.py', encoding='utf-8').read()
# 1) roupa soprada por cálculo (no lugar da simulação do varal)
a = '''    pano(o, massa=0.12 if nome != "Lencol_Varal" else 0.2, tensao=14, flexao=0.03)
    roupas.append(o)'''
b = '''    soprar(o, w, h, 0.35 if nome != "Lencol_Varal" else 0.42, len(roupas))
    roupas.append(o)'''
assert a in t; t = t.replace(a, b)
t = t.replace('simular(roupas, 90)\n', '')
a = 'def pano(o, massa=0.1, tensao=12, flexao=0.05, auto=True):'
b = '''def soprar(o, w, h, forca, semente):
    """Vento soprando para +y: o pano infla para trás conforme desce do fio (preso em cima), com ondas e rugas."""
    r = random.Random(semente); f1, f2 = r.uniform(0, 6.3), r.uniform(0, 6.3)
    for v in o.data.vertices:
        d = max(0.0, -v.co.z / h)                                  # 0 no fio, 1 na barra
        x = v.co.x / w
        bolsa = forca * h * (d ** 1.25) * (1.0 - 0.35 * (2 * x) ** 2)
        onda = 0.035 * h * d * math.sin(x * 9.0 + d * 5.0 + f1)
        ruga = 0.008 * math.sin(v.co.z * 38 + x * 6 + f2) * d
        v.co.y += bolsa + onda + ruga
        v.co.z += 0.18 * forca * h * d * d                          # levanta um pouco a barra (o vento ergue o pano)
        v.co.x += 0.04 * h * d * d * math.sin(f1)                   # e puxa de lado
    o.data.update()


def pano(o, massa=0.1, tensao=12, flexao=0.05, auto=True):'''
assert a in t; t = t.replace(a, b)
# 2) sacola modelada (no lugar do bloco simulado)
i = t.index('def faz_saco(bm):')
j = t.index('# ======================================================================= FOLHAS SECAS')
t = t[:i] + '''def faz_saco(bm):
    # corpo estufado (elipsoide aberto em cima), soprado para +y, com vincos de plástico
    bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=1.0)
    abertos = [f for f in bm.faces if f.calc_center_median().z > 0.62]
    bmesh.ops.delete(bm, geom=abertos, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    r = random.Random(4)
    for v in bm.verts:
        x, y, z = v.co
        d = (0.62 - z) / 1.62                                      # 0 na boca, 1 no fundo
        v.co = Vector((x * 0.14, y * 0.11 + 0.10 * d * d, z * 0.17 - 0.24))
        ang = math.atan2(y, x)
        v.co += Vector((math.cos(ang), math.sin(ang), 0)) * (0.006 * math.sin(ang * 7 + z * 9) + 0.003 * r.uniform(-1, 1))
sac = obj("Sacola", faz_saco, m_sacola, S)
for p in sac.data.polygons: p.use_smooth = True
sac.modifiers.new("espessura", "SOLIDIFY").thickness = 0.0015
sac["arestas_repouso"] = [(sac.data.vertices[e.vertices[0]].co - sac.data.vertices[e.vertices[1]].co).length for e in sac.data.edges]
# alças: da boca até o nó no fio (duas fitas curvas)
for k, sx in enumerate((-1, 1)):
    pts = [Vector((sx * 0.11, 0.0, -0.135)), Vector((sx * 0.09, -0.01, -0.07)), Vector((sx * 0.04, -0.005, -0.015)), Vector((0.0, 0.0, 0.0))]
    for s in range(len(pts) - 1):
        cilindro(f"Sacola_Alca_{k}_{s}", pts[s], pts[s + 1], 0.006, m_sacola, S, 6)
cilindro("Sacola_No_A", (-0.02, -0.006, 0.0), (0.02, -0.006, 0.0), 0.012, m_sacola, S, 8)

''' + t[j:]
# conferidor: sacola sem simulação => repouso = forma final; ok
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write(t)
print('ok')

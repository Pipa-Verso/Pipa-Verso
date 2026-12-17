import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_pistas_vento.py', encoding='utf-8').read()
R = [
# contorno das peças (mesmo método do quarto: recorte + bainha alisada)
('def grade(nome, larg, alt, nx, ny, m, pai):\n    """Pano vertical (plano x–z) com a borda de cima em z = 0, para pendurar."""\n    def faz(bm):\n        bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=0.5)\n        for v in bm.verts:\n            v.co = Vector((v.co.x * larg, 0.0, (v.co.y - 0.5) * alt))',
 '''def chaikin(pts, n=1):
    for _ in range(n):
        nv = []
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            nv += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
        pts = nv
    return pts


def espelhar(meio):
    return meio + [(-x, y) for (x, y) in reversed(meio) if x > 1e-6]


def dentro_pol(x, y, pol):
    d = False; j = len(pol) - 1
    for i in range(len(pol)):
        xi, yi = pol[i]; xj, yj = pol[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi: d = not d
        j = i
    return d


# contornos com a borda que vai no fio em y = +0,5 (camiseta pelos ombros, bermuda pelo cós)
CAMISETA = chaikin(espelhar([(0.0, 0.42), (0.10, 0.50), (0.24, 0.48), (0.50, 0.30), (0.43, 0.10), (0.30, 0.20), (0.31, -0.50), (0.0, -0.50)]))
BERMUDA = chaikin(espelhar([(0.0, 0.50), (0.42, 0.50), (0.46, 0.30), (0.50, -0.50), (0.07, -0.50), (0.0, 0.14)]))


def grade(nome, larg, alt, nx, ny, m, pai, contorno=None):
    """Pano vertical (plano x–z) com a borda de cima em z = 0, para pendurar; com contorno vira a peça de roupa."""
    def faz(bm):
        bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=0.5)
        if contorno:
            fora = [f for f in bm.faces if not dentro_pol(f.calc_center_median().x, f.calc_center_median().y, contorno)]
            bmesh.ops.delete(bm, geom=fora, context="FACES")
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
            borda = [v for v in bm.verts if any(e.is_boundary for e in v.link_edges)]
            for _ in range(6):
                nov = {}
                for v in borda:
                    viz = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
                    if len(viz) == 2 and v.co.y < 0.45: nov[v] = v.co * 0.5 + (viz[0].co + viz[1].co) * 0.25
                for v, c in nov.items(): v.co = c
        for v in bm.verts:
            v.co = Vector((v.co.x * larg, 0.0, (v.co.y - 0.5) * alt))'''),
# vento forte com rajadas
('fld.field.strength = 2.2; fld.field.flow = 0.5; fld.field.noise = 0.6; fld.field.seed = 3',
 'fld.field.strength = 30.0; fld.field.flow = 0.6; fld.field.noise = 2.5; fld.field.seed = 3'),
# peças com contorno
('    o = grade(nome, w, h, int(w / 0.025), int(h / 0.025), m, V)',
 '    o = grade(nome, w, h, int(w / 0.02), int(h / 0.02), m, V, CAMISETA if nome.startswith("Camiseta") else BERMUDA if nome.startswith("Bermuda") else None)'),
('simular(roupas, 70)', 'simular(roupas, 90)'),
]
for a, b in R:
    assert a in t, a[:60]
    t = t.replace(a, b, 1)
# sacola de verdade: saco com fundo, alças no fio, estufada (pressão) e soprada
i = t.index('m_sacola = mat_cor(')
j = t.index('# ======================================================================= FOLHAS SECAS')
t = t[:i] + '''m_sacola = mat_cor("Sacola_Plastica", (0.95, 0.95, 0.97), 0.25, 0.85, 0.3)
S.location = (0.0, 2.5, 1.9)
def faz_saco(bm):
    # tubo fechado embaixo: 24 lados × 16 anéis, boca em z = 0
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=0.14, radius2=0.14, depth=0.36)
    for v in bm.verts: v.co.z -= 0.18
    topo = [f for f in bm.faces if f.calc_center_median().z > -0.001 and len(f.verts) > 4]
    bmesh.ops.delete(bm, geom=topo, context="FACES_ONLY")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
sac = obj("Sacola", faz_saco, m_sacola, S)
vg = sac.vertex_groups.new(name="preso")
vg.add([v.index for v in sac.data.vertices if v.co.z > -0.005 and abs(v.co.y) < 0.05], 1.0, "REPLACE")   # alças: dois pontos da boca no fio
sac["arestas_repouso"] = [(sac.data.vertices[e.vertices[0]].co - sac.data.vertices[e.vertices[1]].co).length for e in sac.data.edges]
for p in sac.data.polygons: p.use_smooth = True
cs_ = pano(sac, massa=0.015, tensao=6, flexao=0.003)
cs_.settings.use_pressure = True; cs_.settings.uniform_pressure_force = 1.2
fld.location = S.location + Vector((0, -1.5, 0))
simular([sac], 60)
cilindro("Sacola_No_A", (-0.02, -0.006, 0.0), (0.02, -0.006, 0.0), 0.012, m_sacola, S, 8)
cilindro("Sacola_No_B", (-0.02, 0.006, 0.0), (0.02, 0.006, 0.0), 0.012, m_sacola, S, 8)

''' + t[j:]
t = t.replace('cilindro("Sacola_Fio_Trecho", (-1.5, 0, 0), (1.5, 0, 0), 0.006, mat_cor("Fio_Eletrico", (0.08, 0.08, 0.09), 0.5), S, 6)\n',
              'cilindro("Sacola_Fio_Trecho", (-1.5, 0, 0), (1.5, 0, 0), 0.006, mat_cor("Fio_Eletrico", (0.08, 0.08, 0.09), 0.5), S, 6)\n')
t = t.replace('    f.location = (i * 0.2, -1.0, 0.0)', '    f.location = (i * 0.25, -2.5, 0.0)')
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write(t)
print('ok')

import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_pistas_vento.py', encoding='utf-8').read()
i = t.index('    r = random.Random(semente); f1 = r.uniform(0, 6.3)\n    for p in partes:')
j = t.index('    for k, dx in enumerate((-0.15, 0.15)):\n        pregador(f"Pregador_{nome}_{k}", xc + dx)')
novo = '''    # presa por dois pregadores, a camiseta gira inteira em volta do fio com o vento (rotação: o tecido não estica)
    ang = math.radians(forca * 90.0)
    topo = fio_z(xc) - 0.008
    for p in partes:
        p["arestas_repouso"] = [(p.data.vertices[e.vertices[0]].co - p.data.vertices[e.vertices[1]].co).length for e in p.data.edges]
        for v in p.data.vertices:
            y, z = v.co.y, v.co.z - topo
            v.co.y = y * math.cos(ang) - z * math.sin(ang)
            v.co.z = topo + y * math.sin(ang) + z * math.cos(ang)
        p.data.update(); p.parent = V
        for pl in p.data.polygons: pl.use_smooth = True
'''
t = t[:i] + novo + t[j:]
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write(t)
print('ok')

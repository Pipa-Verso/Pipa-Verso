# P01c: braço/mão × perna (o colisao.py não mede este par): triângulos que se cruzam e vértices do braço dentro da perna, por quadro.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
PB = [p for p in _POLYS if all(_PARTE[i].startswith('braco') for i in p)]; PP = [p for p in _POLYS if all(_PARTE[i].startswith('perna') for i in p)]
IB = [i for i, pt in enumerate(_PARTE) if pt.startswith('braco')]
for nome in ("xl_remar", "xl_remar_entra", "xl_remar_sai"):
    for suf in ("_APROVADA", "_v2"):
        a = bpy.data.actions[nome + suf]; G.animation_data.action = a; ruins = []; perto = 9.0
        for f in range(int(a.frame_range[1]) + 1):
            sc.frame_set(f); upd(); vs = _malha()
            ta = BVHTree.FromPolygons(vs, PB); tp = BVHTree.FromPolygons(vs, PP); n = len(ta.overlap(tp))
            d, den, _ = _dist(vs, IB, PP); perto = min(perto, d)
            if n or den: ruins.append((f, n, den, round(d * 1000, 1)))
        print(nome + suf, "braço×perna: quadros com contato (q, pares, vértices dentro, mm):", ruins, "| menor distância", round(perto * 1000, 1), "mm")

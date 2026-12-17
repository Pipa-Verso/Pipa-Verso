# 18/10/2026 — Conferência da MALHA das pernas (só lê), em todos os quadros: razão das arestas pose/repouso na coxa, joelho,
# canela, tornozelo e pé (esticada > 1,3× ou amassada < 0,75× = falha), comprimento real da canela e da coxa (osso esticado ou
# encolhido), giro de cada junta, perna × corpo e perna × outra perna (mm). Uso: ACOES_M = [...] → exec
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
_PERNA = ('UpLeg', 'Leg', 'Foot', 'ToeBase')
_ids = {i for i, dn in enumerate(_DONO) if any(dn.startswith(l + b) for l in ('Left', 'Right') for b in _PERNA)}
# referência = a malha deformada no REPOUSO (pose zerada), no mesmo espaço que _malha()
G.animation_data.action = None
for _pb in P: _pb.rotation_mode = 'QUATERNION'; _pb.location = (0, 0, 0); _pb.rotation_quaternion = (1, 0, 0, 0); _pb.scale = (1, 1, 1)
upd(); _VR = _malha()
_ARE = [(e.vertices[0], e.vertices[1], (_VR[e.vertices[0]] - _VR[e.vertices[1]]).length)
        for e in CORPO.data.edges if e.vertices[0] in _ids or e.vertices[1] in _ids]
_ARE = [a for a in _ARE if a[2] > 1e-5]
Bd = G.data.bones
_LC = {l: (Bd[l + 'Foot'].head_local - Bd[l + 'Leg'].head_local).length for l in ('Left', 'Right')}
_LX = {l: (Bd[l + 'Leg'].head_local - Bd[l + 'UpLeg'].head_local).length for l in ('Left', 'Right')}
Mi = CORPO.matrix_world.inverted()
for nome in ACOES_M:
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(nome + "_skate")
    n = int(a.frame_range[1]) + 1; esticada = []; amassada = []; rmin = 9; rmax = 0; osso = []; col = 0.0; colf = None
    for f in range(n):
        sc.frame_set(f); upd(); vs = _malha()
        for i, j, l0 in _ARE:
            r = (vs[i] - vs[j]).length / l0
            rmin = min(rmin, r); rmax = max(rmax, r)
            if r > 1.3: esticada.append(f)
            if r < 0.75: amassada.append(f)
        for l in ('Left', 'Right'):
            c = (P[l + 'Foot'].head - P[l + 'Leg'].head).length / _LC[l]; x = (P[l + 'Leg'].head - P[l + 'UpLeg'].head).length / _LX[l]
            if abs(c - 1) > 0.01 or abs(x - 1) > 0.01: osso.append((f, l[0], round(c, 2), round(x, 2)))
        if f % 3 == 0:
            for mb in ('perna_Left', 'perna_Right'):
                m = medir_membro(mb, vs)
                for alvo in ('corpo', 'membro'):
                    if m[alvo][0] > col: col = m[alvo][0]; colf = (f, mb, alvo)
    ok = not esticada and not amassada and not osso and col <= 0.002
    print(f"MALHA {'OK ' if ok else 'RUIM'} {nome}: arestas {rmin:.2f}–{rmax:.2f}× | esticada {len(set(esticada))} q | amassada {len(set(amassada))} q | osso fora do comprimento {len(osso)} {osso[:2]} | perna×corpo/perna {col * 1000:.1f} mm {colf}")

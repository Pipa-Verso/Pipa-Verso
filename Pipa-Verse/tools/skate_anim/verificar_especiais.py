# 18/10/2026 — Conferência (só lê) do casper e do darkslide, com o shape de ponta-cabeça: biomecânica (com tornozelo e giro do
# pé), corpo×shape, perna×corpo, folga dos pés que estão em pé na face de baixo (agora em cima), em todos os quadros.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
def folga_cima(l, n_):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None
    for i_ in _PE[l]:
        v = vs[i_]; h = arv.ray_cast(v + n_ * 0.002, -n_, 0.25)
        if h[0] is not None:
            d = (v - h[0]).dot(n_); menor = d if menor is None or d < menor else menor
    return menor
for nome, pes in (("mn_casper", PES_CASPER), ("mn_darkslide", ('Left', 'Right'))):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]; n = int(a.frame_range[1]) + 1
    fora_t = []; xs_t = []; fol = []; pc = 0.0
    for f in range(n):
        sc.frame_set(f); upd(); n_ = -normal_shape()
        fo = bio.fora(bio.medir())
        for l in ('Left', 'Right'):
            if abs(inversao(l)) > 30: fo.append((l + '_giro_pe', round(inversao(l))))
            t = torn_real(l)
            if t < -20 or t > 35: fo.append((l + '_tornozelo', round(t)))
        if fo: fora_t.append((f, fo[:2]))
        x = corpo_x_obj(DECK)
        if x: xs_t.append((f, x))
        fol.append(tuple(None if folga_cima(l, n_) is None else round(folga_cima(l, n_) * 1000) for l in pes))
        if f % 3 == 0:
            vs = _malha(); pc = max(pc, *(medir_membro(mb, vs)['corpo'][0] for mb in ('perna_Left', 'perna_Right')))
    print(f"ESP {nome}: biomec fora {len(fora_t)} {fora_t[:2]} | corpo×shape {len(xs_t)} {xs_t[:2]} | perna×corpo {pc*1000:.1f} mm | folga {pes} mm {fol[::10]}")

# 18/10/2026 — Pé solto 3–5 mm no tailslide/lipslide: em cada quadro, o pé que está acima do shape (1,5–30 mm na malha) desce
# pela normal até a sola ficar a 1 mm (IK, o pé mantém o giro); se entrar no shape, a perna cruzar ou a biomecânica piorar,
# desfaz. Grava UpLeg/Leg/Foot. Uso: ACOES_E = [...] → exec
import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
MS = [o for o in SK.children_recursive if o.type == 'MESH']


def folga_l(l, nrm):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; sobre = 0
    for i in _PE[l]:
        v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    return menor if sobre >= 10 else None


for nome in ACOES_E:
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    N = int(a.frame_range[1]) + 1; feitos = 0; desfeitos = 0; motivo = []
    livre = set(range(a['livre'][0], a['livre'][1] + 1)) if 'livre' in a else set()
    for f in range(N):
        if f in livre: continue                                            # shape girando de propósito
        sc.frame_set(f); upd(); nrm = normal_shape(); nrm = nrm if nrm.z > 0 else -nrm
        mexeu = set()
        for _ in range(40):                                                # perna cruzando o shape/rodas, ou pé dentro: o pé sobe 1 mm
            xs = {k.split('_')[1] for k in corpo_x_obj(DECK) if k.startswith('perna')}
            for o in MS[1:]: xs |= {k.split('_')[1] for k in corpo_x_obj(o) if k.startswith('perna')}
            pp = pe_no_shape(DECK, nrm, -10.0); xs |= {l for l in pp if pp[l][0] > 0.0012}
            if not xs: break
            for l_ in xs: pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001); mexeu.add(l_)
        for l_ in mexeu:
            for o in (l_ + 'UpLeg', l_ + 'Leg', l_ + 'Foot'):
                P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
        for l in ('Left', 'Right'):
            g = folga_l(l, nrm)
            if g is None or g <= 0.0015 or g > 0.03: continue
            antes = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}; nb = len(bio.fora(bio.medir()))
            for _ in range(4):
                g = folga_l(l, nrm)
                if g is None or abs(g - 0.001) < 0.0005: break
                pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
            ruim = max(v[0] for v in pe_no_shape(DECK, nrm, -10.0).values()) > 0.0015 or [k for k in corpo_x_obj(DECK) if l in k] \
                or len(bio.fora(bio.medir())) > nb or abs(inversao(l)) > 30 or not (-20 <= torn_real(l) <= 35)
            if ruim:                                                       # a perna não alcança direito: o QUADRIL desce o que falta
                for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes[o]; upd()   # pai antes do filho, um por vez
                outro = 'Right' if l == 'Left' else 'Left'; g0 = folga_l(l, nrm)
                if g0 is None: desfeitos += 1; continue
                todos = {pb.name: pb.matrix.copy() for pb in P if not pb.name.endswith('Bind')}
                fixo = (PH(outro + 'Foot'), (W @ P[outro + 'Foot'].matrix).to_3x3().normalized())
                mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (g0 - 0.001)); P['Hips'].matrix = mh; upd()
                ik2(outro + 'UpLeg', outro + 'Leg', outro + 'Foot', fixo[0], polo(outro)); manter_pe(outro, fixo[1])
                for _ in range(4):
                    g = folga_l(l, nrm)
                    if g is None or abs(g - 0.001) < 0.0005: break
                    pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
                ruim = max(v[0] for v in pe_no_shape(DECK, nrm, -10.0).values()) > 0.0015 or [k for k in corpo_x_obj(DECK) if k.startswith('perna')]                     or len(bio.fora(bio.medir())) > nb or any(abs(inversao(x)) > 30 or not (-20 <= torn_real(x) <= 35) for x in ('Left', 'Right'))                     or (PH(outro + 'Foot') - fixo[0]).length > 0.002
                if ruim:
                    motivo.append((f, l[0], round(g0 * 1000), 'dentro' if max(v[0] for v in pe_no_shape(DECK, nrm, -10.0).values()) > 0.0015 else 'cruza' if [k for k in corpo_x_obj(DECK) if k.startswith('perna')] else 'outro_pe' if (PH(outro + 'Foot') - fixo[0]).length > 0.002 else 'biomec:' + str([x[:2] for x in bio.fora(bio.medir())][:1]) + f" inv{round(inversao(l))} torn{round(torn_real(l))}"))
                    for pb in P:                                           # pai antes do filho, atualizando um por vez
                        if pb.name in todos: pb.matrix = todos[pb.name]; upd()
                    desfeitos += 1
                else:
                    feitos += 1
                    for pb in P:
                        if not pb.name.endswith('Bind'): pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
            else: feitos += 1
            for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'):
                P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
    print(f"ENCOSTAR {nome}: {feitos} pés encostados, {desfeitos} desfeitos {motivo}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

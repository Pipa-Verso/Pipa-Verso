# 18/10/2026 — Conferência do que o PLAYER TOCA (ações assadas vm_*), quadro a quadro, só lê. Nada é transformado na hora:
# o que é medido aqui é exatamente o que aparece. Por quadro:
#  • shape (malha avaliada: tábua + 4 rodas) × corrimão (cilindro exato): vértice dentro = falha; folga do contato;
#  • shape × chão real (z do chão): vértice abaixo = falha;
#  • corpo × shape, corpo × rodas, corpo × corrimão (triângulos que se cruzam);
#  • pés: folga sola–shape > 3 mm ou pé fora do shape (fora dos quadros 'livre' do flip); pé dentro do shape; pé no chão;
#  • biomecânica (todas as juntas + tornozelo real + giro do pé) e comprimento dos ossos da perna (±1%).
# Uso: VM = ['vm_...', ...] (vazio = todas) → exec
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
MS = [o for o in SK.children_recursive if o.type == 'MESH']; RAIO = 0.025
trilho = bpy.data.objects.get("_Ver_Trilho")
Bd = G.data.bones
_LC = {l: (Bd[l + 'Foot'].head_local - Bd[l + 'Leg'].head_local).length for l in ('Left', 'Right')}
_LX = {l: (Bd[l + 'Leg'].head_local - Bd[l + 'UpLeg'].head_local).length for l in ('Left', 'Right')}


def verts_deck():
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
    return out


def folga_n(nrm):
    """folga_pe com a normal de CIMA do shape (no darkslide o shape está de ponta-cabeça: a face de cima é a de baixo)."""
    vs = _malha(); arv = _bvh_obj(DECK); out = {}
    for l, idx in _PE.items():
        menor = None; sobre = 0
        for i in idx:
            v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
            if h[0] is None: continue
            sobre += 1; d = (v - h[0]).dot(nrm)
            if menor is None or d < menor: menor = d
        out[l] = menor if sobre >= 10 else None
    return out


lista = globals().get("VM") or sorted(a.name for a in bpy.data.actions if a.name.startswith("vm_") and not a.name.endswith("_skate"))
tudo_ok = True
for nome in lista:
    a = bpy.data.actions[nome]; b = bpy.data.actions[nome + "_skate"]; N = int(a.frame_range[1]) + 1
    G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)   # ação sem chave do boneco: no lugar
    G.animation_data.action = a; SK.animation_data.action = b
    livre = set(range(a['livre'][0], a['livre'][1] + 1)) if 'livre' in a else set()
    tm = a.get('trilho')
    if tm and trilho:
        Mt = Matrix([tm[0:4], tm[4:8], tm[8:12], tm[12:16]]); trilho.matrix_world = Mt; trilho.hide_set(False)
        o_ = Mt.translation.copy(); d_ = Mt.col[2].to_3d(); comp = d_.length; d_.normalize()
    elif trilho: trilho.hide_set(True)
    no_tr = []; folga_tr = []; chao = []; xs = []; xtr = []; solto = []; fora = []; dentro = []; pe_chao = []; bio_ = []; osso = []; membro = []
    for f in range(N):
        sc.frame_set(f); upd(); vs = verts_deck()
        if tm:
            menor = 9.0
            for v in vs:
                r_ = v - o_; u = r_.dot(d_)
                if abs(u) > comp / 2: continue
                dd = (r_ - d_ * u).length - RAIO; menor = min(menor, dd)
            folga_tr.append(menor)
            if menor < -0.0005: no_tr.append((f, round(menor * 1000, 1)))
            if corpo_x_obj(trilho): xtr.append(f)
        zmin = min(v.z for v in vs)
        if zmin < CHAO - 0.001: chao.append((f, round((zmin - CHAO) * 1000)))
        x = corpo_x_obj(DECK)
        for o in MS[1:]:
            if corpo_x_obj(o): x['roda_' + o.name] = 1
        if x: xs.append((f, list(x)[:2]))
        nrm = normal_shape(); nrm = nrm if nrm.z > 0 else -nrm
        if f not in livre:
            for l, g in folga_n(nrm).items():
                if l[0] in a.get('sem_folga', []): continue
                if l[0] in a.get('pe_por_baixo', []):                         # pé segurando por baixo: peito do pé até a lixa
                    vs_ = _malha(); arv_ = _bvh_obj(DECK); gb = None; nb_ = 0
                    for i in _PE[l]:
                        h = arv_.ray_cast(vs_[i] - nrm * 0.002, nrm, 0.10)
                        if h[0] is None: continue
                        nb_ += 1; d_ = (h[0] - vs_[i]).dot(nrm); gb = d_ if gb is None or d_ < gb else gb
                    # contato = quanto a MALHA do pé precisa andar na direção do shape até encostar (faces, não vértices)
                    ids_ = set(_PE[l]); pol_ = [p_ for p_ in _POLYS if p_[0] in ids_]; anda = None
                    for k_ in range(1, 25):
                        d_ = 0.0005 * k_; vv = [v + nrm * d_ for v in vs_]
                        if BVHTree.FromPolygons(vv, pol_).overlap(arv_): anda = d_; break
                    if gb is None or nb_ < 12: fora.append((f, l[0] + '_baixo'))
                    elif anda is None or anda > 0.002: solto.append((f, l[0] + '_baixo', None if anda is None else round(anda * 1000, 1)))
                    continue
                if g is None: fora.append((f, l[0]))
                elif g > 0.004: solto.append((f, l[0], round(g * 1000)))
        pp = pe_no_shape(DECK, nrm, CHAO)
        for l_ in list(pp):                                                   # pé por baixo do shape: "dentro" medido de cima não vale
            if l_[0] in a.get('pe_por_baixo', []): pp[l_] = (0.0, pp[l_][1])
        if f not in livre and max(v[0] for v in pp.values()) > 0.0015:     # no flip o shape está girando: vale o corpo×shape
            dentro.append((f, round(max(v[0] for v in pp.values()) * 1000)))
        if max(v[1] for v in pp.values()) > 0.0015: pe_chao.append(f)
        fo = bio.fora(bio.medir())
        for l in ('Left', 'Right'):
            if abs(inversao(l)) > 30: fo.append((l + '_giro_pe', round(inversao(l))))
            t = torn_real(l)
            if t < -20 or t > 35: fo.append((l + '_tornozelo', round(t)))
            c = (P[l + 'Foot'].head - P[l + 'Leg'].head).length / _LC[l]; xx = (P[l + 'Leg'].head - P[l + 'UpLeg'].head).length / _LX[l]
            if abs(c - 1) > 0.01 or abs(xx - 1) > 0.01: osso.append((f, l[0], round(c, 2), round(xx, 2)))
        if fo: bio_.append((f, fo[:2]))
        if f % 2 == 0:
            vsc = _malha()
            for mb in ('perna_Left', 'perna_Right', 'braco_Left', 'braco_Right'):
                m = medir_membro(mb, vsc)
                for alvo in ('corpo', 'membro'):
                    if m[alvo][0] > 0.002: membro.append((f, mb, alvo, round(m[alvo][0] * 1000, 1)))
    ok = not (no_tr or chao or xs or xtr or solto or fora or dentro or pe_chao or bio_ or osso or membro)
    tudo_ok &= ok
    tr = f"shape×corrimão dentro {len(no_tr)} {no_tr[:3]} (contato {min(folga_tr) * 1000:.1f}..{max(folga_tr) * 1000:.1f} mm) | corpo×corrimão {len(xtr)} {xtr[:3]} | " if tm else ""
    print(f"VM {'OK ' if ok else 'RUIM'} {nome}: {N} q | {tr}shape×chão {len(chao)} {chao[:3]} | corpo×shape {len(xs)} {xs[:3]} | pé solto>4mm {len(solto)} {solto[:3]} | pé fora do shape {len(fora)} {fora[:3]} | pé dentro {len(dentro)} {dentro[:3]} | pé×chão {len(pe_chao)} | biomec {len(bio_)} {bio_[:2]} | osso {len(osso)} | membro×corpo {len(membro)} {membro[:3]}")
print("CONFERIR_VM", "TUDO OK" if tudo_ok else "TEM FALHA")

# 18/10/2026 — SEM TREMOR no que toca (vm_*). Trancos medidos por tremor_vm.py: emenda pop→ar e ar→pouso das aéreas (joelho
# 30 cm/q²), quadril descido em quadro isolado nos grinds/manuals, mão pulando nos clipes de grind. Aqui, por ação:
#  1. quadril (posição + giro), coluna, pescoço, cabeça, ombros, braços, antebraços e mãos: suavização gaussiana no tempo (σ
#     SIGMA quadros; a ação em laço não mistura o fim com o começo);
#  2. pés: nos quadros em que estão no shape, voltam EXATAMENTE para onde estavam (posição e giro, IK) — o contato não muda;
#     no giro do flip (livre) o caminho do pé também é suavizado;
#  3. confere de novo com conferir_vm e tremor_vm depois.
# Uso: VM_S = [...] (vazio = todas) → exec
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
SIGMA = globals().get("SIGMA", 1.2)
CORPO_S = [pb.name for pb in P if not pb.name.endswith('Bind') and not any(pb.name.startswith(l + b) for l in ('Left', 'Right') for b in ('Foot', 'ToeBase'))
           and not any(k in pb.name for k in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))]
lista = globals().get("VM_S") or sorted(a.name for a in bpy.data.actions if a.name.startswith("vm_") and not a.name.endswith("_skate") and 'livre' not in a and a.frame_range[1] > 30)


def pesos(N, f):
    w = [math.exp(-0.5 * ((k - f) / SIGMA) ** 2) for k in range(N)]; s = sum(w); return [x / s for x in w]


for nome in lista:
    a = bpy.data.actions[nome]; b = bpy.data.actions[nome + "_skate"]; N = int(a.frame_range[1]) + 1
    G.animation_data.action = a; SK.animation_data.action = b
    livre = set(range(a['livre'][0], a['livre'][1] + 1)) if 'livre' in a else set()
    loc = {n: [] for n in CORPO_S}; rot = {n: [] for n in CORPO_S}; pe = {l: [] for l in ('Left', 'Right')}
    for f in range(N):
        sc.frame_set(f); upd()
        for n in CORPO_S: loc[n].append(P[n].location.copy()); rot[n].append(P[n].rotation_quaternion.copy())
        Td = SK.matrix_world @ M0.inverted(); Tdi = Td.inverted()                # pé no espaço do SHAPE (contato preservado ao suavizar)
        for l in pe: pe[l].append((Tdi @ PH(l + 'Foot'), Tdi.to_3x3().normalized() @ (W @ P[l + 'Foot'].matrix).to_3x3().normalized(), Td.copy()))
    # suavizados (quaternions no mesmo hemisfério)
    sloc = {}; srot = {}
    for n in CORPO_S:
        qs = rot[n]
        for i in range(1, N):
            if qs[i].dot(qs[i - 1]) < 0: qs[i] = -qs[i]
        sloc[n] = []; srot[n] = []
        for f in range(N):
            w = pesos(N, f)
            sloc[n].append(sum((loc[n][k] * w[k] for k in range(N)), Vector((0, 0, 0))))
            q = Quaternion((sum(qs[k][i] * w[k] for k in range(N)) for i in range(4))); q.normalize(); srot[n].append(q)
    spe = {}
    for l in pe:                                                              # pé suavizado no espaço do shape → mundo do quadro
        spe[l] = []; qs = [x[1].to_quaternion() for x in pe[l]]
        for i in range(1, N):
            if qs[i].dot(qs[i - 1]) < 0: qs[i] = -qs[i]
        for f in range(N):
            w = pesos(N, f); p = sum((pe[l][k][0] * w[k] for k in range(N)), Vector((0, 0, 0)))
            q = Quaternion([sum(qs[k][i] * w[k] for k in range(N)) for i in range(4)]); q.normalize(); Td = pe[l][f][2]
            spe[l].append((Td @ p, Td.to_3x3().normalized() @ q.to_matrix()))
    MS_ = [o for o in SK.children_recursive if o.type == 'MESH']
    def estado():
        nrm_ = normal_shape(); nrm_ = nrm_ if nrm_.z > 0 else -nrm_; vs_ = _malha(); arv_ = _bvh_obj(DECK); gm = 0.0
        for l_, idx in _PE.items():
            if l_[0] in a.get('sem_folga', []): continue
            menor = None
            for i in idx:
                h = arv_.ray_cast(vs_[i] + nrm_ * 0.002, -nrm_, 0.25)
                if h[0] is not None:
                    d_ = (vs_[i] - h[0]).dot(nrm_); menor = d_ if menor is None or d_ < menor else menor
            if menor is not None: gm = max(gm, menor)
        cz = bool([k for k in corpo_x_obj(DECK) if k.startswith('perna')]) or any(corpo_x_obj(o) for o in MS_[1:])
        return len(bio.fora(bio.medir())) + sum(abs(inversao(x)) > 30 or not (-20 <= torn_real(x) <= 35) for x in ('Left', 'Right')), cz, gm
    falta = 0.0; voltou = []
    for f in range(N):
        sc.frame_set(f); upd(); e0 = estado(); orig = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P if not pb.name.endswith('Bind')}
        for n in CORPO_S:                                                     # pai antes do filho (ordem do esqueleto)
            P[n].location = sloc[n][f]; P[n].rotation_quaternion = srot[n][f]
        upd()
        for l in ('Left', 'Right'):
            alvo, r_ = spe[l][f]
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, r_)
            falta = max(falta, (PH(l + 'Foot') - alvo).length if f not in livre else 0.0)
        e1 = estado()
        if e1[0] > e0[0] or (e1[1] and not e0[1]) or e1[2] > max(e0[2], 0.003) + 0.0005:   # piorou: este quadro fica como era
            for pb in P:
                if pb.name in orig: pb.location, pb.rotation_quaternion = orig[pb.name]
            upd(); voltou.append(f)
        for n in CORPO_S:
            P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        for l in ('Left', 'Right'):
            for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'):
                P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
    print(f"SUAVIZAR {nome}: {N} q | pé fora do lugar depois (no shape) {falta * 1000:.1f} mm | quadros que voltaram ao original {voltou}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

# -*- coding: utf-8 -*-
"""Conferência por CÓDIGO (lei feedback-so-codigo-sem-medir): mede as juntas das 8 animações do item 14 direto dos dados do
FBX aprovado (nós posados quadro a quadro), com a MESMA conta da classe Biomecanica (tools/animacao/biomecanica.py, portada para
numpy: geometria dos segmentos comparada ao repouso, limites LIMITES de lá) + a torção mão × antebraço e a dos ossos
ForeArmTwist*Bind (lei: ≤ 36° cada). Saída: juntas_i14.json + resumo no terminal.
O repouso é o rest do Blender (repouso_genies_armature.json, provado em validacao_conversor.json)."""
import sys, os, json, math
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import fbx_leitor as F
import converter_poses as C

exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read().split("import bpy")[0])   # só o cabeçalho
LIMITES = None
src = open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/biomecanica.py", encoding="utf-8").read()
i0 = src.index("LIMITES = {"); i1 = src.index("}", i0) + 1
exec(src[i0:i1])
LIM_TWIST = 36.0


def nrm(v):
    n = np.linalg.norm(v); return v / n if n > 1e-12 else v


def ang(a, b): return math.degrees(math.acos(max(-1.0, min(1.0, float(np.dot(nrm(a), nrm(b)))))))


def signed(a, b, eixo):
    a = a - eixo * np.dot(a, eixo); b = b - eixo * np.dot(b, eixo)
    if np.linalg.norm(a) < 1e-6 or np.linalg.norm(b) < 1e-6: return 0.0
    a = nrm(a); b = nrm(b)
    return math.degrees(math.atan2(float(np.dot(np.cross(a, b), eixo)), float(np.dot(a, b))))


def asin(x): return math.degrees(math.asin(max(-1.0, min(1.0, x))))


class BioNumpy:
    """Biomecanica com h(osso) = posição e R(osso) = rotação no espaço do armature (dicionários)."""

    def __init__(self, H0, R0):
        self.R0 = R0
        self.H = H0; self.R = R0
        up = nrm(H0['Neck'] - H0['Hips'])
        right = H0['RightUpLeg'] - H0['LeftUpLeg']; right = nrm(right - up * np.dot(right, up))
        fwd = nrm(np.cross(up, right))
        if np.dot(H0['RightToeBase'] - H0['RightFoot'], fwd) < 0: fwd = -fwd; right = -right
        self.ax0 = (fwd, right, up)
        self.rest = self._bruto()

    def frame(self, b):
        D = self.R[b] @ self.R0[b].T
        return tuple(nrm(D @ a) for a in self.ax0)

    def _bruto(self):
        h = lambda b: self.H[b]; d = lambda a, b: nrm(h(b) - h(a)); m = {}
        fp, rp, upp = self.frame('Hips'); fc, rc, upc = self.frame('Spine2'); fh, rh, uph = self.frame('Head')
        m['coluna_flex'] = math.degrees(math.atan2(np.dot(upc, fp), np.dot(upc, upp))); m['coluna_lat'] = asin(np.dot(upc, rp)); m['coluna_rot'] = signed(rp, rc, upp)
        m['pescoco_flex'] = math.degrees(math.atan2(np.dot(uph, fc), np.dot(uph, upc))); m['pescoco_lat'] = asin(np.dot(uph, rc)); m['pescoco_rot'] = signed(rc, rh, upc)
        for l in ('Right', 'Left'):
            out = rp if l == 'Right' else -rp
            t = d(l + 'UpLeg', l + 'Leg'); hf = math.atan2(np.dot(t, fp), -np.dot(t, upp))
            m[l + '_quadril_flex'] = math.degrees(hf); m[l + '_quadril_abd'] = asin(np.dot(t, out))
            s = d(l + 'Leg', l + 'Foot'); f = d(l + 'Foot', l + 'ToeBase'); a_ = ang(t, s)
            n_leg = np.cross(t, s) if a_ > 15 else np.cross(t, f)
            if np.linalg.norm(n_leg) < 1e-6: n_leg = out.copy()
            n_leg = nrm(n_leg)
            if np.dot(n_leg, out) < 0: n_leg = -n_leg
            m[l + '_quadril_rot'] = signed(out, n_leg, t) * (1 if l == 'Right' else -1)
            frente_t = fp * math.cos(hf) + upp * math.sin(hf); frente_t = nrm(frente_t - t * np.dot(frente_t, t))
            dobra = s - t * np.dot(t, s)
            if np.linalg.norm(dobra) > 1e-6:
                dobra = nrm(dobra); pf = np.dot(dobra, frente_t)
                m[l + '_joelho_flex'] = a_ if pf <= 0.25 else 0.0; m[l + '_joelho_hiperext'] = a_ if pf > 0.25 else 0.0
            else: m[l + '_joelho_flex'] = 0.0; m[l + '_joelho_hiperext'] = 0.0
            m[l + '_joelho_rot'] = asin(np.dot(f, n_leg)) * (1 if l == 'Right' else -1)
            m[l + '_tornozelo'] = ang(s, f)
            outc = rc if l == 'Right' else -rc
            a = d(l + 'Arm', l + 'ForeArm')
            m[l + '_ombro_flex'] = math.degrees(math.atan2(np.dot(a, fc), -np.dot(a, upc))); m[l + '_ombro_abd'] = asin(np.dot(a, outc))
            fr_ = d(l + 'ForeArm', l + 'Hand'); a2 = ang(a, fr_)
            dobra = fr_ - a * np.dot(a, fr_)
            m[l + '_cotovelo_flex'] = a2; m[l + '_cotovelo_hiperext'] = 0.0
            if np.linalg.norm(dobra) > 1e-6 and a2 > 8:
                dobra = nrm(dobra)
                if np.dot(dobra, fc) < -0.6 and m[l + '_ombro_flex'] < 100 and m[l + '_ombro_abd'] < 60: m[l + '_cotovelo_hiperext'] = a2
            ffa, rfa, _ = self.frame(l + 'ForeArm')
            hd = d(l + 'Hand', l + 'HandMiddle1'); a3 = ang(fr_, hd)
            dobra = hd - fr_ * np.dot(fr_, hd)
            if np.linalg.norm(dobra) > 1e-6:
                dobra = nrm(dobra); m[l + '_punho'] = a3 * np.dot(dobra, ffa); m[l + '_punho_lat'] = a3 * np.dot(dobra, rfa) * (1 if l == 'Right' else -1)
            else: m[l + '_punho'] = 0.0; m[l + '_punho_lat'] = 0.0
        return m

    def medir(self, H, R):
        self.H, self.R = H, R
        b = self._bruto(); r = self.rest; m = {}
        for k, v in b.items():
            base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k
            if base == 'tornozelo': m[k] = -(v - r[k])
            elif base in ('punho', 'punho_lat', 'coluna_flex', 'coluna_lat', 'pescoco_flex', 'pescoco_lat', 'joelho_rot'): m[k] = v - r[k]
            elif base in ('joelho_flex', 'cotovelo_flex'): m[k] = max(0.0, v - r[k])
            else: m[k] = v
        return m


def torcao(Rpai, Rfilho, Rpai0, Rfilho0, eixo_local_pai):
    """Giro (graus) do filho em volta do eixo do osso pai, relativo ao repouso (swing-twist da rotação relativa)."""
    rel = (Rpai.T @ Rfilho) @ (Rpai0.T @ Rfilho0).T
    q = C.quat(rel)   # (x,y,z,w)
    e = nrm(eixo_local_pai)
    p = np.dot(q[:3], e)
    tw = 2 * math.degrees(math.atan2(p, q[3]))
    return (tw + 180) % 360 - 180


def main():
    cena = F.Cena(r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx")
    rr = {o: np.array(v) for o, v in json.load(open(os.path.join(AQUI, "repouso_genies_armature.json"))).items()}
    for o in rr:
        u, _, vt = np.linalg.svd(rr[o]); rr[o] = u @ vt
    # repouso das posições: cinemática direta com as translações locais do FBX (fixas: comprimentos dos ossos) e as rotações do rest
    id2 = {mid: nm for mid, (nm, _, _) in cena.modelos.items()}
    pai_nome = {id2[c]: id2[p] for c, p in cena.pai.items()}
    g0 = cena.globais(cena.takes()['pinca'][0], 0); A0i = np.linalg.inv(g0['Genies'])
    H0 = {'Hips': (A0i @ g0['Hips'][:, 3])[:3]}
    RR = dict(rr)
    def rot_rest(o):
        # nós intermediários (…Bind) fora da lista: rest = rest do pai · giro local fixo do FBX (não animado)
        if o not in RR:
            pr = cena.modelos[cena.por_nome[o]][1]
            RR[o] = rot_rest(pai_nome[o]) @ F.euler(pr.get('Lcl Rotation', [0, 0, 0]))
        return RR[o]
    def cabeca(o):
        if o in H0: return H0[o]
        p = pai_nome[o]
        T = np.array(cena.modelos[cena.por_nome[o]][1].get('Lcl Translation', [0, 0, 0]), dtype=float)
        H0[o] = cabeca(p) + rot_rest(p) @ T
        return H0[o]
    # Lcl de um filho está no referencial do nó pai (com o giro de eixo do Blender, que é o mesmo do rest de rr[p])
    for o in C.OSSOS: cabeca(o)
    bio = BioNumpy(H0, rr)
    twist_nos = {l: [n for n in (f"{l}ForeArmTwist1Bind", f"{l}ForeArmTwist2Bind", f"{l}ForeArmTwist3Bind") if n in cena.por_nome] for l in ("Left", "Right")}
    rel = {}
    for tk in C.TAKES_I14:
        sid, a, b = cena.takes()[tk]; n = int(round((b - a) / (F.TICKS / 24))) + 1
        pior = {}; fora = []; tw_max = {"Left": 0.0, "Right": 0.0}; twb_max = {"Left": 0.0, "Right": 0.0}
        rest_tw = {}
        for i in range(n):
            g = cena.globais(sid, a + i * F.TICKS / 24); Ai = np.linalg.inv(g['Genies'])
            H = {o: (Ai @ g[o][:, 3])[:3] for o in C.OSSOS}
            R = {o: C.rot(Ai @ g[o]) for o in C.OSSOS}
            m = bio.medir(H, R)
            for k, v in m.items():
                if k not in pior or abs(v) > abs(pior[k][0]): pior[k] = (round(v, 1), i)
                base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k
                lo, hi = LIMITES[base]
                if v < lo - 0.5 or v > hi + 0.5: fora.append((i, k, round(v, 1), (lo, hi)))
            for l in ("Left", "Right"):
                # torção mão × antebraço em volta do eixo cotovelo→punho (no referencial do antebraço)
                eixo = R[l + 'ForeArm'].T @ nrm(H[l + 'Hand'] - H[l + 'ForeArm'])
                t = torcao(R[l + 'ForeArm'], R[l + 'Hand'], rr[l + 'ForeArm'], rr[l + 'Hand'], eixo)
                tw_max[l] = max(tw_max[l], abs(t))
        rel[tk] = dict(quadros=n, fora=fora, torcao_mao_antebraco_max=tw_max,
                       pior={k: v for k, v in pior.items() if any(s in k for s in ('cotovelo', 'punho', 'ombro', 'pescoco', 'coluna', 'joelho', 'tornozelo'))})
        print(f"{tk:11s} q={n:3d} fora={len(fora):3d}  cotovelo D/E={pior['Right_cotovelo_flex'][0]:6.1f}/{pior['Left_cotovelo_flex'][0]:6.1f}"
              f"  punho D/E={pior['Right_punho'][0]:6.1f}/{pior['Left_punho'][0]:6.1f}  lat D/E={pior['Right_punho_lat'][0]:6.1f}/{pior['Left_punho_lat'][0]:6.1f}"
              f"  torção mão×antebraço D/E={tw_max['Right']:5.1f}/{tw_max['Left']:5.1f}")
        if fora: print("   FORA:", fora[:6])
    rel["_twist_nos_no_fbx"] = twist_nos
    json.dump(rel, open(os.path.join(AQUI, "juntas_i14.json"), "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__" and len(sys.argv) == 1:
    main()


def conferir_twist_json(pasta=os.path.join(AQUI, "poses")):
    """Lê os pose_i14_*.json gerados e mede o giro de CADA junta da cadeia antebraço → Twist1 → Twist2 → Twist3 (lei ≤ 36°) e a
    sobra mão × Twist3 em volta do eixo (= T/4)."""
    def q2m(q):
        x, y, z, w = q
        return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    res = {}
    for tk in C.TAKES_I14:
        d = json.load(open(os.path.join(pasta, "pose_i14_" + tk + ".json")))
        n = len(d["ossos"]); r = np.array(d["rot"]).reshape(d["quadros"], n, 4); ix = {o: i for i, o in enumerate(d["ossos"])}
        pior = 0.0
        for f in range(d["quadros"]):
            for l in ("Left", "Right"):
                cad = [l + "ForeArm"] + [f"{l}ForeArmTwist{k}Bind" for k in (1, 2, 3)]
                for a, b in zip(cad, cad[1:]):
                    rel = q2m(r[f, ix[b]]) @ q2m(r[f, ix[a]]).T
                    ang = math.degrees(math.acos(max(-1.0, min(1.0, (np.trace(rel) - 1) / 2))))
                    pior = max(pior, ang)
        res[tk] = round(pior, 1)
    return res


if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "twist":
    r = conferir_twist_json(); print("giro por junta da cadeia antebraço→Twist1→2→3 (máx, graus):", r)
    json.dump(r, open(os.path.join(AQUI, "twist_i14.json"), "w"), indent=1)

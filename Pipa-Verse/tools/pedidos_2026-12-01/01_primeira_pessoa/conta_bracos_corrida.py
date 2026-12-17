# -*- coding: utf-8 -*-
"""02/12/2026 (lote 01/12, item 1): conta, FORA do Unity, do alvo da mão da corrida na 1ª pessoa.

Lê o esqueleto de repouso do avatar do jogador (Genies_Jogador.prefab, texto YAML: posição/rotação local e pai de cada osso),
põe o olho como o AvatarJogador.MedirOlho (osso Head + 0,075 m para cima + 0,11 m para a frente do corpo) e confere, para o
alvo AjustesPipaJogador.maoCorridaTela nos olhares de -15°, 0° e +15° (pitchMaosCorrida) e acima:
  - alcance: distância ombro → punho-alvo ≤ braço + antebraço (senão o braço estica travado);
  - cotovelo pela lei dos cossenos dentro de 5…140° (Braco prende; a lei é 0…145°);
  - ângulo da mão abaixo do centro da tela < meio campo vertical (65°/2) → a mão entra no quadro;
  - mão à frente da superfície do peito (frente do osso Spine2 + raio do braço) → não entra no tronco.
Uso: python conta_bracos_corrida.py
"""
import math, re, sys, io

PREFAB = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvataresOffline\Jogador\Genies_Jogador.prefab"
TELA = (0.13, -0.065, 0.15)       # AjustesPipaJogador.maoCorridaTela (1ª tentativa de conta (0,17; −0,14; 0,30) não alcançava: ombro 16 cm atrás do olho)
FOV_V = 65.0                      # câmera principal (PROVA.txt do i01)
OLHO_CIMA, OLHO_FRENTE = 0.075, 0.11
LIM_PITCH = 15.0                  # AjustesPipaJogador.pitchMaosCorrida
RAIO_BRACO = 0.045                # raio típico do antebraço/mão do Genies (o código mede da malha a cada 30 quadros)
FRENTE_PEITO = 0.12               # pele do peito à frente do osso Spine2 (estimado; o código mede da malha)


def ler(path):
    txt = io.open(path, encoding="utf-8").read()
    docs = re.split(r"^--- !u!(\d+) &(\d+).*$", txt, flags=re.M)
    go_nome, tr = {}, {}
    for i in range(1, len(docs) - 2, 3):
        cls, fid, corpo = docs[i], docs[i + 1], docs[i + 2]
        if cls == "1":
            m = re.search(r"m_Name: (.*)", corpo)
            go_nome[fid] = m.group(1).strip() if m else ""
        elif cls == "4":
            g = re.search(r"m_GameObject: \{fileID: (\d+)\}", corpo).group(1)
            r = re.search(r"m_LocalRotation: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+), w: ([-\d.e]+)\}", corpo)
            p = re.search(r"m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", corpo)
            s = re.search(r"m_LocalScale: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", corpo)
            f = re.search(r"m_Father: \{fileID: (\d+)\}", corpo).group(1)
            tr[fid] = dict(go=g, r=tuple(map(float, r.groups())), p=tuple(map(float, p.groups())),
                           s=tuple(map(float, s.groups())) if s else (1, 1, 1), pai=f)
    return go_nome, tr


def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    tx, ty, tz = 2 * (y * vz - z * vy), 2 * (z * vx - x * vz), 2 * (x * vy - y * vx)
    return (vx + w * tx + (y * tz - z * ty), vy + w * ty + (z * tx - x * tz), vz + w * tz + (x * ty - y * tx))


def mundo(fid, tr, cache):
    if fid in cache: return cache[fid]
    t = tr[fid]
    if t["pai"] == "0" or t["pai"] not in tr:
        res = (t["p"], t["r"], t["s"])
    else:
        pp, pr, ps = mundo(t["pai"], tr, cache)
        lp = (t["p"][0] * ps[0], t["p"][1] * ps[1], t["p"][2] * ps[2])
        d = qrot(pr, lp)
        res = ((pp[0] + d[0], pp[1] + d[1], pp[2] + d[2]), qmul(pr, t["r"]), (ps[0] * t["s"][0], ps[1] * t["s"][1], ps[2] * t["s"][2]))
    cache[fid] = res
    return res


def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def norma(a): return math.sqrt(dot(a, a))


def main():
    go_nome, tr = ler(PREFAB)
    cache, pos = {}, {}
    for fid, t in tr.items():
        n = go_nome.get(t["go"], "")
        if n in ("Hips", "Spine2", "Neck", "Head", "RightArm", "RightForeArm", "RightHand", "LeftArm", "LeftForeArm", "LeftHand", "RightHandMiddle1", "LeftFoot", "LeftToeBase"):
            if n not in pos: pos[n] = mundo(fid, tr, cache)[0]
    falt = [n for n in ("Head", "RightArm", "RightForeArm", "RightHand", "Spine2") if n not in pos]
    if falt: print("faltam ossos:", falt); return 1
    # frente do corpo = do calcanhar para a ponta do pé (LeftFoot → LeftToeBase), no chão; direita = cima × frente → (fz, 0, −fx)
    pe = sub(pos["LeftToeBase"], pos["LeftFoot"]); fn = math.hypot(pe[0], pe[2]); frente = (pe[0] / fn, 0.0, pe[2] / fn)
    lado = (frente[2], 0.0, -frente[0])
    la = norma(sub(pos["RightForeArm"], pos["RightArm"])); lb = norma(sub(pos["RightHand"], pos["RightForeArm"]))
    olho = (pos["Head"][0] + frente[0] * OLHO_FRENTE, pos["Head"][1] + OLHO_CIMA, pos["Head"][2] + frente[2] * OLHO_FRENTE)
    # o prefab guarda o braço direito com o ombro girado (RightArm fora de simetria com LeftArm); o ombro usado é o ESQUERDO
    # espelhado no plano do meio do corpo (pelo quadril) — o mesmo esqueleto, sem a rotação guardada
    E = sub(pos["LeftArm"], pos["Hips"])
    S = tuple(pos["Hips"][i] + E[i] - 2 * dot(E, lado) * lado[i] for i in range(3))
    rel = sub(S, olho)
    print(f"braço {la:.3f} m + antebraço {lb:.3f} m = {la + lb:.3f} m")
    print(f"ombro D em relação ao olho: lado {dot(rel, lado):+.3f} cima {rel[1]:+.3f} frente {dot(rel, frente):+.3f} m")
    peito = sub(pos["Spine2"], olho)
    print(f"Spine2 em relação ao olho: cima {peito[1]:+.3f} frente {dot(peito, frente):+.3f} m")
    ok = True
    for pitch in (-30.0, -15.0, 0.0, 7.0, 15.0, 30.0):
        pm = max(-LIM_PITCH, min(LIM_PITCH, pitch)); r = math.radians(pm)
        cf = (frente[0] * math.cos(r), math.sin(r), frente[2] * math.cos(r))
        cu = (-frente[0] * math.sin(r), math.cos(r), -frente[2] * math.sin(r))
        x, y, z = TELA
        alvo = tuple(olho[i] + lado[i] * x + cu[i] * y + cf[i] * z for i in range(3))
        d = norma(sub(alvo, S))
        cosI = max(-1, min(1, (la * la + lb * lb - d * d) / (2 * la * lb)))
        flex = 180 - math.degrees(math.acos(cosI))
        # ângulo abaixo do centro da tela de VERDADE (câmera com o pitch real, não o limitado)
        rr = math.radians(pitch)
        cfr = (frente[0] * math.cos(rr), math.sin(rr), frente[2] * math.cos(rr))
        cur = (-frente[0] * math.sin(rr), math.cos(rr), -frente[2] * math.sin(rr))
        q = sub(alvo, olho)
        abaixo = math.degrees(math.atan2(-dot(q, cur), dot(q, cfr)))
        meio = FOV_V / 2
        # na tela: o centro da mão mais meio raio dela (a mão aparece pelo menos até o meio) abaixo da borda de baixo
        dentro = abaixo + 0.5 * math.degrees(math.atan2(RAIO_BRACO, norma(q))) < meio
        frente_peito = dot(sub(alvo, pos["Spine2"]), frente) - (FRENTE_PEITO + RAIO_BRACO)
        alcance = d <= la + lb
        flex_ok = 5 <= flex <= 140
        if abs(pitch) <= LIM_PITCH: ok &= alcance and flex_ok and dentro and frente_peito > 0
        print(f"olhar {pitch:+5.1f}°: ombro→alvo {d:.3f} m ({'alcança' if alcance else 'NÃO alcança'}), cotovelo {flex:5.1f}° "
              f"({'ok' if flex_ok else 'FORA'}), mão {abaixo:5.1f}° abaixo do centro (meio campo {meio:.1f}°: {'NA TELA' if dentro else 'fora'}), "
              f"folga do peito {frente_peito * 1000:+.0f} mm")
    print("RESULTADO:", "PASSA" if ok else "FALHA")
    return 0 if ok else 2


if __name__ == "__main__":
    sys.exit(main())

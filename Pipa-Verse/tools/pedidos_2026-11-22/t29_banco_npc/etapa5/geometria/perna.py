# -*- coding: utf-8 -*-
# Conta da perna sentada no banco (plano sagital), com a inclinação da coxa, conferida contra os logs e4/solido.
# Escala do avatar: AvatarJogador.cs linhas 47-48 e 396 -> Raiz.localScale = altura / (cadeia x 1,35); a cadeia já vem com a escala
# do Morador, então a perna no mundo = perna base x altura / (1,183 x 1,35), sem o 0,93…1,05.
# Medidas do esqueleto Genies: bindpose de tools/agentes_12-11/t02_manobras_bike1/rodada17_pose/calca_unity.json (avatar base).
import math, json, os, sys
import numpy as np
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
d = json.load(open(os.path.join(RAIZ, r"tools\agentes_12-11\t02_manobras_bike1\rodada17_pose\calca_unity.json"), encoding='utf-8'))
P = {}
for n, b in zip(d['ossos'], d['bindpose']):
    M = np.array(b, dtype=float).reshape(4, 4)
    for MM in (M, M.T):
        if abs(MM[3, 3] - 1) < 1e-6 and np.allclose(MM[3, :3], 0, atol=1e-6): P[n] = np.linalg.inv(MM)[:3, 3]; break
pos = np.array(d['pos'])
hip, kn, ft = P['LeftUpLegTwist1Bind'], P['LeftLegTwist1Bind'], P['LeftFootBind']
LT, LS, HA = float(np.linalg.norm(kn - hip)), float(np.linalg.norm(ft - kn)), float(ft[1])
def meia_espessura_atras(frac):
    yc = hip[1] + (kn[1] - hip[1]) * frac
    m = (np.abs(pos[:, 1] - yc) < 0.012) & (np.sign(pos[:, 0]) == np.sign(hip[0]))
    zc = hip[2] + (kn[2] - hip[2]) * frac
    return float(zc - pos[m, 2].min())          # do eixo do osso até a pele de trás (vira "de baixo" sentado)
RB, RT = meia_espessura_atras(0.10), meia_espessura_atras(0.50)   # debaixo do quadril / meio da coxa
PE = 0.13                                        # tornozelo -> ponta do pé (m, base); o osso do dedo não está na calça
print('BASE (avatar 1,60 m): coxa %.3f canela %.3f tornozelo %.3f | pele abaixo do eixo: no quadril %.3f, meio da coxa %.3f' % (LT, LS, HA, RB, RT))

# ---------- System.Random do .NET (semente) para ler a altura dos moradores extras
class NetRandom:
    MBIG = 2147483647
    def __init__(s, seed):
        s.a = [0] * 56; mj = 161803398 - abs(seed); s.a[55] = mj; mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55; s.a[ii] = mk; mk = mj - mk
            if mk < 0: mk += s.MBIG
            mj = s.a[ii]
        for _ in range(4):
            for i in range(1, 56):
                s.a[i] -= s.a[1 + (i + 30) % 55]
                if s.a[i] < -2147483648: s.a[i] += 4294967296
                if s.a[i] < 0: s.a[i] += s.MBIG
        s.i = 0; s.p = 21
    def sample(s):
        s.i = s.i + 1 if s.i + 1 < 56 else 1; s.p = s.p + 1 if s.p + 1 < 56 else 1
        r = s.a[s.i] - s.a[s.p]
        if r == s.MBIG: r -= 1
        if r < 0: r += s.MBIG
        s.a[s.i] = r; return r * (1.0 / s.MBIG)
    def next(s, n): return int(s.sample() * n)
def extras(qtd=136):
    r = NetRandom(2026); out = []
    for i in range(qtd):
        faixa = r.sample(); crianca = faixa < 0.3; idoso = faixa > 0.85; mulher = r.sample() < 0.5
        if not crianca: r.next(4)                 # corpo
        r.next(10); r.next(9 if mulher else 10)   # pele, cabelo
        if not idoso: r.next(5)                   # cor do cabelo
        x = r.sample(); alt = 1.30 + np.float32(x) * 0.18 if crianca else 1.56 + np.float32(x) * 0.14 if mulher else 1.66 + np.float32(x) * 0.18
        if not mulher and not crianca:
            if r.sample() < 0.35: r.next(2)       # barba
        r.next(6 if mulher else 9)                # top
        if crianca: r.next(4)
        else: r.next(8 if mulher else 9)          # baixo
        if idoso and not mulher: r.next(2)
        if not idoso: r.next(8)                   # pé
        r.next(13); r.next(8); r.next(6)          # tintas
        out.append(dict(nome='Morador da cidade %02d' % (i + 1), altura=float(alt), tipo='criança' if crianca else 'idoso' if idoso else 'adulto', sexo='F' if mulher else 'M'))
    return out
ex = extras()
NPCS = [('Malandro da praça', 1.80, 'adulto M (NpcsGenies.cs:144)')]
for n in (11, 1): NPCS.append((ex[n - 1]['nome'], ex[n - 1]['altura'], '%s %s (sorteio semente 2026)' % (ex[n - 1]['tipo'], ex[n - 1]['sexo'])))
alts = sorted(e['altura'] for e in ex)
print('moradores extras: %d; altura min %.2f mediana %.2f max %.2f' % (len(ex), alts[0], alts[len(alts) // 2], alts[-1]))

def D(k, lt, ls): return math.sqrt(lt * lt + ls * ls + 2 * lt * ls * math.cos(math.radians(k)))   # quadril->tornozelo com joelho dobrado k
def sentar(e, H, dq, folga=0.003):
    """Melhor pose sentada: quadril dq atrás da borda, pele do quadril a 'folga' do topo; coxa desce θ; canela ao chão.
    Devolve a pose de menor ponta de pé (tornozelo mais perto de 0) com coxa×borda >= 0, joelho 0–140°, tornozelo −35…+20°."""
    lt, ls, ha, rb, rt, pe = LT * e, LS * e, HA * e, RB * e, RT * e, PE * e
    hy = H + rb + folga; melhor = None
    for th10 in range(-300, 601):                 # θ = descida da coxa (graus; negativo = joelho mais alto que o quadril)
        th = math.radians(th10 / 10.0)
        kx, ky = -dq + lt * math.cos(th), hy - lt * math.sin(th)
        if kx < 0.02: continue
        folga_borda = (hy - dq * math.tan(th) - rt / math.cos(th)) - H     # pele de baixo da coxa na vertical da borda − topo
        if folga_borda < 0: continue
        for pf10 in range(0, 351, 5):             # flexão plantar (ponta do pé para baixo), 0…35°
            pf = math.radians(pf10 / 10.0)
            # tornozelo acima do chão quando a ponta toca: ha·cos + pe·sin
            ay = ha * math.cos(pf) + pe * math.sin(pf)
            dy = ky - ay
            if dy > ls or dy < 0: continue
            # canela: do joelho ao tornozelo; inclinação livre (para a frente ou para trás); joelho = ângulo coxa×canela
            for sx in (+1, -1):
                ax = kx + sx * math.sqrt(ls * ls - dy * dy)
                if sx < 0 and ax < 0.06 + pe * 0.3: continue           # calcanhar/canela não entram na frente do banco
                v1 = (kx + dq, ky - hy); v2 = (ax - kx, ay - ky)
                joelho = math.degrees(math.acos(max(-1, min(1, (v1[0] * v2[0] + v1[1] * v2[1]) / (lt * ls)))))
                if joelho > 140: continue
                cand = (pf10 / 10.0, abs(th10 / 10.0), dict(quadril=hy, theta=th10 / 10.0, joelho=joelho, plantar=pf10 / 10.0, folga_borda=folga_borda * 1000, joelho_alt=ky, pe_x=ax))
                if melhor is None or cand[:2] < melhor[:2]: melhor = cand
    return melhor[2] if melhor else None
def falta(e, H, dq):
    """Quanto o assento teria de baixar (mm) para a pose caber com tornozelo <= 35°."""
    for mm in range(0, 400, 2):
        if sentar(e, H - mm / 1000.0, dq): return mm
    return None

if __name__ == '__main__':
    print('\n=== 1. Conferência contra o log e4 (Malandro, Banco_026: clipe joelho 83°; depois subida 250 mm + frente 150 mm -> joelho 28°, pé no chão) ===')
    for sm in (1.0,):
        e = 1.80 / (1.183 * 1.35) * sm; lt, ls = LT * e, LS * e
        d1, d2 = D(83, lt, ls), D(28, lt, ls); best = None
        for a in np.arange(0.0, d1, 0.001):       # a = quadril atrás do tornozelo no clipe; h = quadril acima do tornozelo
            h = math.sqrt(d1 * d1 - a * a); err = abs(math.hypot(a - 0.15, h + 0.25) - d2)
            if best is None or err < best[0]: best = (err, a, h)
        err, a, h = best
        hq = h + HA * e                           # eixo do quadril acima do chão no clipe (pé chato)
        pele = hq - RB * e
        print('  escala x%.2f (%.3f): coxa %.3f canela %.3f | clipe: quadril %.0f mm atrás do tornozelo, eixo a %.3f m do chão, pele de baixo a %.3f m -> %.0f mm ABAIXO do topo de 0,46 m (erro do ajuste %.1f mm)' % (
            sm, e, lt, ls, a * 1000, hq, pele, (0.46 - pele) * 1000, err * 1000))
        hq2 = hq + 0.25; th = math.degrees(math.asin(max(-1, min(1, (hq2 - (ls * 1 + HA * e)) / lt)))) if True else 0
        # com subida 250: eixo do quadril, e a coxa (joelho 28°) desce quase na vertical: onde corta a borda
        ang_perna = math.degrees(math.atan2(h + 0.25, a - 0.15))           # direção quadril->tornozelo acima da horizontal
        print('      e4: eixo do quadril a %.3f m do chão (%.0f mm acima do topo); perna quase esticada a %.0f° da horizontal -> a coxa desce %.0f° e corta a borda (323 vért no log)' % (
            hq2, (hq2 - 0.46) * 1000, ang_perna, ang_perna - 14))
        # previsão independente: e3 (subida 109 mm, frente 140 mm) mediu joelho 65° E / 62° D
        d3 = math.hypot(a - 0.140, h + 0.109); c = (d3 * d3 - lt * lt - ls * ls) / (2 * lt * ls)
        print('      previsão para o e3 (subida 109 mm, frente 140 mm): joelho %.0f° (log e3: 65° / 62°)' % (math.degrees(math.acos(max(-1, min(1, c))))))
    print('  (o solido_log pediu > 171 mm de subida para o Malandro; essa medida era da malha inteira contra o banco, não só da coxa — a conta dos ossos não a reproduz)')
    print('\n=== 2. Pose sentada possível por NPC (quadril 187 mm atrás da borda, pele a 3 mm do topo) ===')
    for H, nb in ((0.46, 'Banco_026 (topo 0,580, chão 0,120)'), (0.479, 'Banco_passeio_013 (topo 0,600, chão 0,121)'), (0.49, 'alameda/bosque/palco (topo 0,49, chão 0)')):
        print(' ' + nb + ': assento %.3f m acima do chão' % H)
        for nome, alt, obs in NPCS:
            for sm in (1.0,):
                e = alt / (1.183 * 1.35) * sm
                r = sentar(e, H, 0.187)
                base = '   %-22s %.2f m x%.2f (%s): coxa %.3f canela %.3f tornozelo %.3f | ' % (nome, alt, sm, obs, LT * e, LS * e, HA * e)
                if r: print(base + 'CABE: quadril (eixo) a %.3f m, coxa desce %.1f°, joelho %.0f°, tornozelo −%.0f° (ponta), folga coxa×borda %.0f mm' % (r['quadril'], r['theta'], r['joelho'], r['plantar'], r['folga_borda']))
                else:
                    lt, ls, ha, rb, rt, pe = LT * e, LS * e, HA * e, RB * e, RT * e, PE * e
                    hy = H + rb + 0.003; thmax = math.degrees(math.atan(max(0.0, (rb + 0.003 - rt)) / 0.187))
                    ky = hy - lt * math.sin(math.radians(thmax)); alc = ls + ha * math.cos(math.radians(35)) + pe * math.sin(math.radians(35))
                    print(base + 'NÃO CABE: quadril (eixo) a %.3f m; coxa só pode descer %.1f° sem cortar a borda -> joelho a %.3f m; canela + pé na ponta (35°) alcançam %.3f m -> pé %.0f mm NO AR; o assento teria de baixar %s mm' % (
                        hy, thmax, ky, alc, (ky - alc) * 1000, falta(e, H, 0.187)))
    print('\n=== 3. E sentando mais na beirada (quadril de 187 a 60 mm atrás da borda)? ===')
    for nome, alt, obs in NPCS:
        for sm in (1.0,):
            e = alt / (1.183 * 1.35) * sm; achou = None
            for dq in (0.187, 0.15, 0.12, 0.09, 0.06):
                r = sentar(e, 0.46, dq)
                if r: achou = (dq, r); break
            print('   %-22s %.2f m x%.2f: %s' % (nome, alt, sm, 'cabe com o quadril a %.0f mm da borda: coxa desce %.1f°, joelho %.0f°, tornozelo −%.0f°, folga %.0f mm' % (achou[0] * 1000, achou[1]['theta'], achou[1]['joelho'], achou[1]['plantar'], achou[1]['folga_borda']) if achou else 'não cabe nem a 60 mm da borda (assento 0,46 m)'))
    print('\n=== 4. Quantos dos 136 moradores extras + Malandro cabem (assento 0,46 m, quadril 187 mm atrás da borda), ===')
    cabe = sum(1 for x in ex if sentar(x['altura'] / (1.183 * 1.35) * 1.0, 0.46, 0.187)); print('   cabem %d de %d' % (cabe, len(ex)))
    print('\n=== 5. Os 136 moradores extras, por tipo (assento 0,46 m): cabe no lugar normal / só na beirada (60–150 mm da borda) / não cabe ===')
    import collections
    c = collections.Counter(); ar = collections.defaultdict(list)
    for x in ex:
        e = x['altura'] / (1.183 * 1.35)
        if sentar(e, 0.46, 0.187): k = 'cabe'
        elif any(sentar(e, 0.46, dq) for dq in (0.15, 0.12, 0.09, 0.06)): k = 'só na beirada'
        else: k = 'não cabe'
        c[(x['tipo'], k)] += 1
        # sentado direito (coxa na horizontal, canela na vertical, pé chato): quanto o pé fica acima do chão
        ar[x['tipo']].append((0.46 + RB * e + 0.003) - (LS * e + HA * e))
    for k in sorted(c): print('   %-8s %-14s %d' % (k[0], k[1], c[k]))
    for t in ar: print('   %-8s sentado direito no assento de 0,46 m, o pé chato fica de %.0f a %.0f mm acima do chão' % (t, min(ar[t]) * 1000, max(ar[t]) * 1000))
    eM = 1.80 / (1.183 * 1.35); print('   Malandro sentado direito: pé chato %.0f mm acima do chão' % (((0.46 + RB * eM + 0.003) - (LS * eM + HA * eM)) * 1000))

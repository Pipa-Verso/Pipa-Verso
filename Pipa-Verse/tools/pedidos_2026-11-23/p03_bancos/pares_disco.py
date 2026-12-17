"""P03 (23/11/2026): confere NO DISCO, sem Play, os 174 objetos de rua cujo colisor ficou no núcleo.
Para cada um (rua_colisor.tsv): acha o objeto na cena Perto_x_y e o "<nome>_colisor" no núcleo gerado (Gerado/Cidade/ReeloCity.unity),
calcula a posição/giro no MUNDO pelos pais e diz se casam do jeito que o ColisorDoSetorNoObjeto.Assumir exige
(≤ 5 cm e ≤ 1°, colisor não-gatilho, malha presente). Também mede o tamanho (caixa da malha × escala) dos dois.
Saída: pares_disco.tsv + resumo na tela."""
import re, os, math, collections, sys
sys.path.insert(0, os.path.dirname(__file__))
BASE = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade"
AQUI = os.path.dirname(os.path.abspath(__file__))

def ler(caminho):
    t = open(caminho, encoding='utf-8', errors='replace').read()
    by = {}
    for d in re.split(r'\n(?=--- !u!)', t):
        m = re.match(r'--- !u!(\d+) &(-?\d+)', d)
        if m: by[m.group(2)] = (m.group(1), d)
    return by

def v(s):
    return [float(x) for x in re.findall(r'[xyzw]: (-?[\d.e+-]+)', s)]

def qmul(a, b):
    ax, ay, az, aw = a; bx, by_, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by_, aw*by_ - ax*bz + ay*bw + az*bx, aw*bz + ax*by_ - ay*bx + az*bw, aw*bw - ax*bx - ay*by_ - az*bz)

def qrot(q, p):
    x, y, z, w = q
    tx, ty, tz = 2*(y*p[2]-z*p[1]), 2*(z*p[0]-x*p[2]), 2*(x*p[1]-y*p[0])
    return (p[0] + w*tx + (y*tz - z*ty), p[1] + w*ty + (z*tx - x*tz), p[2] + w*tz + (x*ty - y*tx))

class Cena:
    def __init__(self, caminho):
        self.by = ler(caminho); self.tr = {}; self.go_tr = {}; self.nome = {}
        for fid, (c, d) in self.by.items():
            if c == '4':
                g = re.search(r'm_GameObject: \{fileID: (-?\d+)', d); f = re.search(r'm_Father: \{fileID: (-?\d+)', d)
                lp = re.search(r'm_LocalPosition: (\{.*\})', d); lr = re.search(r'm_LocalRotation: (\{.*\})', d); ls = re.search(r'm_LocalScale: (\{.*\})', d)
                if not (g and lp and lr and ls): continue
                self.tr[fid] = (g.group(1), f.group(1) if f else '0', v(lp.group(1)), v(lr.group(1)), v(ls.group(1)))
                self.go_tr[g.group(1)] = fid
            elif c == '1':
                n = re.search(r'm_Name: (.*)', d)
                if n: self.nome[fid] = n.group(1).strip()
        self.cache = {}
    def mundo(self, tf):
        if tf in self.cache: return self.cache[tf]
        g, f, p, r, s = self.tr[tf]
        if f in ('0', None) or f not in self.tr: res = (tuple(p), tuple(r), tuple(s))
        else:
            pp, pr, ps = self.mundo(f)
            sp = (p[0]*ps[0], p[1]*ps[1], p[2]*ps[2]); rp = qrot(pr, sp)
            res = ((pp[0]+rp[0], pp[1]+rp[1], pp[2]+rp[2]), qmul(pr, tuple(r)), (ps[0]*s[0], ps[1]*s[1], ps[2]*s[2]))
        self.cache[tf] = res; return res
    def gos(self, nome):
        return [g for g, n in self.nome.items() if n == nome]
    def comps(self, g):
        d = self.by[g][1]
        return [(self.by.get(x, ('?', ''))[0], self.by.get(x, ('?', ''))[1]) for x in re.findall(r'component: \{fileID: (-?\d+)\}', d)]

def ang(q1, q2):
    dot = abs(sum(a*b for a, b in zip(q1, q2))); dot = min(1.0, dot)
    return math.degrees(2*math.acos(dot))

def colisores(comps):
    out = []
    for c, d in comps:
        if c in ('64', '65', '135', '136'):
            tipo = {'64': 'Mesh', '65': 'Box', '135': 'Sphere', '136': 'Capsule'}[c]
            en = re.search(r'm_Enabled: (\d)', d); trig = re.search(r'm_IsTrigger: (\d)', d)
            malha = re.search(r'm_Mesh: (\{[^}]*\})', d)
            tam = re.search(r'm_Size: (\{.*\})', d)
            out.append((tipo, en.group(1) if en else '1', trig.group(1) if trig else '0', malha.group(1) if malha else '', tam.group(1) if tam else ''))
    return out

def main():
    linhas = [l.rstrip('\n').split('\t') for l in open(os.path.join(AQUI, 'rua_colisor.tsv'), encoding='utf-8')][1:]
    linhas = [l for l in linhas if int(l[2]) > 0]
    nuc = Cena(os.path.join(BASE, 'ReeloCity.unity'))
    cenas = {}
    out = ['nome\tcelula\tobjeto_pos\tcolisor_pos\tdist_cm\tgiro_graus\tescala_obj\tescala_col\tcolisor_nucleo\tmalha_visual_obj\tveredito']
    res = collections.Counter(); sem_par = []
    for nome, cela, _, _ in linhas:
        if cela not in cenas: cenas[cela] = Cena(os.path.join(BASE, 'Setores', cela + '.unity'))
        c = cenas[cela]
        objs = [g for g in c.gos(nome) if g in c.go_tr]
        fants = [g for g in nuc.gos(nome + '_colisor') if g in nuc.go_tr]
        melhor = None
        for go in objs:
            po, ro, so = c.mundo(c.go_tr[go])
            for gf in fants:
                pf, rf, sf = nuc.mundo(nuc.go_tr[gf])
                d = math.dist(po, pf); a = ang(ro, rf)
                if melhor is None or d < melhor[0]: melhor = (d, a, go, gf, po, pf, so, sf)
        if melhor is None:
            ver = 'SEM_OBJETO' if not objs else 'SEM_COLISOR_NO_NUCLEO'
            out.append(f'{nome}\t{cela}\t-\t-\t-\t-\t-\t-\t-\t-\t{ver}'); res[ver] += 1; sem_par.append((nome, cela, ver)); continue
        d, a, go, gf, po, pf, so, sf = melhor
        cols = colisores(nuc.comps(gf)); mf = [re.search(r'm_Mesh: (\{[^}]*\})', dd).group(1) for cc, dd in c.comps(go) if cc == '33']
        solido = [x for x in cols if x[2] == '0' and x[1] == '1' and (x[0] != 'Mesh' or 'fileID: 0}' not in x[3])]
        ok = d <= 0.05 and a <= 1.0 and len(solido) > 0
        ver = 'CASA' if ok else ('LONGE' if d > 0.05 else 'GIRO' if a > 1.0 else 'COLISOR_INVALIDO')
        res[ver] += 1
        if not ok: sem_par.append((nome, cela, ver))
        f3 = lambda p: '(%.3f;%.3f;%.3f)' % p
        out.append(f'{nome}\t{cela}\t{f3(po)}\t{f3(pf)}\t{d*100:.2f}\t{a:.3f}\t{f3(so)}\t{f3(sf)}\t{"|".join(x[0]+("" if x[1]=="1" else " off")+(" gatilho" if x[2]=="1" else "") for x in cols)}\t{mf[0] if mf else "-"}\t{ver}')
    open(os.path.join(AQUI, 'pares_disco.tsv'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
    print('objetos:', len(linhas), dict(res))
    for x in sem_par: print('  SEM PAR:', x)

if __name__ == '__main__':
    main()

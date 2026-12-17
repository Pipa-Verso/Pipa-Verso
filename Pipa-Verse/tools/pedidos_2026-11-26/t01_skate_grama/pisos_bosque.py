# T01 2º agente: pisos.py aplicado ao BOSQUE do parque (x 632-772, z 258-450) + Chao_grama_cidade e trilhas.
# Uso: python pisos.py [passo_m]   (lê a ReeloCity.unity e as malhas .asset fora do Unity)
import re, sys, struct, collections
import vizinhos as V
from vizinhos import docs, go, caminho, mundo, guids
NOMES = ("Gramado_campo", "Alameda_piso", "Trilha_bosque_circuito", "Trilha_Alameda_1", "Contorno_campo", "Piso_quarteiroes",
         "Calcada_interna", "Calcada_externa", "Ligacao_lago_contorno", "Ligacao_portao_lago", "Ilhas_rotatorias", "Chao_grama_cidade", "Trilha_Oeste", "Trilha_Sul", "Trilha_Alameda_2", "Alameda_base", "Praca_palco", "Portao_Bosque_Sul_piso", "Portao_Bosque_Oeste_piso")
X0, X1, Z0, Z1 = 632.0, 772.0, 258.0, 450.0

def malha(guid, fid):
    t = open(guids[guid], encoding="utf-8", errors="replace").read()
    i = t.find("--- !u!43 &%s\n" % fid); j = t.find("\n--- !u!", i + 10); b = t[i:j if j > 0 else len(t)]
    ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1)); fmt = int(re.search(r"m_IndexFormat: (\d)", b).group(1))
    idx = struct.unpack("<%d%s" % (len(ib) // (2 if fmt == 0 else 4), "H" if fmt == 0 else "I"), ib)
    vd = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1)); n = int(re.search(r"m_VertexCount: (\d+)", b).group(1))
    st = len(vd) // n
    return [struct.unpack_from("<3f", vd, k * st) for k in range(n)], idx, re.search(r"m_Name: ([^\n]*)", b).group(1)

tris = []   # (nome, a, b, c, ny)
for fid, (cls, b) in docs.items():
    if cls != 64 or re.search(r"m_Enabled: 0", b): continue
    g = re.search(r"m_GameObject: \{fileID: (-?\d+)", b).group(1)
    if g not in go: continue
    nm = re.search(r"m_Name: ([^\n]*)", go[g]); nm = nm.group(1) if nm else ""
    if nm not in NOMES: continue
    mm = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", b)
    if not mm or mm.group(2) not in guids: print("sem malha .asset:", nm); continue
    P, idx, mn = malha(mm.group(2), mm.group(1)); f = mundo(g); W = [f(p) for p in P]
    k0 = len(tris)
    for i in range(0, len(idx) - 2, 3):
        a, bb, c = W[idx[i]], W[idx[i + 1]], W[idx[i + 2]]
        if max(a[0], bb[0], c[0]) < X0 - 2 or min(a[0], bb[0], c[0]) > X1 + 2 or max(a[2], bb[2], c[2]) < Z0 - 2 or min(a[2], bb[2], c[2]) > Z1 + 2: continue
        u = [bb[q] - a[q] for q in range(3)]; v = [c[q] - a[q] for q in range(3)]
        x = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l = sum(q*q for q in x) ** .5
        if l < 1e-9: continue
        tris.append((nm, a, bb, c, x[1] / l))
    print("%-24s malha %-45s tris na área %d" % (nm, mn, len(tris) - k0))

def alturas(px, pz):
    out = []
    for nm, a, b, c, ny in tris:
        if abs(ny) < 1e-6: continue
        d = (b[2]-c[2])*(a[0]-c[0]) + (c[0]-b[0])*(a[2]-c[2])
        if abs(d) < 1e-12: continue
        u = ((b[2]-c[2])*(px-c[0]) + (c[0]-b[0])*(pz-c[2])) / d; w = ((c[2]-a[2])*(px-c[0]) + (a[0]-c[0])*(pz-c[2])) / d
        if u < -1e-6 or w < -1e-6 or u + w > 1 + 1e-6: continue
        out.append((round(a[1]*u + b[1]*w + c[1]*(1-u-w), 3), "cima" if ny > 0 else "baixo", nm, round(ny, 3)))
    return sorted(out, reverse=True)

if __name__ == "__main__":
    passo = float(sys.argv[1]) if len(sys.argv) > 1 else 5.0
    resumo = collections.Counter(); exemplos = {}
    x = X0 + passo / 2
    while x < X1:
        z = Z0 + passo / 2
        while z < Z1:
            h = alturas(x, z)
            chave = tuple((nm, lado, y) for y, lado, nm, ny in h)
            resumo[chave] += 1; exemplos.setdefault(chave, (round(x, 1), round(z, 1)))
            z += passo
        x += passo
    for k, n in resumo.most_common(40): print(n, "pontos, ex.", exemplos[k], "->", k)

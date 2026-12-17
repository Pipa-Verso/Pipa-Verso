"""P08 — tamanho dos triângulos de malhas .asset (texto): a névoa por vértice do ChaoTerraGrama/TerrenoMistura é interpolada
ao longo de cada triângulo; triângulo comprido = névoa errada. Uso: python arestas.py <malha.asset> [...]"""
import re, sys, struct, os, math
def ler(p):
    t = open(p, encoding='utf-8', errors='ignore').read(); vd = t[t.index('m_VertexData:'):]
    n = int(re.search(r'm_VertexCount: (\d+)', vd).group(1))
    ch = [tuple(map(int, c)) for c in re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', vd)]
    FMT = {0: 4, 1: 2, 2: 1, 3: 1}
    stride = max(o + FMT.get(f, 4) * (d & 0xF) for s, o, f, d in ch if s == 0 and d)
    data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', vd).group(1))
    P = [struct.unpack_from('<3f', data, i * stride) for i in range(n)]
    fmt32 = 'm_IndexFormat: 1' in t
    ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', t).group(1))
    I = struct.unpack('<%d%s' % (len(ib) // (4 if fmt32 else 2), 'I' if fmt32 else 'H'), ib)
    return P, I
if __name__ == "__main__":
  for p in sys.argv[1:]:
      P, I = ler(p); L = []
      for k in range(0, len(I) - 2, 3):
          a, b, c = P[I[k]], P[I[k + 1]], P[I[k + 2]]
          L.append(max(math.dist(a, b), math.dist(b, c), math.dist(c, a)))
      L.sort(); n = len(L)
      print('%-62s tri %6d  aresta maior: mediana %.1f m  p90 %.1f m  máx %.1f m  >20 m: %d' % (os.path.basename(p)[:62], n, L[n // 2], L[int(n * .9)], L[-1], sum(1 for x in L if x > 20)))

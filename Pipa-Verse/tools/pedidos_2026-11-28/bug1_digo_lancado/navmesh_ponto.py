# Lê os tiles Detour (magic DNAV) de um NavMeshData do Unity e diz os vértices de polígono perto de um ponto (só leitura)
import struct, sys, math
dados = open(sys.argv[1], 'rb').read()
px, py, pz, raio = map(float, sys.argv[2:6])
mag = struct.pack('<i', ord('D') << 24 | ord('N') << 16 | ord('A') << 8 | ord('V'))
i = 0; tiles = 0; verts = 0; perto = []; ys = []
while True:
    i = dados.find(mag, i)
    if i < 0: break
    h = struct.unpack_from('<iiiiiIiiiiiiiiiffffffffff', dados, i)
    vc = h[7]; bmin = h[18:21]; bmax = h[21:24]
    tiles += 1
    base = i + 100
    for k in range(vc):
        x, y, z = struct.unpack_from('<fff', dados, base + 12 * k)
        verts += 1
        d = math.hypot(x - px, z - pz)
        if d < raio: perto.append((round(d, 2), round(x, 2), round(y, 2), round(z, 2)))
    i += 4
perto.sort()
print('tiles', tiles, 'vertices', verts, 'perto de', (px, py, pz), raio, 'm:', len(perto))
for p in perto[:25]: print(p)

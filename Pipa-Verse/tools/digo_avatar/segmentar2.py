# Passo A2: rótulos por vértice do Digo atual (cor + posição) e alisamento por vizinhança. Mostra em cores.
import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
NOMES = ['pele', 'cabelo', 'camiseta', 'bermuda', 'meia', 'tenis', 'olho', 'sobrancelha']
CORES = np.array([[1, .75, .6], [.25, .12, .05], [.9, .05, .05], [.2, .2, .7], [1, 1, 1], [.1, .8, 1], [1, 1, 0], [0, 0, 0]], np.float32)
d = np.load(D + "cores_vertice.npz"); co, c = d['co'], d['srgb']
x, y, z = co.T
mx, mn = c.max(1), c.min(1); V = mx; S = (mx - mn) / np.maximum(mx, 1e-4)
dd = np.maximum(mx - mn, 1e-6); r, g, b = c.T
H = np.where(mx == r, ((g - b) / dd) % 6, np.where(mx == g, (b - r) / dd + 2, (r - g) / dd + 4)) / 6.0
verm = ((H < .04) | (H > .93)) & (S > .45)
branco = (S < .25) & (V > .7)
pele_c = (H > .02) & (H < .13) & (S > .2) & (S < .7) & (V > .72)
n = len(co); L = np.zeros(n, np.int64)
# pés
L[z < .12] = 5
f = (z >= .12) & (z < .33)
L[f & branco] = 4; L[f & pele_c] = 0; L[f & ~branco & ~pele_c] = np.where(z[f & ~branco & ~pele_c] < .2, 5, 0)
# bermuda
f = (z >= .33) & (z < .70)
L[f] = 3; L[f & pele_c & (z < .5)] = 0
L[f & verm & (V > .75) & (z > .58)] = 2
# tronco e braços
f = (z >= .70) & (z < 1.36)
L[f] = 0; L[f & verm] = 2
# cabeça
f = (z >= 1.25) & ~((z < 1.36) & verm)
cab = f & (V < .66) & (H > .02) & (H < .14)
rosto = (y < -.07) & (np.abs(x) < .105) & (z > 1.36) & (z < 1.52)
L[f & ~rosto] = 0; L[cab & ~rosto] = 1
escuro = V < .55
L[f & rosto] = 0
L[f & rosto & escuro & (z > 1.445)] = 7
L[f & rosto & (escuro | branco | (S < .3)) & (z <= 1.445) & (z > 1.40)] = 6
L[f & rosto & cab & (np.abs(x) > .09)] = 1
# alisamento: maioria entre vizinhos por aresta (3 passadas)
ob = bpy.data.objects['Digo_novo_malha']; me = ob.data
ed = np.empty(len(me.edges) * 2, np.int64); me.edges.foreach_get('vertices', ed); ed = ed.reshape(-1, 2)
for it in range(3):
    cont = np.zeros((n, len(NOMES)), np.int32)
    np.add.at(cont, (ed[:, 0], L[ed[:, 1]]), 1); np.add.at(cont, (ed[:, 1], L[ed[:, 0]]), 1)
    np.add.at(cont, (np.arange(n), L), 2)
    L = cont.argmax(1)
np.save(D + "rotulos.npy", L)
for i, nm in enumerate(NOMES): print(nm, int((L == i).sum()))
# cor de conferência
at = me.color_attributes.get('Rotulo_cor') or me.color_attributes.new('Rotulo_cor', 'BYTE_COLOR', 'POINT')
rgba = np.concatenate([CORES[L], np.ones((n, 1), np.float32)], 1)
at.data.foreach_set('color', rgba.ravel())
me.color_attributes.active_color = at
import sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
w, a = fl.area3d(); sp = a.spaces.active
sp.shading.type = 'SOLID'; sp.shading.color_type = 'VERTEX'
for nome, yaw, pit in [('rot_frente', 0, 0), ('rot_tras', 180, 0), ('rot_lado', 90, 0)]:
    fl.render(nome, (0, 0, .82), 2.6, yaw, pit, modo='SOLID', res=(900, 1100))
fl.render('rot_rosto', (0, -.05, 1.44), .55, 0, 0, modo='SOLID', res=(900, 900))
sp.shading.color_type = 'MATERIAL'

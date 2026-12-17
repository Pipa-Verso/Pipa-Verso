# -*- coding: utf-8 -*-
"""Carretel das 8 animações do item 14, lido do .blend aprovado (só o arquivo; o Blender NÃO é aberto):
faixa NLA 'item14_carretel' do objeto t06_Carretel_Novo (ações ACpinca/recolher/puxada/girar/emenda_carretel, quaternion, Bézier).
pegar_fio, lançamento e chegada não têm faixa do carretel: no Blender ele SEGURA o último valor (fim do girar = mesmo lugar do
pinça) — aqui o quadro 0 do pinça. Conversão para o referencial da pose no jogo (o mesmo dos pose_*.json):
  posição  p_u = M·(p_mundo − origem do Genies)      (origem do armature Genies no Blender = (4; 48,0996; 0), sem giro)
  rotação  R_u = M·R·Mᵀ                               (os vértices do Carretel_Novo.fbx no Unity também passam por M)
Saída: PipaVerse-Unity63/Assets/PipaVerse/Resources/Pipa/i14_carretel.json  {fps, takes: [{nome, quadros, pos[3n], rot[4n] (x,y,z,w)}]}."""
import sys, os, json, math
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import ler_carretel_blend as L
import converter_poses as C

ORIGEM_GENIES = None
for blk in L.bl.blocos_tipo('Object'):
    if L.nomes[blk[2]] == 'OBGenies': ORIGEM_GENIES = np.array(L.bl.f(blk[5], 'Object', 'loc', '3f'))
QUADROS = {"pinca": 61, "recolher": 31, "puxada": 17, "girar": 49, "pegar_fio": 31, "lancamento": 37, "chegada": 37, "emenda": 121}
SAIDA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Pipa/i14_carretel.json"


def bezier(keys, x):
    """Avalia uma F-Curve Bézier do Blender em x (quadro): keys = (x, y, hlx, hly, hrx, hry, ipo)."""
    if x <= keys[0][0]: return keys[0][1]
    if x >= keys[-1][0]: return keys[-1][1]
    for k0, k1 in zip(keys, keys[1:]):
        if k0[0] <= x <= k1[0]:
            if x == k0[0]: return k0[1]
            if x == k1[0]: return k1[1]
            if k0[6] == 0: return k0[1]                                   # constante
            if k0[6] == 1: return k0[1] + (k1[1] - k0[1]) * (x - k0[0]) / (k1[0] - k0[0])   # linear
            P = [(k0[0], k0[1]), (k0[4], k0[5]), (k1[2], k1[3]), (k1[0], k1[1])]
            lo, hi = 0.0, 1.0
            for _ in range(60):   # x(t) é monótona (o Blender corrige as alças): bisseção
                t = (lo + hi) / 2
                xt = (1 - t) ** 3 * P[0][0] + 3 * (1 - t) ** 2 * t * P[1][0] + 3 * (1 - t) * t ** 2 * P[2][0] + t ** 3 * P[3][0]
                if xt < x: lo = t
                else: hi = t
            t = (lo + hi) / 2
            return (1 - t) ** 3 * P[0][1] + 3 * (1 - t) ** 2 * t * P[1][1] + 3 * (1 - t) * t ** 2 * P[2][1] + t ** 3 * P[3][1]


def q2m(w, x, y, z):
    n = math.sqrt(w * w + x * x + y * y + z * z); w, x, y, z = w / n, x / n, y / n, z / n
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def matrizes_blender():
    """{take: [4x4 do carretel no espaço do armature do Blender, por quadro]}"""
    acoes = {nm[2:].replace("_carretel", ""): ptr for ptr, nm in L.acoes.items() if nm.endswith("_carretel")}
    res = {}
    for tk, n in QUADROS.items():
        fonte = tk if tk in acoes else "pinca"
        fcs = {(p, i): k for p, i, k in L.fcurves_da_acao(acoes[fonte], None)}
        lista = []
        for q in range(n):
            qq = q if tk in acoes else 0
            loc = np.array([bezier(fcs[("location", i)], qq) for i in range(3)])
            w, x, y, z = (bezier(fcs[("rotation_quaternion", i)], qq) for i in range(4))
            Mx = np.eye(4); Mx[:3, :3] = q2m(w, x, y, z); Mx[:3, 3] = loc - ORIGEM_GENIES
            lista.append(Mx)
        res[tk] = lista
    return res


def main():
    mats = matrizes_blender()
    out = {}
    for tk, lista in mats.items():
        pos = []; rot = []
        for Mx in lista:
            p = C.M @ Mx[:3, 3]; R = C.M @ Mx[:3, :3] @ C.M.T
            pos.extend(round(float(v), 5) for v in p); rot.extend(round(float(v), 6) for v in C.quat(R))
        out[tk] = dict(nome="pose_i14_" + tk, quadros=len(lista), pos=pos, rot=rot)
        print(tk, len(lista), "pos0", pos[:3])
    json.dump(dict(fonte="APROVAR_maos_pipa_item14_2026-12-01.blend / t06_Carretel_Novo (faixa item14_carretel)", fps=24, takes=list(out.values())),
              open(sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "i14_carretel.json"), "w"))


if __name__ == "__main__":
    main()

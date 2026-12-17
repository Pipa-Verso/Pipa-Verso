# -*- coding: utf-8 -*-
# T26 b20_escada: mede, FORA do Unity, a malha de cada escada de mão (Assets/PipaVerse/Cenario/EscadasMao/escada_mao_<id>.bytes,
# gravada por tools/escadas_mao_blender.py no espaço do Unity) contra o plano: quanto cada FAIXA DE ALTURA avança da parede e
# sai de lado. Só leitura. Responde: de onde vem o "avanço 0,230 m" que o b19 recusou.   python medir_malha.py
import os, io, json, struct
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
PLANO = json.load(io.open(os.path.join(RAIZ, "tools", "escadas_mao_plano.json"), encoding="utf-8-sig"))["escadas"]
PASTA = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "EscadasMao")
S = []
def L(s):
    print(s); S.append(s)
tot = {}; n = 0; pior_tras = 9.0
for e in PLANO:
    arq = os.path.join(PASTA, "escada_mao_%d.bytes" % e["id"])
    if not os.path.exists(arq): L("%d: sem .bytes" % e["id"]); continue
    b = open(arq, "rb").read(); nv, nt = struct.unpack_from("<ii", b, 0)
    vs = [struct.unpack_from("<3f", b, 8 + 12 * i) for i in range(nv)]; n += 1
    nx, nz, px, pz, chao, topo = e["nx"], e["nz"], e["px"], e["pz"], e["chao"], e["topo"]
    f = {}
    for x, y, z in vs:
        av = (x - px) * nx + (z - pz) * nz; la = abs((x - px) * nz - (z - pz) * nx)
        faixa = "sapata (chão até +2 cm)" if y <= chao + 0.0201 else "acima da sapata (laterais, degraus, mãos-francesas)"
        m = f.setdefault(faixa, [-9, 9, -9, -9]); m[0] = max(m[0], av); m[1] = min(m[1], av); m[2] = max(m[2], la); m[3] = max(m[3], y - topo)
    for k, m in f.items():
        t = tot.setdefault(k, [-9, 9, -9, -9]); t[0] = max(t[0], m[0]); t[1] = min(t[1], m[1]); t[2] = max(t[2], m[2]); t[3] = max(t[3], m[3])
    if e["id"] == 4027:
        L("escada 4027 (afasta %.2f, meia_largura %.2f, chão %.2f, topo %.2f), %d vértices:" % (e["afasta"], e["meia_largura"], chao, topo, nv))
        for k, m in sorted(f.items()): L("   %-52s avanço %.3f…%.3f m | de lado até %.3f m | acima da laje %.3f m" % (k, m[1], m[0], m[2], m[3]))
L("TODAS as %d escadas do plano (pior caso por faixa):" % n)
for k, m in sorted(tot.items()): L("   %-52s avanço %.3f…%.3f m | de lado até %.3f m | acima da laje %.3f m" % (k, m[1], m[0], m[2], m[3]))
io.open(os.path.join(AQUI, "medir_malha.txt"), "w", encoding="utf-8").write("\n".join(S) + "\n")

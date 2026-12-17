# -*- coding: utf-8 -*-
# T26 b33 — medir_sim.py: quanto tempo o sim33.py leva com uma coleta SINTÉTICA do tamanho da malha de verdade.
# Tamanho real (lido de Assets/PipaVerse/PipasModelos/FonteGlb/Plastico_azul_laranja_LOD0.glb, só leitura, 25/11): a malha com
# pele "Cauda" tem 13.217 vértices e 29 ossos c00_00..c00_28 (LOD1 3.616, LOD2 1.904). A rodada tem 16 casos M; aqui 30.
#   python medir_sim.py [casos=30] [vertices=13217]      -> grava a coleta numa pasta temporária, roda o sim33.py e imprime os segundos
# A coleta sintética tem a FORMA da de verdade (PELE/V com 2 influências, CASO, OSSO, 9 AMOSTRA e 2 LADO por osso), não o conteúdo:
# serve para medir tempo, não para prever nada.
import io, os, sys, math, random, subprocess, tempfile, time
AQUI = os.path.dirname(os.path.abspath(__file__))
CASOS = int(sys.argv[1]) if len(sys.argv) > 1 else 30; VERTS = int(sys.argv[2]) if len(sys.argv) > 2 else 13217; OSSOS = 29


def qeixo(e, ang): s = math.sin(ang / 2.0); return (e[0] * s, e[1] * s, e[2] * s, math.cos(ang / 2.0))


def gerar(arq):
    random.seed(33); o = []; L = 0.17; por = VERTS // OSSOS
    o.append("PELE;sint;%d" % (por * OSSOS)); i = 0
    for b in range(OSSOS):
        for _ in range(por):
            d = (random.uniform(-0.15, 0.15), random.uniform(-0.012, 0.012), random.uniform(-L / 2, L / 2)); v = b + (1 if d[2] > 0 else -1)
            if 0 <= v < OSSOS and abs(d[2]) > L / 4: o.append("V;sint;%d;2;%d;0.75000;%.4f;%.4f;%.4f;%d;0.25000;%.4f;%.4f;%.4f" % (i, b, d[0], d[1], d[2], v, d[0], d[1], d[2] - math.copysign(L, d[2])))
            else: o.append("V;sint;%d;1;%d;1.00000;%.4f;%.4f;%.4f" % (i, b, d[0], d[1], d[2]))
            i += 1
    for c in range(CASOS):
        cid = "sint_%02d" % c; o.append("CASO;%s;0;sint;%d;0;0;0" % (cid, OSSOS))
        for b in range(OSSOS):
            y = random.uniform(0.02, 0.18); p = (0.0, y, b * 0.13); q = qeixo((0.0, 0.0, 1.0), math.radians(random.uniform(-80, 80)))
            o.append("OSSO;%s;0;%d;c00_%02d;%.4f;%.4f;%.4f;%.6f;%.6f;%.6f;%.6f;1;1;1;1;0;0;%.4f;0;1;0;%.4f;chao" % ((cid, b, b) + p + q + (p[2], y)))
            for j in range(9):
                r = 0.0 if j == 0 else 0.09 if j < 5 else 0.18; d4 = (j + 3) % 4; dx, dz = ((r, 0), (-r, 0), (0, r), (0, -r))[d4]
                o.append("AMOSTRA;%s;0;%d;%d;%.4f;0.0500;%.4f;1;%.4f;0;%.4f;0;1;0" % (cid, b, j, dx, p[2] + dz, dx, p[2] + dz))
            o.append("LADO;%s;0;%d;0;0.2000;0.0100;%.4f;-1;0;0;0.20" % (cid, b, p[2])); o.append("LADO;%s;0;%d;1;-0.2500;0.0100;%.4f;1;0;0;0.25" % (cid, b, p[2]))
    io.open(arq, "w", encoding="utf-8", newline="\n").write("\n".join(o) + "\n")
    return len(o)


def main():
    arq = os.path.join(tempfile.mkdtemp(prefix="b33_medir_sim_"), "sint_b32_coleta.txt"); t = time.time(); n = gerar(arq)
    print("coleta sintética: %d casos x %d ossos, pele de %d vértices, %d linhas (%.1f MB), gerada em %.1f s" % (CASOS, OSSOS, (VERTS // OSSOS) * OSSOS, n, os.path.getsize(arq) / 1e6, time.time() - t))
    env = dict(os.environ, PYTHONIOENCODING="utf-8"); t = time.time()
    r = subprocess.run([sys.executable, os.path.join(AQUI, "sim33.py"), "--coleta", arq], capture_output=True, text=True, encoding="utf-8", errors="replace", env=env)
    seg = time.time() - t
    for l in r.stdout.splitlines():
        if l.startswith(("coleta:", "ANTES", "DEPOIS", "PREVIS")): print("  " + l[:230])
    if r.returncode not in (0, 1): print(r.stderr[-800:])
    print("sim33.py: código %d em %.1f s (%d casos; %.2f s por caso; 16 casos = %.1f s)" % (r.returncode, seg, CASOS, seg / CASOS, seg / CASOS * 16))
    return 0


if __name__ == "__main__":
    sys.exit(main())

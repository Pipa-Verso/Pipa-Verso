# Exporta a malha viária APROVADA (07/10/2026, tools/malha/malha.json de cidade_viaria.py) para o Unity.
# Blender (x leste, y norte, z cima) -> Unity (x, y = altura, z = norte), winding invertido. Vértices desfeitos por
# triângulo (UV por face): topo = projeção planar no mundo; parede (guia) = ao longo da aresta x altura.
# Submalhas: 0 = superfície do material principal, 1 = parede/meio-fio. Saída: tools/malha/unity/malha_viaria.bin + .json
import json, os, struct, numpy as np
PASTA = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(PASTA, "unity"); os.makedirs(OUT, exist_ok=True)
J = json.load(open(os.path.join(PASTA, "malha.json")))
ESC_UV = {"asfalto": 6.0, "calcada": 2.0, "grama_canteiro": 3.0, "tinta_branca": 1.0, "tinta_amarela": 1.0, "lote": 3.0, "predio": 4.0}
PULAR = {"Predios_novos"}                       # volumes de referência dos prédios novos: não vão para o jogo
fh = open(os.path.join(OUT, "malha_viaria.bin"), "wb"); info = {}
for nome, m in J.items():
    if nome.startswith("_") or nome in PULAR or not m["t"]: continue
    V = np.array(m["v"], np.float64); T = np.array(m["t"], np.int64)
    P = V[T]                                                           # (nt, 3, 3) Blender
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ln = np.linalg.norm(n, axis=1) + 1e-12; n = n / ln[:, None]
    parede = np.abs(n[:, 2]) < 0.5
    esc = ESC_UV.get(m["mat"], 2.0)
    UV = np.empty((len(T), 3, 2))
    UV[:, :, 0] = P[:, :, 0] / esc; UV[:, :, 1] = P[:, :, 1] / esc
    if parede.any():                                                   # parede: u = posição ao longo (x+y), v = altura
        Q = P[parede]; UV[parede, :, 0] = (Q[:, :, 0] + Q[:, :, 1]) / 1.0; UV[parede, :, 1] = Q[:, :, 2] / 1.0
    U = np.stack([P[:, :, 0], P[:, :, 2], P[:, :, 1]], axis=2)         # -> Unity
    U = U[:, ::-1, :]; UV = UV[:, ::-1, :]                             # inverte o sentido (mão do Unity)
    ordem = np.argsort(parede, kind="stable"); U = U[ordem]; UV = UV[ordem]; n_topo = int((~parede).sum())
    nv = len(U) * 3
    pos = fh.tell(); fh.write(struct.pack("<iii", nv, n_topo, len(U) - n_topo))
    fh.write(np.ascontiguousarray(U.reshape(-1, 3), np.float32).tobytes()); fh.write(np.ascontiguousarray(UV.reshape(-1, 2), np.float32).tobytes())
    info[nome] = {"pos": pos, "mat": m["mat"], "nv": nv, "topo": n_topo, "parede": len(U) - n_topo}
    print(f"{nome}: {len(U)} tri ({len(U) - n_topo} de parede), material {m['mat']}")
fh.close()
extra = {k: J[k] for k in ("_sinais", "_arvores", "_predios_removidos", "_predios_recuados", "_predios_recuados_orig", "_predios_recuados_pol", "_eixos", "_bairros_novos", "_bairros_hoje", "_cruz_semaforo", "_casas") if k in J}
json.dump({"malhas": info, **extra}, open(os.path.join(OUT, "malha_viaria.json"), "w", encoding="utf-8"), ensure_ascii=False)
print("bin %.1f MB" % (os.path.getsize(os.path.join(OUT, "malha_viaria.bin")) / 1e6))

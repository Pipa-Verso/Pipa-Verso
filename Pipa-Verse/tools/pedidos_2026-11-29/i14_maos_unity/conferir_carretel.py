# -*- coding: utf-8 -*-
"""Conferência por CÓDIGO da pegada do carretel novo nas 8 animações (dados do FBX aprovado + malha do Carretel_Novo.fbx +
pegada tools/pipa_anim/i14_pegada_carretel_novo.json). Tudo no espaço do armature do Blender (m).
Carretel = a animação do objeto t06_Carretel_Novo no .blend aprovado (gerar_carretel.py), no espaço do armature. Mede, em todos os quadros:
  • a malha do carretel (vértices do Carretel_Novo.fbx) contra os ossos/juntas das duas mãos (pele ≈ raio de dedo), em mm;
  • o carretel contra o chão (z = 0) e contra o tronco (ossos da coluna/quadril com o raio do tronco).
Saída: carretel_i14.json + resumo."""
import sys, os, json
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import fbx_leitor as F
import converter_poses as C

PEG = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pipa_anim/i14_pegada_carretel_novo.json"))
REL_E = np.array(PEG["Left"]["rel"])
# malha do carretel no referencial dele (eixo X = eixo de giro)
_, raiz = F.ler(r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Pipa/Carretel_Novo.fbx")
top = {n.nome: n for n in raiz}
VERT = None
for n in top["Objects"].filhos:
    if n.nome == "Geometry": VERT = np.array(n.filho("Vertices").props[0], dtype=float).reshape(-1, 3)
DEDOS = {l: [f"{l}Hand{d}{k}" for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)] for l in ("Left", "Right")}
# raio da pele em volta do osso (m): dedos ~8 mm (criança Genies), palma/punho ~22 mm
R_DEDO, R_PALMA = 0.008, 0.022
# emenda: a esquerda põe o carretel no chão no quadro mais baixo da 1ª metade (q29) e pega de volta no da 2ª (q91); entre os dois
# o carretel fica parado onde foi posto (o mesmo que CarretelNaMao faz no jogo: EMENDA_SOLTA / EMENDA_PEGA)
EMENDA_SOLTA, EMENDA_PEGA = 29, 91


def pontos_mao(H, l):
    """Pontos dos ossos da mão (juntas + meio de cada falange + ponta estimada) com o raio da pele."""
    pts = [(H[l + "Hand"], R_PALMA)]
    for d in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        a, b, c = (H[f"{l}Hand{d}{k}"] for k in (1, 2, 3))
        ponta = c + (c - b) * 0.8
        for p, q in ((a, b), (b, c), (c, ponta)):
            for t in (0.0, 0.5, 1.0): pts.append((p + (q - p) * t, R_DEDO))
        pts.append(((H[l + "Hand"] + a) * 0.5, R_PALMA * 0.8))
    return pts


def main():
    cena = F.Cena(r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx")
    inv_rel = np.linalg.inv(REL_E)
    import gerar_carretel as GC
    MATS = GC.matrizes_blender()   # carretel animado do .blend aprovado (o mesmo que vai para Resources/Pipa/i14_carretel.json)
    rel = {}
    for tk in C.TAKES_I14:
        sid, a, b = cena.takes()[tk]; n = int(round((b - a) / (F.TICKS / 24))) + 1
        r = dict(quadros=n, mao_esq_contato_min_mm=[], mao_esq_dentro_max_mm=0.0, mao_dir_dentro_max_mm=0.0, mao_dir_min_mm=1e9,
                 chao_min_mm=1e9, tronco_min_mm=1e9)
        for i in range(n):
            g = cena.globais(sid, a + i * F.TICKS / 24); Ai = np.linalg.inv(g["Genies"])
            G = {o: Ai @ g[o] for o in C.OSSOS}
            H = {o: G[o][:3, 3] for o in C.OSSOS}
            Mh = G["LeftHand"].copy(); Mh[:3, :3] = C.rot(Mh)
            car = MATS[tk][i]
            # solto = a mão esquerda longe do carretel (emenda: carretel no chão)
            solto = tk == "emenda" and EMENDA_SOLTA < i < EMENDA_PEGA
            V = (car[:3, :3] @ VERT.T).T + car[:3, 3]
            # mão esquerda: menor folga (superfície da pele até o vértice mais próximo) — contato = |folga| pequena
            folgas_e = [np.linalg.norm(V - p, axis=1).min() - rp for p, rp in pontos_mao(H, "Left")]
            if not solto: r["mao_esq_contato_min_mm"].append(round(float(min(folgas_e)) * 1000, 1))
            else: r["mao_esq_solta_min_mm"] = round(min(r.get("mao_esq_solta_min_mm", 1e9), float(min(folgas_e)) * 1000), 1)
            # dentro: ponto da mão dentro do volume do carretel (cilindro do eixo X, raio 0,11, meia largura medida)
            loc = lambda p: np.linalg.inv(car)[:3, :3] @ (p - car[:3, 3])
            # sólido do carretel medido na malha (perfil por x): abas |x| 0,0715…0,0800 com raio 0,110 (rótulo até 0,0800) e
            # miolo de linha enrolada |x| < 0,0715 com raio 0,088 — quanto a pele (esfera do ponto) entra nesse sólido
            def dentro(p, rp):
                q = loc(p); rad = np.hypot(q[1], q[2]); ax = abs(q[0]); pen = 0.0
                if ax - rp < 0.0800 and ax + rp > 0.0715 and rad - rp < 0.110:
                    pen = max(pen, min(0.110 - (rad - rp), 0.0800 - (ax - rp), (ax + rp) - 0.0715))
                if ax - rp < 0.0715 and rad - rp < 0.088:
                    pen = max(pen, min(0.088 - (rad - rp), 0.0715 - (ax - rp)))
                return pen
            if solto: r["mao_esq_dentro_solto_max_mm"] = max(r.get("mao_esq_dentro_solto_max_mm", 0.0), max(dentro(p, rp) for p, rp in pontos_mao(H, "Left")) * 1000)
            else: r["mao_esq_dentro_max_mm"] = max(r["mao_esq_dentro_max_mm"], max(dentro(p, rp) for p, rp in pontos_mao(H, "Left")) * 1000)
            r["mao_dir_dentro_max_mm"] = max(r["mao_dir_dentro_max_mm"], max(dentro(p, rp) for p, rp in pontos_mao(H, "Right")) * 1000)
            r["mao_dir_min_mm"] = min(r["mao_dir_min_mm"], min(np.linalg.norm(V - p, axis=1).min() - rp for p, rp in pontos_mao(H, "Right")) * 1000)
            r["chao_min_mm"] = min(r["chao_min_mm"], float(V[:, 2].min()) * 1000)
            # tronco: segmentos Hips→Spine→Spine1→Spine2→Neck com raio 0,10 m (meia profundidade do tronco da criança, conservador)
            cad = ["Hips", "Spine", "Spine1", "Spine2", "Neck"]; dmin = 1e9
            for s0, s1 in zip(cad, cad[1:]):
                p0, p1 = H[s0], H[s1]; d = p1 - p0; t = np.clip(((V - p0) @ d) / (d @ d), 0, 1)
                dmin = min(dmin, float(np.linalg.norm(V - (p0 + t[:, None] * d), axis=1).min()) - 0.10)
            r["tronco_min_mm"] = min(r["tronco_min_mm"], dmin * 1000)
        ce = r["mao_esq_contato_min_mm"]
        r["mao_esq_contato_faixa_mm"] = (min(ce), max(ce)); del r["mao_esq_contato_min_mm"]
        for k in ("mao_esq_dentro_max_mm", "mao_dir_dentro_max_mm", "mao_dir_min_mm", "chao_min_mm", "tronco_min_mm"): r[k] = round(r[k], 1)
        rel[tk] = r
        print(tk, r)
    json.dump(rel, open(os.path.join(AQUI, "carretel_i14.json"), "w"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()

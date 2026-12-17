# P05: gera tools/ue/rs/p05_fotos_iso.cs (base p05_fotos_p04.cs: HUD fora com try/catch, poste ≤ 30 s) com 2 postes da Vila e 2 da Laje Nova
# que a v2 mexe; foco = ponta NOVA do cabo na cruzeta (da operação), para a foto de perto e a vista do jogador. Grava as células em
# medidas/iso_fotos_celulas.txt (CEL do p05_play_postes.sh). Pesado (lê a rede): obedece a guarda_pesado.
import guarda_pesado, io, contextlib, numpy as np
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, res, cabos = ns["postes"], ns["antes_real"], ns["cabos"]
V = lambda s: np.array([float(x) for x in s.split(",")])
ops = {l.split("|")[1]: l.strip().split("|") for l in open("patch_ops_isolador.txt", encoding="utf-8") if l.startswith("DEF|")}
quer = {"vila": ["Poste_33", "Poste_27"], "ln": ["PosteEnergia_LN_033", "PosteEnergia_LN_025"]}
alvos = []
for bairro, nomes in quer.items():
    for pn in nomes:
        for r in res:
            c = cabos[r["ci"]]
            if r["poste"] is None or str(r["poste"]).split("@")[0] != pn or c["nome"] not in ops: continue
            o = ops[c["nome"]]; ctrl = {float(x.split(":")[0]): V(x.split(":")[1]) for x in o[4].split(";")}
            d = ctrl.get(r["s"], np.zeros(3))
            if np.linalg.norm(d) < 0.05: continue
            foco = np.array(r["e"]) + d; outra = c["b"] if r["s"] == 0.0 else c["a"]; pe = postes[r["poste"]]["o"]
            alvos.append((bairro, pn, c["nome"], pe, foco, outra)); break
L = lambda a: f"new Vector3({a[0]:.3f}f, {a[1]:.3f}f, {a[2]:.3f}f)"
lista = "\n".join(f'      A("{b}", "{p}", "{c}", {L(pe)}, {L(f)}, {L(o)}, 0.0f),' for b, p, c, pe, f, o in alvos)
s = open("../../ue/rs/p05_fotos_p04.cs", encoding="utf-8").read()
i0 = s.index("    lista = new List<Alvo> {"); i1 = s.index("    };", i0) + len("    };")
s = s[:i0] + "    lista = new List<Alvo> {   // P05 v2: 2 postes da Vila e 2 da Laje Nova, foco = ponta NOVA na cruzeta\n" + lista + "\n    };" + s[i1:]
open("../../ue/rs/p05_fotos_iso.cs", "w", encoding="utf-8", newline="\n").write(s)
cel = sorted({f"{int(np.floor(pe[0] / 50))}_{int(np.floor(pe[2] / 50))}" for _, _, _, pe, _, _ in alvos})
open("medidas/iso_fotos_celulas.txt", "w", encoding="utf-8").write(",".join(cel)); print(len(alvos), "alvos", [(a[1], a[2]) for a in alvos], "células", cel)

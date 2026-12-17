# T09/T10 (26/11/2026) — aplicador blindado. Edita só o índice de 2 malhas da cena fonte ReeloCity (vértices intocados):
#   T10: R1_MalhaViaria_Sinalizacao_branca.asset — tira as 219 peças 0,40 x 0,50 m da linha de "dê a preferência".
#   T09: Preenchimento_frestas_t18.asset (submalha 9, Asfalto.002) — tira as 4 rampas 1,16 x 4,69 m coladas nas ilhas das
#        rotatórias (180,559) e (562,559).
# Modos: --conferir (não grava) | --aplicar (trava "T09" + Unity fechado) | --desfazer | --copia PASTA (PASTA = raiz de uma
# cópia do projeto Unity, com Assets/ dentro). Sem modo = não grava nada.
import sys, os, json, hashlib, subprocess, shutil, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import malha_unity as MU
sys.stdout.reconfigure(encoding="utf-8")
from shapely.geometry import MultiPoint
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
SIN = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Sinalizacao_branca.asset"
FRE = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset"
ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "md5.json")
# ilhas das rotatórias: centro de tools/malha/rede.json ("rotatorias"), raio medido na R1_MalhaViaria_Ilhas_rotatorias (15 / 11 m)
ILHAS = [(180,188,15),(562,188,15),(180,70,15),(180,559,11),(562,559,11),(562,-130,11),(-205,188,11),(999,188,11)]
md5 = lambda b: hashlib.md5(b).hexdigest()

def tris_sub(m, si):
    s = m["subs"][si]; t = 2 if m["fmt"] == 0 else 4
    return m["idx"][s["firstByte"] // t: s["firstByte"] // t + s["indexCount"]].reshape(-1, 3)

def retangulo(V):
    h = MultiPoint([tuple(v) for v in V]); r = h.minimum_rotated_rectangle; xs = list(r.exterior.coords)
    a = np.hypot(*np.subtract(xs[1], xs[0])); b = np.hypot(*np.subtract(xs[2], xs[1]))
    return min(a, b), max(a, b), r.area, h.convex_hull.area

def novo_sin(m):
    """T10: ilha = retângulo 0,40 x 0,50 m (±3 cm), cheio (área do fecho = área do retângulo). Nenhuma outra marcação tem esse tamanho."""
    T = tris_sub(m, 0); fora = np.zeros(len(T), bool); n = 0
    for k in MU.ilhas(m["pos"], T):
        a, b, ar, hu = retangulo(m["pos"][np.unique(T[k].ravel())][:, [0, 2]])
        if abs(a - 0.40) < 0.03 and abs(b - 0.50) < 0.03 and abs(ar - hu) < 0.01: fora[k] = True; n += 1
    subs = [T[~fora].ravel()] + [tris_sub(m, i).ravel() for i in range(1, len(m["subs"]))]
    return subs, n, int(fora.sum())

def novo_fre(m):
    """T09: submalha 9; ilha com fecho > 1 m² e TODOS os vértices a 0..2 m da borda de uma ilha de rotatória (canteiro)."""
    T = tris_sub(m, 9); fora = np.zeros(len(T), bool); achados = []
    for k in MU.ilhas(m["pos"], T):
        V = m["pos"][np.unique(T[k].ravel())]
        a, b, ar, hu = retangulo(V[:, [0, 2]])
        for cx, cz, r in ILHAS:
            d = np.hypot(V[:, 0] - cx, V[:, 2] - cz)
            if hu > 1.0 and d.min() > r - 0.5 and d.max() < r + 2.0:
                fora[k] = True; achados.append((round(float(V[:, 0].mean()), 1), round(float(V[:, 2].mean()), 1), (cx, cz), round(a, 2), round(b, 2), len(k)))
    subs = [tris_sub(m, i).ravel() if i != 9 else T[~fora].ravel() for i in range(len(m["subs"]))]
    return subs, achados, int(fora.sum())

def calcular(raiz):
    out = {}
    m = MU.ler(os.path.join(raiz, SIN)); subs, n, nt = novo_sin(m)
    out[SIN] = (MU.regravar_indices(m, subs), "T10: %d peças de 'dê a preferência' (%d triângulos) saem" % (n, nt))
    m = MU.ler(os.path.join(raiz, FRE)); subs, ach, nt = novo_fre(m)
    out[FRE] = (MU.regravar_indices(m, subs), "T09: %d rampas na borda da ilha da rotatória (%d triângulos) saem: %s" % (len(ach), nt, ach))
    return out

def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout

def gravar(caminho, texto):
    with open(caminho, "w", encoding="utf-8", newline="\n") as f: f.write(texto)

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        reg = json.load(open(REG, encoding="utf-8"))
        for rel, e in reg.items():
            alvo = os.path.join(UNITY, rel); atual = md5(open(alvo, "rb").read())
            if atual == e["antes"]: print("já está como antes:", rel); continue
            if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do T09 (md5 %s) — não desfaço" % (rel, atual)); continue
            shutil.copyfile(os.path.join(ANTES, os.path.basename(rel)), alvo); print("desfeito:", rel)
        return
    if modo not in ("--conferir", "--aplicar", "--copia"):
        print(__doc__ or "", "\nuse --conferir | --aplicar | --desfazer | --copia PASTA"); return
    raiz = UNITY if modo != "--copia" else os.path.abspath(sys.argv[2])
    novos = calcular(raiz)
    for rel, (txt, msg) in novos.items():
        b0 = open(os.path.join(raiz, rel), "rb").read()
        print("%s\n  %s\n  md5 %s -> %s" % (rel, msg, md5(b0), md5(txt.encode("utf-8"))))
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if modo == "--aplicar":
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "T09" not in open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'T09'"); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
        os.makedirs(ANTES, exist_ok=True); reg = {}
        for rel, (txt, msg) in novos.items():
            alvo = os.path.join(UNITY, rel); b0 = open(alvo, "rb").read()
            shutil.copyfile(alvo, os.path.join(ANTES, os.path.basename(rel)))
            gravar(alvo, txt); reg[rel] = {"antes": md5(b0), "depois": md5(open(alvo, "rb").read())}
        json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1); print("APLICADO. Desfazer: python aplicar.py --desfazer")
    else:
        for rel, (txt, msg) in novos.items(): gravar(os.path.join(raiz, rel), txt)
        print("gravado na cópia", raiz)

if __name__ == "__main__":
    main()

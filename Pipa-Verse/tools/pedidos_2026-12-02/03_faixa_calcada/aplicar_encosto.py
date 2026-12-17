# Item 03 (02/12) — "calçada bugada": tira da malha do ENCOSTO (gerador T1, tools/ue/rs/t1_vao*.cs de 20/10) os triângulos que o
# gerador pôs SOBRE A PISTA (a regra nova do gerador: o encosto só fecha o vão calçada→parede, nunca em cima do asfalto).
# Só ÍNDICE: os triângulos saem do m_IndexBuffer; vértices, guid, .meta, material e cena ficam iguais. Render e colisão juntos.
# Uso: python aplicar_encosto.py --simular | --aplicar | --desfazer
# --aplicar exige: tools/pedidos_2026-12-02/travas/<arquivo>/dono.txt de "item 03" para os 2 arquivos e md5 de partida igual.
import sys, os, json, hashlib, shutil, re, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
TRAVAS = os.path.join(os.path.dirname(AQUI), "travas")
CASOS = json.load(open(os.path.join(AQUI, "encosto_na_rua.json"), encoding="utf-8"))
PARTIDA = {"render": None, "colisao": None}
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
def novo_txt(nome):
    c = CASOS[nome]; cam = os.path.join(A, c["malha"]); m = MU.ler(cam)
    tirar = {}
    for x in c["sobre_asfalto"]: tirar.setdefault(x["sub"], set()).add(x["tri"])
    novos = []; antes = depois = 0
    for si, s in enumerate(m["subs"]):
        ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]].reshape(-1, 3)
        k = np.ones(len(ind), bool); k[list(tirar.get(si, ()))] = False
        novos.append(ind[k].ravel()); antes += len(ind); depois += int(k.sum())
    return cam, m, MU.regravar_indices(m, novos), antes, depois
modo = sys.argv[1] if len(sys.argv) > 1 else "--simular"
for nome in ("render", "colisao"):
    cam = os.path.join(A, CASOS[nome]["malha"]); base = os.path.basename(cam); copia = os.path.join(AQUI, "antes", base)
    if modo == "--desfazer":
        shutil.copyfile(copia, cam); print("DESFEITO", base, md5(cam)); continue
    if modo == "--aplicar" and os.path.exists(copia) and md5(cam) != md5(copia):
        print("JÁ APLICADO / mudou desde a cópia:", base, md5(cam)); continue
    cam, m, txt, antes, depois = novo_txt(nome)
    print(nome, base, "md5", md5(cam), "| triângulos", antes, "->", depois, "(tirados %d)" % (antes - depois))
    # releitura do texto novo: mesmos vértices, só os triângulos certos a menos
    tmp = os.path.join(AQUI, "_tmp_" + base); open(tmp, "w", encoding="utf-8", newline="\n").write(txt)
    m2 = MU.ler(tmp); os.remove(tmp)
    assert m2["nv"] == m["nv"] and np.array_equal(m2["pos"], m["pos"]), "vértices mudaram"
    assert sum(s["indexCount"] for s in m2["subs"]) == depois * 3
    if modo != "--aplicar": continue
    dono = os.path.join(TRAVAS, base, "dono.txt")
    if not (os.path.exists(dono) and "item 03" in open(dono, encoding="utf-8").read()): sys.exit("sem a trava travas/%s (item 03)" % base)
    if not os.path.exists(copia): shutil.copyfile(cam, copia)
    with open(cam, "w", encoding="utf-8", newline="\n") as f: f.write(txt)
    print("   GRAVADO", base, md5(cam))

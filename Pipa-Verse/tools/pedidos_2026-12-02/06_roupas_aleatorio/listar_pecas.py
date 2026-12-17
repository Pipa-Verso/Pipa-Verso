# Item 06 (02/12/2026): lista as peças que o Aleatório do espelho pode sortear (catálogo do espelho, noCatalogo=1) e
# separa as que também estão à venda na Reelo Wear (precoLoja>0). Só lê o Catalogo.asset; grava lista_pecas.md ao lado.
import codecs, os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
PV = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
CAT = os.environ.get("PV06_CAT") or os.path.join(PV, "Resources", "AvatarProprio", "Catalogo.asset")  # PV06_CAT: teste contra a cópia de antes


def valor(s):
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        s = codecs.decode(s[1:-1].encode("latin-1", "backslashreplace"), "unicode_escape")
    return s


def entradas():
    t = open(CAT, encoding="utf-8").read()
    parte = t.split("  entradas:\n")[1].split("\n  corpos:")[0]
    rows = []
    for e in re.split(r"\n  - id: ", parte):
        if e.startswith("  - id: "):
            e = e[8:]
        linhas = e.split("\n")
        d = {"id": linhas[0].strip()}
        for l in linhas[1:]:
            m = re.match(r"\s+(\w+): (.*)", l)
            if m:
                d[m.group(1)] = valor(m.group(2))
        rows.append(d)
    return rows


PUB = {"0": "Unissex", "1": "Masculino", "2": "Feminino"}
CATS = ["Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Shoes"]
NOMES = {"Shirt": "Camisetas", "Hoodie": "Moletons", "Jacket": "Jaquetas", "Pants": "Calças", "Shorts": "Bermudas",
         "Skirt": "Saias", "Shoes": "Sapatos"}


def main():
    rows = entradas()
    ale = [r for r in rows if r.get("tipo") == "6" and r.get("categoria") in CATS and r.get("noCatalogo") == "1"]
    loja = lambda r: int(r.get("precoLoja", "0")) > 0
    out = ["# Peças que o Aleatório sorteia (catálogo do espelho) x loja Reelo Wear", "",
           "Fonte: `PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset` — noCatalogo=1 = grade do espelho/"
           "guarda-roupa; precoLoja>0 = vendida na Reelo Wear (EstadoDemo.AdicionarPecasAvatar).",
           f"Sorteáveis (camisa/moletom/jaqueta, calça/bermuda/saia, sapato): **{len(ale)}**.", ""]
    ambos = [r for r in ale if loja(r)]
    out += [f"## No espelho E na loja: {len(ambos)}", ""]
    out += [f"- {NOMES[r['categoria']]} · {r['nome']} · {PUB[r['publico']]} · {r['precoLoja']} RC · `{r['caminho']}`" for r in ambos]
    out += ["", f"## No espelho e FORA da loja: {len(ale) - len(ambos)}", ""]
    for c in CATS:
        xs = [r for r in ale if r["categoria"] == c and not loja(r)]
        if not xs:
            continue
        out.append(f"### {NOMES[c]} ({len(xs)})")
        for r in xs:
            f = os.path.join(PV, "Resources", r["caminho"] + ".asset")
            out.append(f"- {r['nome']} · {PUB[r['publico']]} · `{r['caminho']}`" + ("" if os.path.exists(f) else " (ARQUIVO NÃO ACHADO)"))
        out.append("")
    so_loja = [r for r in rows if r.get("tipo") == "6" and r.get("categoria") in CATS and r.get("noCatalogo") != "1" and loja(r)]
    out += [f"## Só na loja (não estão no espelho, o Aleatório não usa): {len(so_loja)}", ""]
    out += [f"- {NOMES[r['categoria']]} · {r['nome']} · {PUB[r['publico']]} · {r['precoLoja']} RC · `{r['caminho']}`" for r in so_loja]
    open(os.path.join(os.path.dirname(__file__), "lista_pecas.md"), "w", encoding="utf-8").write("\n".join(out) + "\n")
    print(f"sorteaveis={len(ale)} ambos={len(ambos)} fora_da_loja={len(ale) - len(ambos)} so_loja={len(so_loja)}")


if __name__ == "__main__":
    sys.exit(main())

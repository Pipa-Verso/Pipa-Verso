# Item 06 (02/12/2026) — coordenador: "TODA peça que o espelho/Aleatório usa tem de existir para comprar na Reelo Wear, na mesma
# categoria e no mesmo gênero da grade". Dá preço de loja (precoLoja) às peças de roupa do espelho que estavam com 0, no
# Catalogo.asset (o jogo monta a loja dele: EstadoDemo.AdicionarPecasAvatar, categoria = parte, publico = gênero) e põe as
# mesmas peças no catálogo do servidor online (tools/online/servidor/modulo/dados/catalogo.json), no formato das peças da
# Reelo Wear que já estão lá. Preços = os níveis que a loja já usa para a mesma categoria (moda dos preços existentes):
#   camiseta 60 · moletom 90 · jaqueta 90 · calça 80 · bermuda/short 60 · saia 60 · tênis/bota 120 · chinelo/slide/pantufa 40.
# Uso: python -I aplicar_loja.py            (simular: só mostra)
#      python -I aplicar_loja.py --aplicar  (grava os dois arquivos; cópias de antes em antes/)
import json, os, re, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
ASSET = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "AvatarProprio", "Catalogo.asset")
SERV = os.path.join(RAIZ, "tools", "online", "servidor", "modulo", "dados", "catalogo.json")
CATS = ("Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Shoes")
PRECO = {"Shirt": 60, "Hoodie": 90, "Jacket": 90, "Pants": 80, "Shorts": 60, "Skirt": 60, "Shoes": 120}
CHINELO = re.compile(r"slide|slipper|chinelo|sandal", re.I)   # a loja vende chinelo slide a 40 (ReeloWear/Tenis_T5, T6)


def preco(cat, nome):
    return 40 if cat == "Shoes" and CHINELO.search(nome or "") else PRECO[cat]


def valor(s):
    import codecs
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        s = codecs.decode(s[1:-1].encode("latin-1", "backslashreplace"), "unicode_escape")
    return s


def main():
    aplicar = "--aplicar" in sys.argv
    texto = open(ASSET, encoding="utf-8", newline="").read()
    fimLinha = "\r\n" if "\r\n" in texto else "\n"   # o Unity grava o asset com LF
    linhas = texto.split(fimLinha)
    novos, ent = [], {}
    dentro = False
    for i, l in enumerate(linhas):
        if l == "  entradas:":
            dentro = True
            continue
        if dentro and re.match(r"^  \w", l):   # acabou a lista de entradas (corpos:, atributos: ...)
            dentro = False
        if not dentro:
            continue
        m = re.match(r"^  - id: (.*)$", l)
        if m:
            ent = {"id": m.group(1).strip()}
            continue
        m = re.match(r"^    (\w+): (.*)$", l)
        if not m:
            continue
        ent[m.group(1)] = valor(m.group(2))
        if m.group(1) == "precoLoja" and ent.get("tipo") == "6" and ent.get("categoria") in CATS \
                and ent.get("noCatalogo") == "1" and int(ent["precoLoja"]) <= 0:
            p = preco(ent["categoria"], ent.get("nome"))
            linhas[i] = "    precoLoja: %d" % p
            novos.append((ent["id"], ent.get("nome"), ent["categoria"], ent.get("publico"), p))
    print("peças do espelho sem preço de loja:", len(novos))
    for n in novos:
        print("  %-40s %-8s pub=%s %4d  %s" % (n[0], n[2], n[3], n[4], n[1]))

    raw = open(SERV, encoding="utf-8", newline="").read()
    dados = json.loads(raw)
    ids = {it["id"] for it in dados["itens"]}
    faltam = [n for n in novos if n[0] not in ids]
    print("faltam no servidor:", len(faltam))
    if not aplicar:
        print("SIMULAÇÃO — nada gravado (use --aplicar)")
        return 0
    open(ASSET, "w", encoding="utf-8", newline="").write(fimLinha.join(linhas))
    # inserção em texto, antes do fim da lista "itens", no mesmo formato (indent=1) — o resto do arquivo fica igual
    fim = raw.rstrip().rfind("]")
    bloco = "".join(",\n  " + json.dumps({"id": n[0], "coins": n[4], "rubis": 0, "campo": "", "gratis": False, "trocavel": True},
                                           ensure_ascii=False, indent=1).replace("\n", "\n  ") for n in faltam)
    antes = raw[:fim].rstrip()
    novo = antes + bloco + "\n " + raw[fim:]
    json.loads(novo)   # tem que continuar JSON válido
    open(SERV, "w", encoding="utf-8", newline="").write(novo)
    print("GRAVADO: %d preços no Catalogo.asset, %d itens no catálogo do servidor" % (len(novos), len(faltam)))
    return 0


if __name__ == "__main__":
    sys.exit(main())

# Gera as entradas do lote 2 (237 pipas) para Resources/PipasModelos/catalogo.json a partir da lista das referências
# (refs.txt: bytes|LxA|nome). Não toca em nada do Blender: só nomes e tamanhos dos PNGs de referência.
import json, re, sys, unicodedata, pathlib

D = pathlib.Path(sys.argv[1])
linhas = [l.rstrip("\n") for l in (D / "refs.txt").read_text(encoding="utf-8").splitlines() if l.strip()]

FAMILIAS = {  # nome no arquivo -> (singular, categoria)
    "Arqueopterix": ("Arqueópterix", "pre"), "Aves_Trovao": ("Ave-do-trovão", "mitica"), "Cocatrizes": ("Cocatriz", "mitica"),
    "Dimorfodontes": ("Dimorfodonte", "pre"), "Dragoes": ("Dragão", "mitica"), "Fenix": ("Fênix", "mitica"), "Grifos": ("Grifo", "mitica"),
    "Microrraptores": ("Microrraptor", "pre"), "Pegasos": ("Pégaso", "mitica"), "Pteranodontes": ("Pteranodonte", "pre"),
    "Quetzalcoatlos": ("Quetzalcoatlo", "pre"), "Ranforrincos": ("Ranforrinco", "pre"), "Tapejaras": ("Tapejara", "pre"),
    "Tropeognatos": ("Tropeognato", "pre"), "Wyverns": ("Wyvern", "mitica"),
}
# categoria -> (material, tipoVela, base, faixa): preço = base + faixa * detalhe (0..1), de 10 em 10
CAT = {
    "quadrada":   ("Papel", "seda", 420, 120),
    "competicao": ("Papel", "seda", 460, 140),
    "morcego":    ("Papel", "seda", 520, 140),
    "veloster":   ("Papel", "seda", 560, 140),
    "animal":     ("Tecido", "nylon", 680, 200),
    "pre":        ("Tecido", "nylon", 820, 220),
    "mitica":     ("Tecido", "nylon", 900, 260),
}
DESC = {
    "Papel": "Papel de seda e varetas de bambu, linha na borda e aba colada por trás. Não é impermeável.",
    "Tecido": "Nylon ripstop com varetas de fibra e bainha costurada. Impermeável: dá para empinar na chuva.",
}
CORES = [  # palavra no nome -> cor (rabiola em voo)
    (r"vermelh|rubro|carmesim|bordô", "#D81E19"), (r"laranja|terracota|fogo|chamas", "#F27219"),
    (r"amarel|dourad|ouro|sol\b", "#F2C319"), (r"verde|esmeralda|menta|oliva|limão|kiwi", "#2E9E44"),
    (r"ciano|turquesa|verde-mar|petróleo|água", "#19B5C9"), (r"azul|cobalto|índigo|marinho", "#1F5FD6"),
    (r"roxa|roxo|púrpura|violeta|lavanda", "#7B2FBF"), (r"magenta|rosa|pink", "#E0409A"), (r"coral", "#F27A5E"),
    (r"pret|carvão|ninja|morcego vampiro|caveira", "#1A1A1A"), (r"branc|marfim|prata|prateada|lua", "#F2F2F2"),
]
PADRAO_CAT = {"mitica": ("#D81E19", "#F2C319"), "pre": ("#2E9E44", "#F27219"), "animal": ("#1F5FD6", "#F2C319"),
              "quadrada": ("#D81E19", "#F2F2F2"), "competicao": ("#D81E19", "#F2F2F2"), "morcego": ("#7B2FBF", "#F2C319"),
              "veloster": ("#19B5C9", "#F27219")}

def categoria(n):
    m = re.match(r"([A-Za-z_]+?)_(\d)$", n)
    if m and m.group(1) in FAMILIAS: return FAMILIAS[m.group(1)][1]
    if re.search(r"Thunderbird|dragão mítico|Fênix de|grifo de asas|Pégaso de Asas|wyvern|cockatrice", n): return "mitica"
    if re.search(r"Archaeopteryx|Dimorphodon|Microraptor|pteranodonte|Rhamphorhynchus|Quetzalcoatlus|Tapejara|Tropeognathus", n): return "pre"
    if "Veloster" in n: return "veloster"
    if re.search(r"charuto|lápis|\bGT\b|britt|peixinho|diamante", n, re.I): return "competicao"
    if "morcego" in n: return "morcego"
    if re.search(r"asas|borboleta|mariposa", n): return "animal"
    return "quadrada"

def nome_loja(n):
    m = re.match(r"([A-Za-z_]+?)_(\d)$", n)
    if m and m.group(1) in FAMILIAS: return f"{FAMILIAS[m.group(1)][0]} {m.group(2)}"
    s = re.sub(r"-\d+$", "", n)
    s = re.sub(r"^Pipa[ -]", "", s)
    s = s.replace("Thunderbird geométrico_ pipa de asas abertas", "Thunderbird geométrico de asas abertas")
    s = s.replace("de diamante isolada em fundo transparente", "Diamante clássica")
    s = s.replace(" geschniegelt", "")
    s = re.sub(r"^de (abelha|corrida|tigre)", r"\1", s)
    return titulo(s)

MINUSC = {"de", "do", "da", "dos", "das", "com", "e", "em", "a", "o"}
def titulo(s):
    out = []
    for i, w in enumerate(s.split(" ")):
        if w.upper() == "BRITT" or w == "Britt": w = "Britt"
        elif w.isupper() and len(w) > 1: pass                      # GT
        elif i > 0 and w.lower() in MINUSC: w = w.lower()
        else: w = w[:1].upper() + w[1:].lower() if not re.search(r"[A-Z].*[A-Z]", w[1:]) else w[:1].upper() + w[1:]
        out.append(w)
    return " ".join(out)

def slug(n):
    a = unicodedata.normalize("NFKD", n).encode("ascii", "ignore").decode().lower()
    return re.sub(r"_+", "_", re.sub(r"[^a-z0-9]+", "_", a)).strip("_")

def cores(n, cat):
    achadas = []
    for padrao, cor in CORES:
        if re.search(padrao, n, re.I) and cor not in achadas: achadas.append(cor)
    a, b = PADRAO_CAT[cat]
    if not achadas: return a, b
    if len(achadas) == 1: return achadas[0], ("#F2F2F2" if achadas[0] != "#F2F2F2" else a)
    return achadas[0], achadas[1]

ROMANOS = ["", " II", " III", " IV"]
saida, vistos, tabela = [], {}, []
for l in linhas:
    b, dim, n = l.split("|", 2)
    w, h = (int(x) for x in dim.split("x"))
    cat = categoria(n)
    mat, vela, base, faixa = CAT[cat]
    detalhe = min(1.0, max(0.0, (int(b) - 900000) / 900000))
    preco = int(round((base + faixa * detalhe) / 10.0)) * 10
    nome = nome_loja(n)
    k = vistos.get(nome.lower(), 0); vistos[nome.lower()] = k + 1
    ca, cb = cores(n, cat)
    saida.append({"_nome": nome, "_k": k, "id": "pipa_l2_" + re.sub(r"^pipa_", "", slug(n)), "modelo": "Lote2/" + n, "preco": preco, "material": mat,
                  "tipoVela": vela, "descricao": DESC[mat], "largura": round(w / 1100, 4), "altura": round(h / 1100, 4),
                  "cauda": False, "corA": ca, "corB": cb, "referencia": n + ".png", "lote": 2, "_cat": cat})
# nomes repetidos: o 1º fica como está, os outros ganham II, III...
contagem = {}
for e in saida: contagem[e["_nome"].lower()] = contagem.get(e["_nome"].lower(), 0) + 1
pipas = []
for e in saida:
    nome = e["_nome"] + (ROMANOS[e["_k"]] if contagem[e["_nome"].lower()] > 1 else "")
    p = {"id": e["id"], "modelo": e["modelo"], "nome": nome}
    p.update({k: v for k, v in e.items() if not k.startswith("_") and k not in ("id", "modelo")})
    pipas.append(p); tabela.append((e["_cat"], p["preco"], nome, e["modelo"][6:]))
assert len({p["id"] for p in pipas}) == len(pipas), "id repetido"
assert len({p["nome"] for p in pipas}) == len(pipas), "nome repetido"
(D / "lote2_entradas.json").write_text(json.dumps(pipas, ensure_ascii=False, indent=1), encoding="utf-8")
with open(D / "lote2_tabela.txt", "w", encoding="utf-8") as f:
    for c, p, nome, arq in sorted(tabela):
        f.write(f"{c:10s} {p:5d}  {nome}   <{arq}>\n")
from collections import defaultdict
r = defaultdict(list)
for c, p, _, _ in tabela: r[c].append(p)
for c, v in sorted(r.items(), key=lambda x: min(x[1])): print(f"{c:10s} {len(v):3d} pipas  {min(v)}–{max(v)} RC")
print(len(pipas), "entradas")

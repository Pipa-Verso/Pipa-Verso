"""Gera dados/catalogo.json a partir da lista fixa Catalogo.Itens do jogo (Demo/EstadoDemo.cs).

PROVISÓRIO: só lê os itens escritos à mão no código. Roupas Genies e visuais entram no catálogo do jogo em
tempo de execução (AdicionarRoupasGenies/AdicionarVisuais); o catálogo completo sai do exportador do Unity
(tools/online/unity/ExportarCatalogoServidor.cs), que substitui este arquivo na janela combinada.

18/11/2026 (T7): as pipas-modelo entram também, do mesmo arquivo que o jogo lê (Resources/PipasModelos/catalogo.json,
PipasModelos.AdicionarAoCatalogo), com o preço do jogo. As skins apagadas do jogo (Catalogo.SkinsRemovidas) não podem
aparecer: o script para com erro se alguma voltar.
"""
import json, re, sys, pathlib

RAIZ = pathlib.Path(__file__).resolve().parents[5]
FONTE = RAIZ / "PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs"
MODELOS = RAIZ / "PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/catalogo.json"
SAIDA = pathlib.Path(__file__).resolve().parents[1] / "dados/catalogo.json"
CAMPO = {"skin": "pipaModelo", "linha": "linha", "rabiola": "rabiola", "bone": "bone", "bag": "bag"}
CONST = {"Equip.PrecoSkinBasica": 1000}

def valor(expr):
    expr = expr.strip()
    return CONST[expr] if expr in CONST else int(expr)

texto = FONTE.read_text(encoding="utf-8")
corpo = texto[texto.index("public static readonly List<Item> Itens"):]
corpo = corpo[:corpo.index("};")]
itens = []
for m in re.finditer(r'new Item \{([^}]*)\}', corpo):
    c = m.group(1)
    id_ = re.search(r'id = "([^"]+)"', c).group(1)
    tipo = re.search(r'tipo = "([^"]+)"', c).group(1)
    preco = re.search(r'\bpreco = ([^,]+),', c)
    rubis = re.search(r'precoRubis = ([^,]+),', c)
    itens.append({"id": id_, "tipo": tipo, "coins": valor(preco.group(1)) if preco else 0, "rubis": valor(rubis.group(1)) if rubis else 0})
# pipas-modelo: skins da Reelo Pipas, como o jogo põe no Catalogo em tempo de execução
for p in json.loads(MODELOS.read_text(encoding="utf-8"))["pipas"]:
    itens.append({"id": p["id"], "tipo": "skin", "coins": int(p["preco"]), "rubis": 0})
# skins apagadas do jogo (TAREFA 4, 18/11/2026): nenhuma pode ficar à venda no servidor
bloco = texto[texto.index("SkinsRemovidas = new Dictionary"):]
removidas = set(re.findall(r'\{ "([^"]+)", \d+ \}', bloco[:bloco.index("};")]))
assert removidas, "não achei Catalogo.SkinsRemovidas no EstadoDemo.cs"
voltaram = sorted(removidas & {it["id"] for it in itens})
if voltaram: sys.exit("skins apagadas do jogo ainda no catálogo: " + ", ".join(voltaram))
ids = [it["id"] for it in itens]
if len(ids) != len(set(ids)): sys.exit("id repetido no catálogo")
saida = []
for it in itens:
    gratis = it["coins"] == 0 and it["rubis"] == 0
    saida.append({"id": it["id"], "coins": it["coins"], "rubis": it["rubis"], "campo": CAMPO.get(it["tipo"], ""),
                  "gratis": gratis, "trocavel": not gratis})
SAIDA.write_text(json.dumps({"_fonte": "EstadoDemo.cs + Resources/PipasModelos/catalogo.json (provisório)", "itens": saida}, ensure_ascii=False, indent=1), encoding="utf-8")
print(len(saida), "itens ->", SAIDA, "| skins apagadas conferidas:", len(removidas))

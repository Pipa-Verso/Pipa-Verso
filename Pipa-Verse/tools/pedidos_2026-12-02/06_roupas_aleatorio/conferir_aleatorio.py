# Item 06 (02/12/2026) — conferência contra regressão: o Aleatório do espelho/guarda-roupa tem que sortear da MESMA lista
# que a grade mostra (PecasDaGrade) e refazer as sub-abas depois do sorteio. Reprova (código 1) se o defeito voltar.
import os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CS = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "Demo", "CriacaoGenies.cs")


def corpo(fonte, assinatura):
    i = fonte.index(assinatura)
    j = fonte.index("{", i)
    n = 0
    for k in range(j, len(fonte)):
        n += fonte[k] == "{"
        n -= fonte[k] == "}"
        if n == 0:
            return fonte[j:k + 1]
    raise ValueError(assinatura)


ASSET = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "AvatarProprio", "Catalogo.asset")
SERV = os.environ.get("PV06_SERV") or os.path.join(RAIZ, "tools", "online", "servidor", "modulo", "dados", "catalogo.json")
ESTADO = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "Demo", "EstadoDemo.cs")
LISTA = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "AvatarProprio", "CatalogoAvatar.cs")
GRUPOS = ("Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Shoes")   # categorias que o Aleatorio sorteia


def conferir_dados():
    """02/12/2026 (coordenador): peças sorteáveis ⊆ grade do espelho e ⊆ loja Reelo Wear (jogo e servidor online),
    na mesma categoria e no mesmo gênero."""
    import importlib.util, json
    falhas = []
    spec = importlib.util.spec_from_file_location("listar_pecas", os.path.join(os.path.dirname(os.path.abspath(__file__)), "listar_pecas.py"))
    lp = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(lp)
    rows = lp.entradas()
    # grade = CatalogoAvatar.Lista (noCatalogo) filtrada pela aba; o Aleatorio usa a mesma PecasDaGrade (conferido no código)
    lista = open(LISTA, encoding="utf-8-sig").read()
    if "e.noCatalogo) yield return e" not in lista:
        falhas.append("CatalogoAvatar.Lista mudou (a grade do espelho não é mais noCatalogo) — rever esta conferência")
    sorteaveis = [r for r in rows if r.get("tipo") == "6" and r.get("categoria") in GRUPOS and r.get("noCatalogo") == "1"]
    # loja do jogo = EstadoDemo.AdicionarPecasAvatar: precoLoja > 0, parte = categoria, publico = publico da entrada
    est = open(ESTADO, encoding="utf-8-sig").read()
    corpo_loja = corpo(est, "public static void AdicionarPecasAvatar()")
    for trecho in ("e.precoLoja > 0", "parte = e.categoria", "publico = e.publico", "preco = e.precoLoja"):
        if trecho not in corpo_loja:
            falhas.append("loja do jogo (EstadoDemo.AdicionarPecasAvatar) não tem mais '%s'" % trecho)
    fora_loja = [r for r in sorteaveis if int(r.get("precoLoja", "0")) <= 0]
    for r in fora_loja:
        falhas.append("peça sorteável fora da loja do jogo: %s (%s, %s)" % (r["id"], r.get("nome"), r.get("categoria")))
    serv = {it["id"]: it for it in json.load(open(SERV, encoding="utf-8"))["itens"]}
    for r in sorteaveis:
        it = serv.get(r["id"])
        if it is None:
            falhas.append("peça sorteável fora do catálogo do servidor online: %s (%s)" % (r["id"], r.get("nome")))
        elif int(r.get("precoLoja", "0")) > 0 and (it.get("coins") != int(r["precoLoja"]) or it.get("gratis")):
            falhas.append("preço diferente jogo x servidor: %s jogo=%s servidor=%s" % (r["id"], r["precoLoja"], it.get("coins")))
    if not falhas:
        print("APROVADO: %d peças sorteáveis — todas na grade do espelho (noCatalogo), na loja do jogo (precoLoja>0, mesma categoria e "
              "gênero) e no catálogo do servidor com o mesmo preço" % len(sorteaveis))
    return falhas


def main():
    f = open(CS, encoding="utf-8-sig").read()
    falhas = []
    if "IEnumerable<EntradaCatalogo> PecasDaGrade(" not in f:
        falhas.append("PecasDaGrade (fonte única das peças da grade) sumiu")
    ale = corpo(f, "void Aleatorio()")
    if "cat.Lista(TipoPeca.Roupa" in ale:
        falhas.append("Aleatorio lê roupas direto do catálogo (cat.Lista) em vez de PecasDaGrade")
    if "PecasDaGrade(cat" not in ale:
        falhas.append("Aleatorio não usa PecasDaGrade")
    if re.search(r"NaAba\([^)]*m\.Masculino\)", ale):
        falhas.append("Aleatorio voltou a filtrar pelo corpo sorteado, diferente da aba da grade")
    if "MudarAba(aba)" not in ale:
        falhas.append("Aleatorio não refaz as sub-abas (Masculino/Feminino e categorias ficam as de antes)")
    pre = corpo(f, "async UniTaskVoid PreencherAsync(")
    if "PecasDaGrade(cat, categoriaRoupa)" not in pre:
        falhas.append("a grade de roupas não usa PecasDaGrade")
    sub = corpo(f, "List<(string id, string nome)> SubAbas(")
    if "PecasDaGrade(cat" not in sub:
        falhas.append("as sub-abas de roupas não usam PecasDaGrade")
    falhas += conferir_dados()
    for x in falhas:
        print("REPROVADO:", x)
    if not falhas:
        print("APROVADO: Aleatório, grade e sub-abas usam a mesma lista (PecasDaGrade); sub-abas refeitas após o sorteio")
    return 1 if falhas else 0


# 02/12 (coordenador): nenhuma peça à venda com nome em inglês (os 75 nomes antigos foram traduzidos; nomes_ptbr.py)
import subprocess as _sp, sys as _sys, os as _os
def _nomes():
    _env = dict(_os.environ, PYTHONIOENCODING="utf-8")
    _r = _sp.run([_sys.executable, _os.path.join(_os.path.dirname(_os.path.abspath(__file__)), "nomes_ptbr.py"), "conferir"],
                 stdout=_sp.PIPE, stderr=_sp.PIPE, env=_env)
    _out = (_r.stdout or b"").decode("utf-8", "replace").strip(); _err = (_r.stderr or b"").decode("utf-8", "replace")
    print(_out.splitlines()[-1] if _out else _err[-300:])
    if _r.returncode != 0:
        print("REPROVADO: peça do espelho ou da loja com nome em inglês"); return 1
    print("APROVADO: peças do espelho e da loja com nome em português"); return 0


def _tudo():
    r = main()
    return r or _nomes()


if __name__ == "__main__":
    sys.exit(_tudo())

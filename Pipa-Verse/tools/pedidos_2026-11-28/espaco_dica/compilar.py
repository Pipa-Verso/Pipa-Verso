# 28/11/2026 — compila a seco o Assembly-CSharp do projeto como está, fora do Unity (csc do editor, lista do Unity em Library/Bee).
# 30/11: acrescenta os .cs de Assets (fora de pastas Editor) que a lista do Bee ainda não tem (arquivos novos do lote, criados com o editor fechado).
# Uso: [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, tempfile, io
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19")))
import provar as P
c = tempfile.mkdtemp(prefix="compilar_seco_")
linhas = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {})
tem = {l.strip('"').replace("\\", "/") for l in linhas if l.strip('"').endswith(".cs")}
novos = []
for raiz, dirs, arqs in os.walk(os.path.join(P.P, "Assets")):
    rel = os.path.relpath(raiz, P.P).replace("\\", "/")
    if "/Editor" in "/" + rel + "/" and ("/Editor/" in "/" + rel + "/"): continue
    for a in arqs:
        if a.endswith(".cs"):
            r = rel + "/" + a
            if r not in tem and r.startswith("Assets/PipaVerse/"): novos.append(r)
linhas += ['"%s"' % n for n in novos]
P.L("  .cs novos acrescentados à lista do Bee: %d %s" % (len(novos), novos))
n = P.csc("Assembly-CSharp", linhas, c)
io.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "compilacao.txt"), "w", encoding="utf-8").write("\n".join(P.SAI) + "\n")
print("erros CS:", n)

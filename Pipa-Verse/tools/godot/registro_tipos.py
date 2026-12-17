"""Registro de tipos C# (Unity) -> GDScript (Godot) para o porte. Gera tools/godot/registro_tipos.tsv:
cs_arquivo  tipo(class/struct/enum/interface)  nome_completo  class_name_godot  caminho_gd  parcial
Regras: tipo de topo vira arquivo próprio; class_name = nome C# se único, senão Prefixo(pasta)+Nome.
Classes parciais: cada arquivo .cs vira um fragmento .gdpart (scripts/<classe>/partes/) e juntar_parciais.py gera o .gd."""
import os, re, sys, collections
RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\tools\godot\registro_tipos.tsv"
decl = re.compile(r"^(\s*)(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|unsafe|new)\s+)*(class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)")
def snake(s):
    s = re.sub(r"(?<=[a-z0-9])([A-Z])", r"_\1", s); s = re.sub(r"(?<=[A-Z])([A-Z][a-z])", r"_\1", s)
    return s.lower()
GODOT = set(l.strip() for l in open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot/ferramentas\classes_godot.txt", encoding="utf-8"))
## Renomeações fixas (nome global escondia classe interna de outro script; decidido na integração 29/11)
RENOMEAR = {"PipaVerse.Quadras.Dados": "BasqueteDados", "PipaVerse.FutebolPES.Ficha": "FutebolPESMotorFicha"}
itens = []
for dp, dn, fn in os.walk(RAIZ):
    if os.sep + "Editor" in dp + os.sep: continue
    for f in fn:
        if not f.endswith(".cs"): continue
        p = os.path.join(dp, f); rel = os.path.relpath(p, RAIZ).replace("\\", "/")
        txt = open(p, encoding="utf-8-sig", errors="replace").read()
        ns = re.search(r"^\s*namespace\s+([\w.]+)\s*(;)?", txt, re.M)
        nsn = ns.group(1) if ns else ""
        file_scoped = bool(ns and ns.group(2))
        nivel = 0 if (file_scoped or not ns) else 4
        prof = 0
        for linha in txt.split("\n"):
            m = decl.match(linha)
            if m:
                ind = len(m.group(1).expandtabs(4))
                if ind <= nivel and prof <= (0 if (file_scoped or not ns) else 1):
                    itens.append((rel, m.group(2), (nsn + "." if nsn else "") + m.group(3), m.group(3), "partial" in linha))
            prof += linha.count("{") - linha.count("}")
cont = collections.Counter(i[3] for i in itens if not i[4])
parciais = {i[2] for i in itens if i[4]}
vistos = set(); linhas = []
for rel, kind, full, nome, parcial in sorted(itens):
    pasta = os.path.dirname(rel)
    pref = "".join(w[:1].upper() + w[1:] for w in re.split(r"[/_]", pasta) if w) if pasta else ""
    cname = nome if (cont[nome] <= 1 or full in parciais) else (pref + nome)
    if cname in GODOT: cname = "PV" + cname
    cname = RENOMEAR.get(full, cname)
    base = "scripts/" + ("/".join(snake(x) for x in pasta.split("/")) + "/" if pasta else "jogo_raiz/")
    if full in parciais:
        principal = next((i[0] for i in itens if i[2] == full and os.path.splitext(os.path.basename(i[0]))[0] == nome), rel)
        pp = os.path.dirname(principal)
        base_p = "scripts/" + ("/".join(snake(x) for x in pp.split("/")) + "/" if pp else "jogo_raiz/")
        gd = base_p + snake(nome) + ".gd"
        frag = base_p + snake(nome) + "_partes/" + snake(os.path.splitext(os.path.basename(rel))[0]) + ".gdpart"
        linhas.append((rel, kind, full, cname, frag, "parcial->" + gd)); continue
    gd = base + snake(cname) + ".gd"
    if (full, gd) in vistos: continue
    vistos.add((full, gd))
    linhas.append((rel, kind, full, cname, gd, ""))
dup = collections.Counter(l[3] for l in linhas if not l[5])
with open(SAIDA, "w", encoding="utf-8") as o:
    o.write("cs_arquivo\ttipo\tnome_completo\tclass_name\tcaminho_gd\tparcial\n")
    for l in linhas: o.write("\t".join(l) + "\n")
print(len(linhas), "tipos;", sum(1 for l in linhas if l[5]), "fragmentos parciais; nomes ainda repetidos:", [k for k, v in dup.items() if v > 1])

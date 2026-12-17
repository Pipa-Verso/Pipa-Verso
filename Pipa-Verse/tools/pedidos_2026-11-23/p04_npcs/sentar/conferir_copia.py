# 26/11/2026 (P04 SENTAR): conferencia FORA do Unity do resultado da cadeia de patches, para nao repetir o CS0102 (membro definido duas vezes).
# Uso: python -I conferir_copia.py <pasta com Morador.cs CadeiraConferida.cs AssentoNpc.cs Personagem.cs PesNoChaoNpc.cs>
# Por arquivo: membros da classe (linhas com 8 espacos de recuo) declarados mais de uma vez com o mesmo nome e a mesma forma (campo/metodo),
# e o balanco de chaves e parenteses. Nao substitui o compilador; so pega os erros que ja aconteceram.
import collections, io, os, re, sys

d = sys.argv[1]
ruim = False
for n in ("Morador.cs", "CadeiraConferida.cs", "AssentoNpc.cs", "Personagem.cs", "PesNoChaoNpc.cs"):
    s = io.open(os.path.join(d, n), encoding="utf-8-sig", newline="").read().replace("\r\n", "\n")
    campos, metodos = collections.Counter(), collections.Counter()
    for l in s.split("\n"):
        if not l.startswith("        ") or l.startswith("         "):
            continue
        t = l.strip()
        if t.startswith(("//", "[", "{", "}", "#")):
            continue
        m = re.match(r"(?:(?:public|private|protected|internal|static|readonly|const|override|virtual)\s+)*[\w<>\[\],\.\?]+(?:\s*<[^>]*>)?\s+(\w+)\s*(\(|=|;|,|\{)", t)
        if not m:
            continue
        if m.group(2) == "(":
            metodos[m.group(1) + "(" + str(t.count(",")) + ")"] += 1   # sobrecargas com numero de virgulas diferente nao contam
        else:
            for nome in re.findall(r"(\w+)\s*(?:=[^,;]*)?[,;]", t.split("//")[0]):
                campos[nome] += 1
    rc = {k: v for k, v in campos.items() if v > 1 and not k[0].isdigit() and k not in ("f", "true", "false", "null")}
    rm = {k: v for k, v in metodos.items() if v > 1}
    ok = s.count("{") == s.count("}") and s.count("(") == s.count(")")
    ruim |= bool(rm) or not ok
    print(f"{n}: metodos repetidos {rm if rm else 'nenhum'} | campos com o mesmo nome {rc if rc else 'nenhum'} | chaves {s.count('{')}/{s.count('}')} parenteses {s.count('(')}/{s.count(')')} {'ok' if ok else 'DESBALANCEADO'}")
sys.exit(1 if ruim else 0)

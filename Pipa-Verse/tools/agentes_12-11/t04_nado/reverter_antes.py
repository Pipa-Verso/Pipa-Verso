# t04 (12/11/2026, Fase B): reconstrói antes/ = arquivo ATUAL de Assets SEM o patch do t04 (inverte os trechos do patch_nado.py).
# Uso: python reverter_antes.py <Scripts dir> <pasta de saída>   — não grava em Assets; falha sem gravar se algum trecho não bater.
import sys, io, os, importlib.util
S, OUT = sys.argv[1], sys.argv[2]
spec = importlib.util.spec_from_file_location("p", os.path.join(os.path.dirname(os.path.abspath(__file__)), "patch_nado.py"))
src = io.open(spec.origin, encoding="utf-8").read()
src = src.split("novos = {}")[0].replace("S = sys.argv[1]", "S = %r" % S)   # só a tabela TROCAS
ns = {}; exec(compile(src, "patch_nado.py", "exec"), ns)
for f, trocas in ns["TROCAS"].items():
    raw = io.open(f, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
    txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = txt.replace("\r\n", "\n")
    for a, b in trocas:
        n = t.count(b)
        if n != 1: print("FALHA", os.path.basename(f), n, repr(b[:70])); sys.exit(1)
        t = t.replace(b, a)
    if "AjustesNado" in t: print("FALHA: ainda cita AjustesNado", f); sys.exit(1)
    io.open(os.path.join(OUT, os.path.basename(f)), "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace("\n", "\r\n") if crlf else t)
    print("OK", os.path.basename(f))

# nevoa_altura: aplica a proposta como EDIÇÃO PONTUAL no arquivo atual do disco (outro agente pode ter mudado outras partes).
# Para cada arquivo: os trechos que mudaram entre antes/<arq> e <arq> (proposta), com 2 linhas de contexto, têm que existir UMA vez
# no arquivo do disco; senão não grava nada. Uso: python patch.py <pasta Scripts/Mundo>   (sai 0 = gravado, 2 = já aplicado, 1 = erro)
import difflib, os, sys
P = os.path.dirname(os.path.abspath(__file__)); D = sys.argv[1]
ARQS = ["Horizonte.cs", "StreamingSetores.cs"]
def ler(p): return open(p, encoding="utf-8", newline="").read()
novos = {}
for a in ARQS:
    disco = ler(os.path.join(D, a))
    if "NaAltura(" in disco: print(f"{a}: JÁ APLICADO"); sys.exit(2)
    antes, prop = ler(os.path.join(P, "antes", a)), ler(os.path.join(P, a))
    nl = "\r\n" if "\r\n" in disco else "\n"
    A = antes.replace("\r\n", "\n").split("\n"); B = prop.replace("\r\n", "\n").split("\n")
    texto = disco.replace("\r\n", "\n")
    for tag, i1, i2, j1, j2 in reversed(difflib.SequenceMatcher(None, A, B, autojunk=False).get_opcodes()):
        if tag == "equal": continue
        c0, c1 = max(0, i1 - 2), min(len(A), i2 + 2)
        velho = "\n".join(A[c0:c1]); novo = "\n".join(A[c0:i1] + B[j1:j2] + A[i2:c1])
        n = texto.count(velho)
        if n != 1: print(f"{a}: trecho das linhas {i1 + 1}-{i2} achado {n}x no disco (outro agente mexeu?) — NADA GRAVADO"); sys.exit(1)
        texto = texto.replace(velho, novo)
    novos[a] = texto.replace("\n", nl)
for a, t in novos.items():
    open(os.path.join(D, a), "w", encoding="utf-8", newline="").write(t); print(f"{a}: gravado")
sys.exit(0)

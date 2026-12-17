# t33: aplica as edições PONTUAIS (relendo o disco agora) em CicloDiaNoite.cs e ChuvaClima.cs + cria Resources/ciclo_dia_noite.json.
# Cada bloco antigo tem de aparecer UMA vez no arquivo do disco; senão não grava nada e sai com erro.
import difflib, shutil, sys, os, time
T = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t33_duracao_dia/"
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
def ler(p): return open(p, encoding="utf-8", newline="").read()
def blocos(antes, depois):
    a = antes.splitlines(True); m = depois.splitlines(True); r = []
    for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(None, a, m, autojunk=False).get_opcodes():
        if tag == 'equal': continue
        r.append(("".join(a[i1-1:i2+1]), "".join(a[i1-1:i1] + m[j1:j2] + a[i2:i2+1])))
    return r
saida = {}
for nome, rel, antes in [("CicloDiaNoite.cs", "Scripts/Mundo/CicloDiaNoite.cs", "antes/CicloDiaNoite_1545.cs"),
                         ("ChuvaClima.cs", "Scripts/GTA4/Mundo/ChuvaClima.cs", "antes/ChuvaClima.cs")]:
    disco = ler(A + rel); novo = disco
    if (nome == "ChuvaClima.cs" and "SegundosReaisPorHora" in disco) or "class AjustesCiclo" in disco:
        print(nome, "já aplicado"); continue
    for velho, bom in blocos(ler(T + antes), ler(T + nome)):
        if novo.count(velho) != 1: print("ABORTA:", nome, "bloco não encontrado/único:", velho[:120]); sys.exit(1)
        novo = novo.replace(velho, bom)
    saida[A + rel] = (disco, novo)
if "--teste" in sys.argv: print("TESTE ok:", [os.path.basename(k) for k in saida]); sys.exit(0)
os.makedirs(T + "antes", exist_ok=True)
for p, (disco, novo) in saida.items():
    open(T + "antes/" + os.path.basename(p) + time.strftime("_%H%M_disco"), "w", encoding="utf-8", newline="").write(disco)
    open(p, "w", encoding="utf-8", newline="").write(novo); print("gravado", p)
shutil.copy(T + "ciclo_dia_noite.json", A + "Resources/ciclo_dia_noite.json"); print("json ok")

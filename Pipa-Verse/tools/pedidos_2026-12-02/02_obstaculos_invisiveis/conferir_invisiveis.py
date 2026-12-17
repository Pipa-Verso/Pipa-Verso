# Conferência contra regressão do item 02 (lote 02/12): colisor SEM DESENHO = colisor ligado (não-gatilho) dentro de objeto DESLIGADO.
# Lê só o YAML do disco (sem Unity). REPROVA (código 1) se:
#  - a fonte ReeloCity tiver qualquer um fora das exceções (Interiores/* o jogo liga; Cap2_* a missão liga; Torre_T* lei das torres);
#  - o núcleo do editor (Gerado/Cidade/ReeloCity.unity) ou o núcleo da cópia da build (PipaVerse-Web) tiver "_colisor" ligado cujo
#    objeto de origem está desligado na fonte (parede invisível do Separar);
#  - alguma cena de setor Perto_* do editor tiver colisor ligado em objeto desligado fora das exceções.
# Uso: python conferir_invisiveis.py [--sem-web] [--sem-setores]
import sys, os, subprocess, tempfile, glob
R = "D:/Pipa Verse/Pipa-Verse"; W = "D:/Pipa Verse/PipaVerse-Web"
S = R + "/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts"; A = os.path.dirname(os.path.abspath(__file__))
EXC = ("Interiores/", "/Cap2_", "/Torre_T", "Cap2_", "Torre_T", "Interior_")
tmp = tempfile.mkdtemp(); falhas = []
def ind(cena, nome):
    pk = os.path.join(tmp, nome + ".pkl"); subprocess.run([sys.executable, S + "/indice.py", cena, pk], check=True, capture_output=True); return pk
def censoA(pk, rotulo):
    ts = os.path.join(tmp, rotulo + ".tsv"); subprocess.run([sys.executable, A + "/censo.py", pk, ts], check=True, capture_output=True)
    ruins = [l.split("\t") for l in open(ts, encoding="utf-8").readlines()[1:] if l.startswith("A_")]
    ruins = [r for r in ruins if not any(e in r[1] for e in EXC)]
    return ruins
fonte = ind(R + "/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity", "fonte")
r = censoA(fonte, "fonte"); print("fonte ReeloCity: colisor em objeto desligado (fora das exceções) =", len(r))
for x in r[:20]: print("   ", x[1], x[3])
if r: falhas.append("fonte")
nucleos = [("nucleo_editor", R + "/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity")]
if "--sem-web" not in sys.argv: nucleos.append(("nucleo_build", W + "/Assets/PipaVerse/Cenas/ReeloCity.unity"))
CHK = A + "/fantasma_nucleo.py"
for rot, cena in nucleos:
    if not os.path.exists(cena): print(rot, "não existe:", cena); continue
    pk = ind(cena, rot)
    r2 = subprocess.run([sys.executable, CHK, fonte, pk], capture_output=True, text=True, encoding="utf-8")
    n = [l for l in r2.stdout.splitlines() if l.strip()]
    print(rot, ': "_colisor" ligado sem origem LIGADA na fonte (desligada ou apagada) =', len(n))
    for x in n[:10]: print("   ", x[:150])
    if n: falhas.append(rot)
if "--sem-setores" not in sys.argv:
    # 02/12 (coordenador): nos setores o caminho perde o "Interiores/" (vira "cena/Garagem_*", "provador/lateral"); a exceção
    # das salas que o jogo liga é reconhecida pela POSIÇÃO: mesmo nome + mesma posição (≤ 0,1 m) de um objeto sob Interiores/ na fonte.
    ts0 = os.path.join(tmp, "fonte_todos.tsv"); subprocess.run([sys.executable, A + "/censo.py", fonte, ts0], check=True, capture_output=True)
    def xz(s):
        p = s.replace(",", ".").split(); return (float(p[1]), float(p[5])) if len(p) >= 6 else None   # "x X y Y z Z"
    interiores = [(l.split("\t")[1].split("/")[-1], xz(l.split("\t")[3])) for l in open(ts0, encoding="utf-8").readlines()[1:]
                  if l.startswith("A_") and "Interiores/" in l.split("\t")[1]]
    def de_interior(r):
        n, p = r[1].split("/")[-1], xz(r[3])
        return p is not None and any(n == m and q and abs(p[0] - q[0]) <= 0.1 and abs(p[1] - q[1]) <= 0.1 for m, q in interiores)
    tot = 0
    for f in sorted(glob.glob(R + "/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores/Perto_*.unity")):
        nome = os.path.splitext(os.path.basename(f))[0]; pk = ind(f, nome)
        rr = [r for r in censoA(pk, nome) if not de_interior(r)]; os.remove(pk)
        if rr: tot += len(rr); print("   setor", nome, len(rr), rr[0][1])
    print("setores Perto_* do editor: colisor em objeto desligado =", tot)
    if tot: falhas.append("setores")
print("OBSTÁCULO INVISÍVEL: " + ("OK" if not falhas else "REPROVADO em " + ", ".join(falhas)))
sys.exit(1 if falhas else 0)

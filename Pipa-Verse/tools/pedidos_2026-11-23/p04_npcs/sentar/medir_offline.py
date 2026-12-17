# 26/11/2026 (P04 SENTAR): tres medidas FORA do Unity para fechar o patch. Rodar da pasta medidas/:  python -I ../sentar/medir_offline.py
#  A) limiares da altura tirados do CLIPE: em cadeira_sentar.anim / cadeira_levantar.anim, a fracao do clipe em que o corpo ja esta sobre o assento
#     (RootT.z a menos de 10 % do caminho do valor sentado) e o arco de RootT.y.
#  B) sola dos pes de quem esta sentado: vertice mais baixo da regiao "pe" menos o chao (y da raiz), por NPC, nos despejos de cada Play.
#  C) banco: no despejo q3 do sentare1, o corpo SEM as maos deslocado para a frente (rigido) ate 0 vertice dentro; e as maos separadas.
import glob, io, os, re, sys, collections
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import juiz

ANIM = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/"


def curva(s, attr):
    i = s.find("attribute: " + attr + "\n")
    j = s.rfind("curve:", 0, i)
    b = s[j:i]
    t = [float(x) for x in re.findall(r"\n\s+time: ([-\d.e]+)", b)]
    v = [float(x) for x in re.findall(r"\n\s+value: ([-\d.e]+)", b)]
    return np.array(t), np.array(v)


print("A) CLIPE")
for n in ("cadeira_sentar", "cadeira_levantar"):
    s = io.open(ANIM + n + ".anim", encoding="utf-8", errors="replace").read()
    t, z = curva(s, "RootT.z")
    _, y = curva(s, "RootT.y")
    f = t / t[-1]
    zs = z[-1] if n == "cadeira_sentar" else z[0]
    cam = abs(z[0] - z[-1])
    sobre = np.abs(z - zs) <= 0.10 * cam
    if n == "cadeira_sentar":
        k = int(np.argmax(sobre))
        print(f"  {n}: {len(t)} chaves, {t[-1]:.2f} s | corpo sobre o assento (z a 10 % do fim) a partir de {f[k]*100:.0f} % do clipe | y nesse ponto {y[k]:.3f}, y maximo {y.max():.3f} em {f[int(np.argmax(y))]*100:.0f} %, y final {y[-1]:.3f}")
    else:
        k = int(np.argmax(~sobre))
        print(f"  {n}: {len(t)} chaves, {t[-1]:.2f} s | corpo sai de cima do assento em {f[k]*100:.0f} % do clipe | y inicial {y[0]:.3f}, y maximo {y.max():.3f} em {f[int(np.argmax(y))]*100:.0f} %, y nesse ponto {y[k]:.3f}")

print("B) SOLA SENTADO (mm acima do chao; chao = y da raiz)")
for tag in ("sentar5", "sentarb2", "sentare1"):
    por = collections.defaultdict(list)
    for f in glob.glob("sentado_" + tag + "_*.json"):
        if "_banco_" in f:
            continue
        d, P, R, A, AT = juiz.carregar(f)
        if juiz.coxa_graus(P, R) < 55:
            continue
        pe = P[R == "pe"]
        if len(pe):
            por[d["nome"].encode("ascii", "replace").decode()].append((pe[:, 1].min() - d["raiz"][1]) * 1000)
    print("  " + tag + ": " + " | ".join(f"{k} {min(v):+.0f}..{max(v):+.0f}" for k, v in sorted(por.items())))

print("C) BANCO (despejo q3 do sentare1): corpo sem as maos, deslocado para a frente")
fs = sorted(glob.glob("sentado_sentare1_banco_q3_*.json"))
if fs:
    d, P, R, A, AT = juiz.carregar(fs[0])
    fr = np.array(d["frente"], float); fr[1] = 0; fr /= np.linalg.norm(fr)
    corpo = R != "mao"
    for f in (0.0, 0.02, 0.04, 0.06, 0.08, 0.10, 0.12, 0.15, 0.20):
        din = juiz.julgar(P[corpo] + fr * f, A, AT)
        reg = collections.Counter(R[corpo][din])
        print(f"  frente {f*100:4.0f} cm: {int(din.sum()):4d} vertices {dict((str(k), int(v)) for k, v in reg.items())}")
        if din.sum() == 0:
            break
    din = juiz.julgar(P[~corpo], A, AT)
    tri = juiz.tampo(A, AT)
    ya = float(np.mean([t[:, 1].mean() for t in tri]))
    v = P[~corpo][din]
    print(f"  maos: {int(din.sum())} vertices dentro | o mais fundo {((ya - v[:, 1]).max()*1000 if len(v) else 0):.0f} mm abaixo do tampo | assento do despejo: {d.get('assento')}")

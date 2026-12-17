# Busca a pose de fuçar com menos distorção (focinho até 1 cm do chão). Não grava ação.
import bpy, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fucar_quati.py", encoding="utf-8").read()
exec(src.split("lo, hi = 0.0, 1.0")[0])
OBJ_D = "Quati"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm.animation_data.action = None; res = []
for l_, t_, n_, h_ in itertools.product((0, 6), (6, 12, 18), (-40, -55, -70), (-70, -85, -100)):
    PRM.update(l=l_, t=t_, n=n_, h=h_); pose(1.0, 1.0); bz = boca_z()
    if bz > 0.012 or bz < -0.002: continue
    c = 0; det = []
    for nome, pre in (("frente", ("escapula", "braco", "antebraco", "mao", "dedosf")), ("cabeça", ("pescoco", "cabeca")), ("trás", ("coxa", "perna", "canela", "dedost"))):
        d = distorcao(pre); c += d["esmagadas<0.6"] + d["esticadas>1.5"]; det.append(f"{nome} {d['esmagadas<0.6']}/{d['esticadas>1.5']}")
    res.append((c, l_, t_, n_, h_, round(bz * 1000, 1), " ".join(det)))
res.sort()
for r in res[:8]: print("total %d | lombar %d tórax %d pescoço %d cabeça %d | focinho %.1f mm | %s" % r)
if res: g["fucar_prm"] = list(res[0][1:5])

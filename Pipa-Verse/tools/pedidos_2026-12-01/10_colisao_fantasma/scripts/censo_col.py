# Censo: MeshCollider cuja malha é DIFERENTE da malha visual do mesmo objeto; e colisores sem visual no objeto.
import sys, os, base; base.carregar(sys.argv[1]); from base import *
import collections
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
dif = []; semvis = collections.Counter(); semvis_ex = collections.defaultdict(list)
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or not ativo_hier(tid) or c["en"] == "0" or c["trig"] == "1": continue
    mf = MF.get(gid); mr = MR.get(gid)
    if c["cls"] == "64":
        cm = c.get("mesh")
        if mf and cm and cm != mf and cm[1]:
            dif.append((caminho(tid), nome_malha(mf), nome_malha(cm), mr))
    if not mf or mr != "1":
        nome = GO[gid]["nome"]; k = (c["cls"], nome.rstrip("0123456789_. "))
        semvis[k] += 1
        if len(semvis_ex[k]) < 3: semvis_ex[k].append((caminho(tid), mundo(tid)[0], nome_malha(c.get("mesh")) if c["cls"]=="64" else c.get("size")))
print("== MeshCollider com malha diferente da visual:", len(dif))
def mt(p):
    p = p.split("#")[0]; f = A + p
    return os.path.getmtime(f) if os.path.exists(f) else 0
import time
velhos = []
for cam, v, cm, mr in dif:
    tv, tc = mt(v), mt(cm)
    if tv > tc + 60: velhos.append((tv - tc, cam, v, cm, time.strftime("%d/%m %H:%M", time.localtime(tv)), time.strftime("%d/%m %H:%M", time.localtime(tc))))
velhos.sort(reverse=True)
print("== visual MAIS NOVA que a colisão (colisão pode estar velha):", len(velhos))
for d, cam, v, cm, a, b in velhos: print("  visual %s | colisão %s | %s\n     V=%s\n     C=%s" % (a, b, cam, v, cm))
print("== colisores ativos SEM visual no próprio objeto (classe, nome):", sum(semvis.values()))
for k, n in semvis.most_common(60): print("  %5d %s %s  ex: %s" % (n, k[0], k[1], semvis_ex[k][:2]))

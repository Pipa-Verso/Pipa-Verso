# Item 9 — SÓ LEITURA: para as faixas mais tortas, que sinais (_sinais do malha.json: R-1 PARE, semáforo) há a < 25 m.
import json, math
m = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\malha.json", encoding="utf-8"))
S = m["_sinais"]
rede = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\unity\trafego_rede.json", encoding="utf-8"))
alvos = {"J098": (531.0, 51.7), "J021": (-98.4, 65.9), "J104": (619.7, 129.5), "J058": (208.4, 406.9), "J059": (533.6, 406.9), "J103": (921.0, 130.1), "J014": (-177.9, 67.6)}
for k, p in alvos.items():
    j = rede["juncoes"][int(k[1:])]
    perto = [s["tipo"] for s in S if math.dist(s["pos"], p) < 25]
    print(k, p, "semaforo_na_rede=%s" % j["semaforo"], "pernas=%d" % len(j["pernas"]), "sinais<25m:", {t: perto.count(t) for t in set(perto)})

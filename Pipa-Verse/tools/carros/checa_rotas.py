import json, math
J = json.load(open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Trafego\rotas_laje_nova.json"))
for r in J["rotas"]:
    p = r["p"]; P = [(p[i], p[i+1], p[i+2]) for i in range(0, len(p), 3)]
    viradas = []
    for i in range(1, len(P) - 1):
        a = math.atan2(P[i][0]-P[i-1][0], P[i][2]-P[i-1][2]); b = math.atan2(P[i+1][0]-P[i][0], P[i+1][2]-P[i][2])
        viradas.append((math.degrees(abs((b - a + math.pi) % (2*math.pi) - math.pi)), i, P[i]))
    viradas.sort(reverse=True)
    print(r["nome"], "maiores viradas por metro:", [(round(v, 1), tuple(round(c, 1) for c in q)) for v, i, q in viradas[:4]], "vmin %.1f km/h" % (min(r["vmax"]) * 3.6))

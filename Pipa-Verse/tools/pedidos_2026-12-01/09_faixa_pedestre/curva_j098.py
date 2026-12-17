# Item 9 — SÓ LEITURA: por que a perna J098 (Arena_Anel) sai 38,8° torta — direção da rua no nó x no lugar da faixa.
import json, math
from shapely.geometry import LineString, Point
r = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\unity\trafego_rede.json", encoding="utf-8"))
for jn in (98, 21, 104, 14):
    j = r["juncoes"][jn]; p = Point(j["p"])
    for pe in j["pernas"]:
        v = r["vias"][pe["via"]]; ln = LineString(v["pts"]); u = pe["u"]; t = ln.project(p)
        def tang(tt):
            a = ln.interpolate(max(0, tt - 1)); b = ln.interpolate(min(ln.length, tt + 1)); L = math.hypot(b.x - a.x, b.y - a.y) or 1
            return ((b.x - a.x) / L, (b.y - a.y) / L)
        sg = 1 if (ln.interpolate(min(ln.length, t + 8)).x - p.x) * u[0] + (ln.interpolate(min(ln.length, t + 8)).y - p.y) * u[1] > 0 else -1
        st = j["raio"] + 3.0
        t0, t1 = tang(t), tang(t + sg * st)
        ang = lambda a: math.degrees(math.acos(min(1, abs(a[0] * u[0] + a[1] * u[1]))))
        print("J%03d %-26s eixo a %.2f m do nó | u x rua no nó %.1f° | u x rua no lugar da faixa (%.1f m) %.1f° | curva entre os dois %.1f°"
              % (jn, v["nome"], ln.distance(p), ang(t0), st, ang(t1), math.degrees(math.acos(min(1, abs(t0[0] * t1[0] + t0[1] * t1[1]))))))

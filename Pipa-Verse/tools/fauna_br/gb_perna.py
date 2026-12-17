import bpy
g = bpy.data.objects["Gamba"]; vs = [v.co for v in g.data.vertices]
for X0 in (0.035, 0.045):
    print("== |x| >", X0)
    for z0 in [i / 100 for i in range(0, 15)]:
        lin = []
        for nome, (ya, yb) in (("F", (-0.16, -0.02)), ("T", (-0.01, 0.16))):
            f = [v for v in vs if z0 <= v.z < z0 + 0.01 and ya < v.y < yb and v.x > X0]
            if f: lin.append(f"{nome} y {min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f} meio {sum(v.y for v in f)/len(f):+.3f} n{len(f)}")
        print(f"z{z0:.2f} " + " | ".join(lin))
B = bpy.data.objects["Gamba_rig"].data.bones
for n in ("braco.E", "antebraco.E", "mao.E", "coxa.E", "perna.E", "canela.E", "dedost.E"): print(n, tuple(round(x,3) for x in B[n].head_local), "->", tuple(round(x,3) for x in B[n].tail_local))

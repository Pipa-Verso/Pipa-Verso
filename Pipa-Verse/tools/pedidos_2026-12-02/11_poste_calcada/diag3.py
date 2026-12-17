exec(open("plano11.py",encoding="utf-8").read().split("# ---------------- 1)")[0])
for x,z in [(731.7,127.6),(776.7,127.6),(278.4+1,130),(415.2,389.6)]:
    q=Point(x,z).buffer(0.8)
    print((x,z),[ (n,c,round(t,1), [round(v,1) for v in p.bounds]) for p,t,n,c in PEC if p.intersects(q)][:4])
for c in ["ReeloCityBairros/Bairro_Arena/Mobiliario/Poste_19","ReeloCityBairros/Bairro_Arena/Mobiliario/Poste_30"]:
    d=T[c]; q=Point(d["x"],d["z"]); pg=nearest_points(q,ASF_B)[1]; print(c, round(d["x"],1),round(d["z"],1),"guia",round(pg.x,1),round(pg.y,1))
    q=Point(pg.x+(d["x"]-pg.x)/5.5*0.8, pg.y+(d["z"]-pg.y)/5.5*0.8).buffer(0.8)
    print([ (n,c2,round(t,1), [round(v,1) for v in p.bounds]) for p,t,n,c2 in PEC if p.intersects(q)][:4])

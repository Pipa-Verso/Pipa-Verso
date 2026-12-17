# Corpo da pose candidata (p18) fixo; varre a dobra das traseiras e mede deformação (arestas) + quanto a perna sai do contorno do corpo.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\p18.py", encoding="utf-8").read().split("# traseiras escondidas?")[0])
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
hz0 = hz
corpo_ids = [v.index for v in g.data.vertices if _dom(v) in ("pelve", "lombar")]; perna_ids = [v.index for v in g.data.vertices if _dom(v).startswith(("coxa", "perna", "canela", "dedost"))]
def avaliar():
    d = distorcao(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    cx0 = min(me.vertices[i].co.x for i in corpo_ids); cx1 = max(me.vertices[i].co.x for i in corpo_ids); cy1 = max(me.vertices[i].co.y for i in corpo_ids)
    fora = sum(1 for i in perna_ids if me.vertices[i].co.x < cx0 - 0.008 or me.vertices[i].co.x > cx1 + 0.008 or me.vertices[i].co.y > cy1 + 0.005)
    zmin = min(me.vertices[i].co.z for i in perna_ids); g.evaluated_get(dg).to_mesh_clear()
    return d, fora, zmin
res = []
for ft in (0.04, 0.06, 0.08, 0.10):
    for fo in (-0.01, 0.0, 0.015, 0.03):
        for jf in (0.0, 0.2, 0.45):
            for hzz in (hz0, hz0 + 0.01):
                globals().update(FRENTE_T=ft, FORA_T=fo, JOELHO_FORA=jf); corpo_v3(hzz, hy); frente_deitada(); tras_dobrada()
                d, fora, zmin = avaliar(); custo = d["esmagadas<0.6"] + d["esticadas>1.5"] + 0.3 * fora + (500 if zmin < -0.003 else 0)
                res.append((custo, ft, fo, jf, round(hzz, 3), d["esmagadas<0.6"], d["esticadas>1.5"], d["max"], fora, round(zmin * 1000, 1)))
res.sort()
for r in res[:8]: print("custo %.0f | frente %.2f fora %.3f joelho %.2f quadril %.3f | esmagadas %d esticadas %d máx %.2f | fora do corpo %d | perna mín %.1f mm" % r)
g["melhor_traseira"] = list(res[0][1:5])

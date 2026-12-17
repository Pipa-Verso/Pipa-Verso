import shutil
D = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/"
p = D + "reacao.py"; shutil.copy(p, D + "reacao_lote3_v7.py")
s = open(p, encoding="utf-8").read()
def R(a, b):
    global s
    assert s.count(a) == 1, (s.count(a), a[:90]); s = s.replace(a, b)
# canal 'palma': direção da palma (frente, fora, cima) rel. ao ombro girando com os ombros — evita meia-volta no antebraço
R('''        palma = (Quaternion(U, math.radians(spline(C["gs"], fr))) @ (-fora_de(l))) if s["rel"] == "giro" and s.get("palma_gira") else None''',
  '''        palma = (Quaternion(U, math.radians(spline(C["gs"], fr))) @ (-fora_de(l))) if s["rel"] == "giro" and s.get("palma_gira") else None
        if "palma" in s:
            pv = spline(s["palma"], fr); Rg = Quaternion(U, math.radians(spline(C["gs"], fr)))
            palma = (Rg @ (F * pv.x + fora_de(l) * pv.y + U * pv.z)).normalized()''')
# arremessar: palma do braço D (dentro na guarda -> frente armado -> baixo no fim); ponta do pé de trás desce no balanço
R('''    BRACOS = {"Right": dict(rel="giro", w=[(0, 0.0), (1, 1.0), (41, 1.0), (42, 0.0)],
                            traj=[(0, GR), (8, VV(0.06, 0.22, 0.06))''',
  '''    BRACOS = {"Right": dict(rel="giro", w=[(0, 0.0), (1, 1.0), (41, 1.0), (42, 0.0)],
                            palma=[(0, VV(0.0, -1.0, 0.0)), (8, VV(0.6, -0.4, 0.3)), (18, VV(1.0, 0.0, 0.2)), (24, VV(1.0, 0.0, -0.2)), (29, VV(0.2, -0.6, -0.8)), (36, VV(0.0, -0.8, -0.3)), (42, VV(0.0, -1.0, 0.0))],
                            traj=[(0, GR), (8, VV(0.06, 0.22, 0.06))''')
R('''zb=[(27, 32, 0.04)]),   # pé de trás acompanha cedo''', '''zb=[(27, 32, 0.04)], pb=[(26, 33, 14.0)]),   # pé de trás acompanha cedo''')
open(p, "w", encoding="utf-8").write(s); print("ok")

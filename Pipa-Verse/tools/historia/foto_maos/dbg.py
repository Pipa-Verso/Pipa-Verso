AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read())
x = [0.045, -0.02, -0.01, 0.0, 30.0]
Mp = pose(0, x); Xk, Yk, Zk = eixos(Mp)
E = Mp @ Vector((W / 2, PEGA_Y * H, 0))
print("E", E, "Xk", Xk, "Zk", Zk)
print("mao", P("RightHand"), "dist mao-E %.3f" % (P("RightHand") - E).length)
for n in ("RightHandThumb3", "RightHandIndex3", "RightHandIndex1"):
    print(n, ponta(n), "dist E %.3f" % (ponta(n) - E).length)
print("ombro", P("RightArm"), "alcance", (P("RightArm") - E).length, "braço", (P("RightArm") - P("RightForeArm")).length + (P("RightForeArm") - P("RightHand")).length)
print([b.name for b in G.pose.bones if "RightHand" in b.name][:30])

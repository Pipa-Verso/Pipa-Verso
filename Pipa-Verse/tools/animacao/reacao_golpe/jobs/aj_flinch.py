# flinch v2: torção do antebraço nos ossos ForeArmTwist (mesma conta da base_luta aprovada) + mãos sobem numa curva só (sem tremor)
p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/flinch.py"
s = open(p, encoding="utf-8").read()

a = "    PROT = [(0, 0.0), (3, 0.15), (6, 0.7), (9, 1.0), (13, 1.0), (21, 0.15), (25, 0.0), (26, 0.0)]  # mãos protegem o rosto"
assert s.count(a) == 1
s = s.replace(a, "    PROT = [(0, 0.0), (9, 1.0), (13, 1.0), (25, 0.0), (26, 0.0)]  # mãos protegem o rosto (v2: um trecho só por fase; v1 tremia)")

a = '        info[l + "M"] = round((penetracao(l) - FOLGA) * -100, 1)'
assert s.count(a) == 1
s = s.replace(a, '''        # 16/10 (lei: torção <= 36° por junta): o giro da mão vai para os ossos de torção do antebraço (1/4, 1/2, 3/4), como na base_luta
        r0 = G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized()
        Rf_ = Wm(l + "ForeArm").to_3x3().normalized(); qd = (r0.inverted() @ Rf_.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(qd.y, qd.w)
        if tw > math.pi: tw -= 2 * math.pi
        if tw < -math.pi: tw += 2 * math.pi
        eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        for k, f_ in ((1, 0.25), (2, 0.5), (3, 0.75)):
            b_ = f"{l}ForeArmTwist{k}Bind"
            if b_ in G.pose.bones: G.pose.bones[b_].matrix_basis.identity(); upd(); rotW(b_, Quaternion(eixo_a, tw * f_))
        upd()
''' + a)

a = '        if pb.name.endswith("Bind"): continue'
assert s.count(a) == 1
s = s.replace(a, '        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue   # (torção do antebraço é animada)')
open(p, "w", encoding="utf-8").write(s)
print("ok")

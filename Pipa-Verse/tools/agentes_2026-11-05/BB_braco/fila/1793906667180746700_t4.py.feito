exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/hold_lib.py", encoding="utf-8").read())
pb = G.pose.bones
for n in ("RightHand", "RightHandIndex1", "RightHandIndex3", "RightHandThumb1", "RightHandThumb3", "RightForeArmTwist1Bind", "RightHandIndex1Bind"):
    b = pb.get(n); print(n, b is not None, b.rotation_mode if b else "", b.parent.name if b and b.parent else "")
print([b.name for b in pb if b.name.startswith("RightHand")][:40])
print(sorted(set(DONO))[:80])

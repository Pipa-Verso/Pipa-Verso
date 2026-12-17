exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
hy = QC.y
for hz in (0.06, 0.08, 0.12):
    o = corpo_v3(hz, hy); globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012
    qc = (arm.pose.bones["coxa.E"].head + arm.pose.bones["coxa.D"].head) / 2; globals()["PASSO_T"] = REST["dedost.E"].translation.y - (qc.y - 0.02)
    info = pernas(1.0); pescoco_cabeca()
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
    for i in CORPO_IDX:
        z = me.vertices[i].co.z; n = _dom(g.data.vertices[i]); pior[n] = min(pior.get(n, 9), z)
    g.evaluated_get(dg).to_mesh_clear()
    print(f"hz {hz}: quadril real z {qc.z:.3f} | ombro z {o.z:.3f} | mais baixos por grupo (mm):", {k: round(v * 1000) for k, v in sorted(pior.items(), key=lambda kv: kv[1])[:6]})

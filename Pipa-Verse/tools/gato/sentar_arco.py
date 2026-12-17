# Testa arcos de coluna (pelve/lombar íngremes, tórax quase horizontal) com o quadril pela malha e o ombro conferido.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
A_PESC = 72
COMBOS = globals().get("COMBOS", [(80, 55, 10), (75, 50, 20), (85, 62, 0)])
for (ap, al, at) in COMBOS:
    globals().update(A_PELVE=ap, A_LOMBAR=al, A_TORAX=at)
    hy = QC.y; hz = 0.05
    for volta in range(10):
        o = corpo_v3(hz, hy)
        globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012
        for pt in [i / 100 for i in range(12, -8, -1)]:
            globals()["PASSO_T"] = pt; info = pernas(1.0)
            if min(info["TE"], info["TD"]) >= 0.05: break
        pescoco_cabeca(); z = malha_min(CORPO_IDX); dz = -(z - 0.002) * 0.9; hz += dz
        if abs(dz) < 0.0004: break
    o = corpo_v3(hz, hy); info = pernas(1.0); pescoco_cabeca(); cabeca_e_rabo(1.0)
    P = arm.pose.bones
    print(f"{ap}/{al}/{at}: quadril z {hz:.3f} | ombro z {o.z:.3f} | ombro→punho {info['FE']:.3f} (máx 0.157) | patas {(P['dedost.E'].head - P['dedosf.E'].head).y:.3f} m | cernelha z {P['torax'].tail.z:.3f}")
    from mathutils import Vector as V
    OVERLAYS = False; SHADING = 'MATERIAL'
    COL="Gato"; VISTA="lado"; NOME=f"arco_{ap}_{al}_{at}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.25, 0.0)), V((0.1, 0.2, 0.42)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())

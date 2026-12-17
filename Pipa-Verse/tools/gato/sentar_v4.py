# Pose sentada v4: ângulos da coluna fixos (tórax íngreme, lombar curvando, pelve deitada); altura do quadril pela altura do ombro (0,195).
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
COMBOS = globals().get("COMBOS", [(15, 40, 70), (25, 45, 72), (35, 50, 75)])
fotos = []
for (ap, al, at) in COMBOS:
    A_PELVE, A_LOMBAR, A_TORAX = ap, al, at
    globals().update(A_PELVE=ap, A_LOMBAR=al, A_TORAX=at)
    hy = QC.y; lo, hi = -0.2, 0.4
    for _ in range(20):
        mid = (lo + hi) / 2
        if corpo_v3(mid, hy).z > 0.195: hi = mid
        else: lo = mid
    hz = (lo + hi) / 2; o = corpo_v3(hz, hy)
    globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012
    qc = (arm.pose.bones["coxa.E"].head + arm.pose.bones["coxa.D"].head) / 2
    globals()["PASSO_T"] = REST["dedost.E"].translation.y - (qc.y - 0.02)
    info = pernas(1.0); pescoco_cabeca(); cabeca_e_rabo(1.0)
    P = arm.pose.bones
    print(f"{ap}/{al}/{at}: quadril z {qc.z:.3f} | corpo mais baixo {malha_min(CORPO_IDX)*1000:.0f} mm | patas frente→trás {(P['dedost.E'].head - P['dedosf.E'].head).y:.3f} m | ombro→punho {info['FE']:.3f} | quadril→jarrete {info['TE']:.3f}")
    from mathutils import Vector as V
    OVERLAYS = False; SHADING = 'MATERIAL'
    COL="Gato"; VISTA="lado"; NOME=f"s4_{ap}_{al}_{at}"; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, -0.05)), V((0.12, 0.3, 0.42)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read()); fotos.append(NOME)
g["s4_fotos"] = fotos

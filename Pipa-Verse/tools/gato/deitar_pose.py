# Pose "esfinge": barriga no chão, cotovelos no chão, antebraços e patas da frente deitados para a frente,
# traseiras dobradas sob o corpo (canela deitada), tórax levemente erguido, pescoço a ~45°, cabeça nivelada.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3_APROVADA_fonte.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
A_PELVE, A_LOMBAR, A_TORAX, A_PESC = globals().get("ANGS_D", (30, 10, -10, 42))   # pose aprovada 08/10
INCL_D = [0.15]; SOBE_F = [0.0]
E_H = 0.0205                     # altura do osso no cotovelo/antebraço apoiado (pele ~1,5 cm)
globals()["CURVA_RABO"] = 22
def frente_deitada():
    P = arm.pose.bones; info = {}
    for l in "ED":
        ombro = P[f"escapula.{l}"].tail.copy(); a = COMP[f"braco.{l}"]; b = COMP[f"antebraco.{l}"]
        dz = ombro.z - E_H
        if dz > a: info["F" + l] = dz - a; dz = a          # não alcança o chão (falta)
        else: info["F" + l] = 0.0
        cot = Vector((ombro.x, ombro.y + math.sqrt(max(0, a * a - dz * dz)) * globals().get('COTOVELO_ATRAS', 0.95), E_H)); cot = ombro + (cot - ombro).normalized() * a
        pun = cot + Vector((0, -b * globals().get('ANTEBRACO_FRENTE', 0.75), 0)); pun.z = E_H + 0.004 + SOBE_F[0]
        dmc = Vector((0, -1, -0.25)).normalized(); bola = pun + dmc * COMP[f"mao.{l}"]
        for nm, h, t_ in ((f"braco.{l}", ombro, cot), (f"antebraco.{l}", cot, pun), (f"mao.{l}", pun, bola)):
            P[nm].matrix = apontar(nm, h, t_); bpy.context.view_layer.update()
        P[f"dedosf.{l}"].matrix = apontar(f"dedosf.{l}", bola, bola + Vector((0, -1, -0.05))); bpy.context.view_layer.update()
    return info
def tras_dobrada():
    P = arm.pose.bones; info = {}
    for l in "ED":
        quad = P[f"coxa.{l}"].head.copy(); s_ = 1 if l == "E" else -1
        bolaT = Vector((quad.x + globals().get("FORA_T", 0.0) * s_, quad.y - globals().get("FRENTE_T", 0.11), 0.016))   # pata de trás à frente do quadril, ao lado da barriga
        dmt = Vector((0, -1, -INCL_D[0])).normalized(); jar = bolaT - dmt * COMP[f"canela.{l}"]
        dn = (jar - quad).normalized(); h1 = Vector((0, -dn.z, dn.y)); h1 = h1 if (-h1.y - h1.z) >= 0 else -h1   # perpendicular no plano do corpo, para frente/baixo
        joe, dq = dois_ossos(quad, jar, COMP[f"coxa.{l}"], COMP[f"perna.{l}"], (h1 + Vector((globals().get('JOELHO_FORA', 0.15) * s_, 0, 0))).normalized()); info["T" + l] = dq
        for nm, h, t_ in ((f"coxa.{l}", quad, joe), (f"perna.{l}", joe, jar), (f"canela.{l}", jar, bolaT)):
            P[nm].matrix = apontar(nm, h, t_); bpy.context.view_layer.update()
        Md = REST[f"dedost.{l}"].copy(); Md.translation = bolaT; P[f"dedost.{l}"].matrix = Md; bpy.context.view_layer.update()
    return info
BARRIGA = [v.index for v in g.data.vertices if _dom(v) in ("pelve", "lombar", "torax", "escapula.E", "escapula.D", "braco.E", "braco.D", "coxa.E", "coxa.D", "perna.E", "perna.D", "pescoco")]
hy = QC.y; hz = 0.10
for volta in range(14):
    corpo_v3(hz, hy); fi = frente_deitada(); ti = tras_dobrada(); pescoco_cabeca()
    z = malha_min(BARRIGA); dzz = -(z - 0.002) * 0.9; hz += dzz
    if "HZ_FIXO" in globals(): hz = max(HZ_FIXO, hz)   # gato apoiado nas pernas dobradas: altura mínima do quadril
    if abs(dzz) < 0.0003 and ("HZ_FIXO" not in globals() or hz >= HZ_FIXO): break
CAN = [v.index for v in g.data.vertices if _dom(v).startswith(("canela", "dedost"))]; DF = [v.index for v in g.data.vertices if _dom(v).startswith(("dedosf", "mao"))]
for it in range(14):   # canela e pata da frente pela malha: 1 mm acima do chão
    corpo_v3(hz, hy); frente_deitada(); tras_dobrada()
    zc = malha_min(CAN); zf = malha_min(DF)
    INCL_D[0] = max(0.0, INCL_D[0] + (0.001 - zc) * 12); SOBE_F[0] = max(0.0, SOBE_F[0] + (0.001 - zf) * 0.9)
    if abs(zc - 0.001) < 0.0005 and abs(zf - 0.001) < 0.0005: break
print("canela incl", round(INCL_D[0], 3), "| pata da frente sobe", round(SOBE_F[0] * 1000, 1), "mm")
for volta in range(14):   # altura de novo, já com as patas ajustadas
    corpo_v3(hz, hy); frente_deitada(); tras_dobrada(); pescoco_cabeca()
    z = malha_min(BARRIGA); dzz = -(z - 0.002) * 0.9; hz += dzz
    if "HZ_FIXO" in globals(): hz = max(HZ_FIXO, hz)   # gato apoiado nas pernas dobradas: altura mínima do quadril
    if abs(dzz) < 0.0003 and ("HZ_FIXO" not in globals() or hz >= HZ_FIXO): break
corpo_v3(hz, hy); fi = frente_deitada(); ti = tras_dobrada(); pescoco_cabeca(); cabeca_e_rabo(1.0); m = ajustar_rabo(1.0, voltas=6); pescoco_cabeca()
P = arm.pose.bones
print(f"coluna {A_PELVE}/{A_LOMBAR}/{A_TORAX}° pescoço {A_PESC}° | quadril z {hz:.3f} | ombro z {P['escapula.E'].tail.z:.3f} | falta p/ cotovelo no chão {fi} | quadril→jarrete {ti}")
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
for v in g.data.vertices:
    zz = me.vertices[v.index].co.z
    if zz < 0.003: n = _dom(v); pior[n] = min(pior.get(n, 1), zz)
g.evaluated_get(dg).to_mesh_clear(); print("encostando/abaixo (mm):", {k: round(x * 1000, 1) for k, x in sorted(pior.items(), key=lambda kv: kv[1])})
g["deitado"] = [A_PELVE, A_LOMBAR, A_TORAX, A_PESC, hy, hz, INCL_D[0], SOBE_F[0]]; g["raios_rabo_d"] = [RAIOS[j] for j in range(1, 7)]
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("lado", "rosto34", "tres4", "cima"):
    COL="Gato"; VISTA=vv; NOME=f"deitado_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.3, 0.30)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
# patas de trás: abertura medida (x das patas e joelhos) e nada entrando na barriga
P = arm.pose.bones
print("traseiras: pata x", {l: round(P[f"dedost.{l}"].head.x, 3) for l in "ED"}, "| joelho x", {l: round(P[f"perna.{l}"].head.x, 3) for l in "ED"}, "| quadril x", {l: round(P[f"coxa.{l}"].head.x, 3) for l in "ED"})
bpy.ops.wm.save_mainfile()
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("rosto34", "cima", "tras", "lado"):
    COL="Gato"; VISTA=vv; NOME=f"deitado_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.3, 0.30)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())

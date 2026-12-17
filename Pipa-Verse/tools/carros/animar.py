# Animação calculada das rodas (05/10/2026). Para cada veículo:
#  - raiz "Veiculo_<nome>" (Empty no chão, centro do carro, frente +Y) com a carroceria; rodas dianteiras dentro de um
#    pivô de esterço ("Pivo_D?", gira em Z) e todas as rodas giram em X no próprio centro;
#  - trajeto do eixo traseiro: reta 18 m -> curva à esquerda 90° (raio Rc) -> reta 14 m;
#  - velocidade: acelera (a) até v, reduz antes da curva para v_curva = min(v, sqrt(a_lat * Rc)), retoma depois;
#  - esterço por Ackermann a partir da curvatura (entre-eixos L, bitola B): roda de dentro vira mais;
#  - giro de cada roda = distância que AQUELA roda percorreu (posição dela quadro a quadro) / raio dela.
import bpy, math, json
from mathutils import Vector, Matrix, Euler
FPS = 30
VEIC = {   # nome: (x da faixa, v km/h, raio da curva m)
    "Fusca": (0.0, 30.0, 9.0), "Chevette": (8.0, 30.0, 9.0), "Kia": (16.0, 30.0, 9.0), "Onibus": (26.0, 20.0, 14.0)}
A_LONG, A_FREIO, A_LAT = 1.8, 2.5, 2.2      # m/s²: aceleração, frenagem, lateral máxima na curva
sc = bpy.context.scene; sc.render.fps = FPS
bpy.context.preferences.edit.keyframe_new_interpolation_type = 'LINEAR'   # um quadro-chave por quadro, sem suavização extra

def trajeto(Rc, ret1=18.0, ret2=14.0, passo=0.05):
    """pontos (x, y, rumo, curvatura) do eixo traseiro; rumo 0 = +Y; curva à esquerda"""
    pts = []; s = 0.0
    while s <= ret1: pts.append((0.0, s, 0.0, 0.0)); s += passo
    arco = Rc * math.pi / 2; t = passo
    while t <= arco:
        a = t / Rc; pts.append((-Rc + Rc * math.cos(a), ret1 + Rc * math.sin(a), a, 1.0 / Rc)); t += passo
    t = passo
    while t <= ret2: pts.append((-Rc - t, ret1 + Rc, math.pi / 2, 0.0)); t += passo
    return pts, passo

def perfil(pts, passo, v):
    """velocidade em cada ponto: limites de curva + aceleração/frenagem (ida e volta), parte e para"""
    vm = [min(v, math.sqrt(A_LAT / k)) if k > 0 else v for (_, _, _, k) in pts]
    vm[0] = 0.0; vm[-1] = 0.0
    for i in range(1, len(vm)): vm[i] = min(vm[i], math.sqrt(vm[i - 1] ** 2 + 2 * A_LONG * passo))
    for i in range(len(vm) - 2, -1, -1): vm[i] = min(vm[i], math.sqrt(vm[i + 1] ** 2 + 2 * A_FREIO * passo))
    # tempo em cada ponto
    ts = [0.0]
    for i in range(1, len(vm)):
        vmed = max((vm[i] + vm[i - 1]) / 2, 0.05); ts.append(ts[-1] + passo / vmed)
    return vm, ts

relato = {}
fim_max = 0
SO = bpy.app.driver_namespace.get("so_veiculo")                       # refazer só um veículo (06/10: ônibus novo)
if SO:
    relato = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros\animacao.json")); fim_max = sc.frame_end
for nome, (xf, vkmh, Rc) in VEIC.items():
    if SO and nome != SO: continue
    col = bpy.data.collections[nome]
    for o in [o for o in col.objects if o.type == 'EMPTY']: bpy.data.objects.remove(o)
    rodas = {o.name.split("_")[-1]: o for o in col.objects if "_Roda_" in o.name}
    corpo = [o for o in col.objects if o.type == 'MESH' and "_Roda_" not in o.name]
    CENTROS = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros\rodas.json"))[nome]
    for o in list(rodas.values()) + corpo:
        o.animation_data_clear(); o.parent = None; o.matrix_parent_inverse = Matrix.Identity(4)
    for o in corpo: o.matrix_basis = Matrix.Identity(4)                  # a malha da carroceria já está em coordenadas de mundo
    for k, r in rodas.items():                                            # rodas voltam ao centro medido (rodas.json), sem giro
        r.rotation_mode = 'XYZ'; r.rotation_euler = (0, 0, 0); r.location = Vector(CENTROS["Roda_" + k]["centro"])
    bpy.context.view_layer.update()
    cs = [v.co for o in corpo for v in o.data.vertices]                   # carroceria em coordenadas de mundo (base identidade)
    cx = (min(c.x for c in cs) + max(c.x for c in cs)) / 2; cy = (min(c.y for c in cs) + max(c.y for c in cs)) / 2
    raiz = bpy.data.objects.new("Veiculo_" + nome, None); col.objects.link(raiz); raiz.empty_display_type = 'ARROWS'; raiz.location = (cx, cy, 0)
    bpy.context.view_layer.update()
    for o in corpo: o.parent = raiz; o.matrix_parent_inverse = raiz.matrix_world.inverted()
    pivos = {}
    for k, r in rodas.items():
        if k.startswith("D"):
            pv = bpy.data.objects.new(f"{nome}_Pivo_{k}", None); col.objects.link(pv); pv.empty_display_size = 0.3
            pv.parent = raiz; pv.location = r.location - raiz.location; pivos[k] = pv
            r.parent = pv; r.location = (0, 0, 0)
        else:
            r.parent = raiz; r.location = r.location - raiz.location
        r.rotation_mode = 'XYZ'; r.rotation_euler = (0, 0, 0)
    # geometria (local do carro, relativo à raiz)
    yD = sum(pivos[k].location.y for k in pivos) / len(pivos); yT = sum(rodas[k].location.y for k in rodas if k.startswith("T")) / 2
    loc_roda = {k: (pivos[k].location if k in pivos else rodas[k].location).copy() for k in rodas}
    L = yD - yT; B = abs(loc_roda["DD"].x - loc_roda["DE"].x)
    pts, passo = trajeto(Rc); vm, ts = perfil(pts, passo, vkmh / 3.6)
    nq = int(ts[-1] * FPS) + 1; fim_max = max(fim_max, nq + 15)
    j = 0; ang = {k: 0.0 for k in rodas}; ant = {}
    raiz.rotation_mode = 'XYZ'; dmax = 0.0
    for f in range(nq + 1):
        t = f / FPS
        while j < len(ts) - 2 and ts[j + 1] < t: j += 1
        u = min(1.0, max(0.0, (t - ts[j]) / max(ts[j + 1] - ts[j], 1e-6)))
        x = pts[j][0] + (pts[j + 1][0] - pts[j][0]) * u; y = pts[j][1] + (pts[j + 1][1] - pts[j][1]) * u
        rumo = pts[j][2] + (pts[j + 1][2] - pts[j][2]) * u; kap = pts[j][3] if u < 0.5 else pts[j + 1][3]
        Rz = Matrix.Rotation(rumo, 3, 'Z')
        traseiro = Vector((xf + x, y, 0))
        centro = traseiro - Rz @ Vector((0, yT, 0))            # raiz = eixo traseiro deslocado até o centro do carro
        raiz.location = centro; raiz.rotation_euler = (0, 0, rumo)
        raiz.keyframe_insert("location", frame=f + 1); raiz.keyframe_insert("rotation_euler", frame=f + 1)
        # esterço (Ackermann): curva à esquerda -> roda esquerda é a de dentro
        if kap > 0:
            Rr = 1.0 / kap
            dlt = {"DE": math.atan(L / (Rr - B / 2)), "DD": math.atan(L / (Rr + B / 2))}
        else: dlt = {"DE": 0.0, "DD": 0.0}
        for k, pv in pivos.items():
            pv.rotation_mode = 'XYZ'; pv.rotation_euler = (0, 0, dlt[k]); pv.keyframe_insert("rotation_euler", frame=f + 1)
            dmax = max(dmax, abs(dlt[k]))
        # giro: distância percorrida pelo centro de cada roda neste quadro / raio
        for k, r in rodas.items():
            pw = centro + Rz @ Vector((loc_roda[k].x, loc_roda[k].y, 0))
            if k in ant:
                d = (pw - ant[k]).length
                ang[k] -= d / r["raio"]                         # anda para +Y -> topo da roda vai para a frente -> giro negativo em X
            ant[k] = pw
            r.rotation_euler = (ang[k], 0, 0); r.keyframe_insert("rotation_euler", frame=f + 1)
    relato[nome] = {"entre_eixos": round(L, 3), "bitola": round(B, 3), "raio_roda": {k: round(r["raio"], 3) for k, r in rodas.items()},
                    "duracao_s": round(ts[-1], 2), "esterco_max_graus": round(math.degrees(dmax), 1),
                    "voltas_roda": {k: round(-ang[k] / (2 * math.pi), 2) for k in rodas}, "v_curva_kmh": round(min(vkmh / 3.6, math.sqrt(A_LAT * Rc)) * 3.6, 1)}
    print(nome, relato[nome])
sc.frame_start = 1; sc.frame_end = fim_max; sc.frame_set(1)
json.dump(relato, open(r"D:\Pipa Verse\Pipa-Verse\tools\carros\animacao.json", "w"), indent=1)
bpy.ops.wm.save_mainfile()

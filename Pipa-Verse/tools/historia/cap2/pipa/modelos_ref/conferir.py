# 28/10/2026: conferidor de todas as pipas: de frente (−Y), em cada ponto da vela (1,2 cm para dentro da borda), a 1ª coisa
# que o raio encontra tem que ser a vela (nenhuma vareta, linha, amarração na frente). O cabresto, as fitas e os laços passam por fora.
import bpy, json, numpy as np
from mathutils import Vector
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref"
ORDEM = [l for l in open(AQUI + "/ordem.txt", encoding="utf-8").read().split("\n") if l.strip()]
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
FORA = ("cabresto", "fita", "laco", "bolinha", "rabo", "biruta", "rabiola")
tot_f = 0
for n in globals().get('SO_C') or ORDEM:
    d = json.load(open(f"{AQUI}/forma/{n}.json", encoding="utf-8")); c = np.array(d["contorno"]); e = bpy.data.objects["Pipa_" + n].location
    x, z = c[:, 0], c[:, 1]; ok_ = ruim = 0; falhas = {}
    gx, gz = np.meshgrid(np.arange(x.min(), x.max(), 0.008), np.arange(z.min(), z.max(), 0.008)); gx, gz = gx.ravel(), gz.ravel()
    ins = np.zeros(gx.shape, bool); x2, z2 = np.roll(x, 1), np.roll(z, 1)
    for i in range(len(x)): ins ^= ((z[i] > gz) != (z2[i] > gz)) & (gx < (x2[i] - x[i]) * (gz - z[i]) / (z2[i] - z[i] + 1e-12) + x[i])
    gx, gz = gx[ins], gz[ins]
    dmin = np.full(gx.shape, 9.0)
    for k in range(0, len(x), 2): dmin = np.minimum(dmin, np.hypot(gx - x[k], gz - z[k]))
    for px, pz in zip(gx[dmin > 0.012], gz[dmin > 0.012]):
        if True:
            o_ = Vector((e.x + px, -1.0, e.z + pz)); hit = sc.ray_cast(dg, o_, Vector((0, 1, 0)))
            while hit[0] and any(k in hit[4].name for k in FORA): hit = sc.ray_cast(dg, hit[1] + Vector((0, 0.00002, 0)), Vector((0, 1, 0)))
            if not hit[0]: continue
            if "_vela" in hit[4].name: ok_ += 1
            else: ruim += 1; k = hit[4].name.replace(n + "_", ""); falhas[k] = falhas.get(k, 0) + 1
    tot_f += ruim
    print(f"{n}: {ok_ + ruim} raios, vela na frente em {ok_}" + (f"  FALHAS {falhas}" if falhas else ""))
print("TOTAL de raios com peça na frente da vela:", tot_f)

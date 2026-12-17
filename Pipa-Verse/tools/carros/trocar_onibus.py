# Troca o ônibus (06/10/2026): sai o Caio Apache, entra o Busscar Ecoss MB OF-1721 (coleção Onibus_novo, já em metros,
# frente +Y, motorista em -X). Centraliza no x = 26 (faixa do ônibus), chão em z = 0, e junta cada roda (pneu + aro + cubo;
# traseiras duplas) num objeto Onibus_Roda_<eixo><lado> com origem no centro do eixo, como nos outros veículos.
import bpy, json
from mathutils import Vector, Matrix
X_FAIXA = 26.0
velho = bpy.data.collections["Onibus"]
bpy.data.batch_remove(ids=list(velho.all_objects)); bpy.data.collections.remove(velho)
col = bpy.data.collections["Onibus_novo"]; col.name = "Onibus"
obs = [o for o in col.objects if o.type == 'MESH']
lixo = [o for o in obs if len(o.data.polygons) <= 1]                # Cubo.019 (1 face solta)
bpy.data.batch_remove(ids=lixo); obs = [o for o in col.objects if o.type == 'MESH']
corpo = [o for o in obs if o.name.startswith("Carroceria")]
cs = [v.co for o in corpo for v in o.data.vertices]
mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
zchao = min(v.co.z for o in obs if o.name.startswith(("RD", "RT")) for v in o.data.vertices)
T = Matrix.Translation(Vector((X_FAIXA - (mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -zchao)))
for o in obs: o.data.transform(T)
# rodas: RD1 = dianteira direita (+X), RD2 = dianteira esquerda, RT1 = traseira direita, RT2 = traseira esquerda
NOMES = {"RD1": "DD", "RD2": "DE", "RT1": "TD", "RT2": "TE"}
info = {}
for pref, k in NOMES.items():
    partes = [o for o in col.objects if o.name.startswith(pref + "_")]
    pneu = [o for o in partes if o.name.endswith("_0")][0]
    vs = [v.co for v in pneu.data.vertices]
    a = Vector([min(c[i] for c in vs) for i in range(3)]); b = Vector([max(c[i] for c in vs) for i in range(3)])
    c = (a + b) / 2; R = max(b.y - a.y, b.z - a.z) / 2
    for o in partes: o.data.transform(Matrix.Translation(-c))
    with bpy.context.temp_override(active_object=pneu, selected_editable_objects=partes):
        bpy.ops.object.join()
    pneu.name = f"Onibus_Roda_{k}"; pneu.data.name = pneu.name; pneu.location = c; pneu["raio"] = round(R, 4)
    info["Roda_" + k] = {"centro": list(c), "raio": R}
    print(pneu.name, "centro", tuple(round(v, 3) for v in c), "raio %.3f" % R, "faces", len(pneu.data.polygons))
p = r"D:\Pipa Verse\Pipa-Verse\tools\carros\rodas.json"
d = json.load(open(p)); d["Onibus"] = info; json.dump(d, open(p, "w"), indent=1)
obs = [o for o in col.objects if o.type == 'MESH']
print("ônibus novo:", len(obs), "malhas,", sum(len(o.data.polygons) for o in obs), "faces; comprimento %.2f largura %.2f" % (mx.y - mn.y, mx.x - mn.x))

# 05/10/2026 — leva para a união as correções da Laje Nova (rampa sem degrau, sinalização como pintura colada no
# asfalto, toldos/placas das lojas). Troca SÓ a malha (obj.data) dos 29 objetos listados em
# tools/laje_nova/troca_uniao.json; transformações, pais e nomes na união ficam iguais. Viewport em sólido.
import bpy, json
LN = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Laje_Nova.blend"
T = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova\troca_uniao.json"))
col = bpy.data.collections["Bairro_LajeNova"]
porbase = {}
for o in col.all_objects: porbase.setdefault(o.name.split(".")[0] if o.name.split(".")[-1].isdigit() else o.name, []).append(o)
alvos = {}
for n, info in T.items():
    c = porbase.get(n, [])
    if len(c) != 1: print("PROBLEMA", n, [o.name for o in c]); continue
    o = c[0]
    dif = max(abs(a - b) for ra, rb in zip(o.matrix_basis, info["basis"]) for a, b in zip(ra, rb))
    if dif > 1e-4: print("PROBLEMA transformação diferente", n, dif); continue
    alvos[n] = o
print("objetos achados:", len(alvos), "de", len(T))
if len(alvos) == len(T):
    mats_antes = set(bpy.data.materials)
    with bpy.data.libraries.load(LN, link=False) as (src, dst):
        dst.meshes = [T[n]["malha"] for n in alvos]
    novos_mats = [m for m in bpy.data.materials if m not in mats_antes]
    troca_mat = {}
    for m in novos_mats:
        base = m.name.rsplit(".", 1)[0] if m.name.rsplit(".", 1)[-1].isdigit() else m.name
        if base != m.name and bpy.data.materials.get(base): troca_mat[m] = bpy.data.materials[base]
    velhas = []
    for (n, o), me in zip(alvos.items(), dst.meshes):
        for i, m in enumerate(me.materials):
            if m in troca_mat: me.materials[i] = troca_mat[m]
        velhas.append(o.data); o.data = me
        print(f"{o.name}: {len(velhas[-1].polygons)} -> {len(me.polygons)} faces")
    lixo = [m for m in velhas if m.users == 0] + [m for m in troca_mat if m.users == 0]
    if lixo: bpy.data.batch_remove(ids=lixo)
    print("materiais reaproveitados:", len(troca_mat), "novos que ficaram:", [m.name for m in novos_mats if m not in troca_mat])

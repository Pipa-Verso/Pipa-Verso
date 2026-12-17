import bpy, os, re, json, collections
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City"
MAPAS = {"Arena": r"Arena Relo\Arena_Reelo.blend", "Centro": r"Centro\Centro_Reelo.blend", "LajeNova": r"Laje nova\Laje_Nova.blend",
         "Parque": r"Parque Solto\Parque_Solto.blend", "Praca": r"Praça do vento\Praca_do_Vento.blend", "Vila": r"Vila do Relo\Vila do Relo.blend"}
out = {}
for nome, rel in MAPAS.items():
    p = os.path.join(R, rel)
    with bpy.data.libraries.load(p, link=True) as (src, dst):
        dst.objects = list(src.objects); cols = list(src.collections); scenes = list(src.scenes)
    obs = [o for o in dst.objects if o]
    mn = Vector((1e9, 1e9, 1e9)); mx = -mn.copy(); nmesh = 0; tris = 0
    chao = []; conect = []
    for o in obs:
        if o.type == 'MESH' and o.data and len(o.data.vertices):
            nmesh += 1; tris += len(o.data.polygons)
            cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
            a = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); b = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
            if b.x - a.x > 5000 or b.y - a.y > 5000: continue
            mn = Vector(map(min, mn, a)); mx = Vector(map(max, mx, b))
            if (b.x - a.x) * (b.y - a.y) > 4000 and (b.z - a.z) < 3: chao.append((o.name, round(a.x), round(b.x), round(a.y), round(b.y), round(a.z, 2), round(b.z, 2)))
        if re.search(r"(?i)conect|entrada|borda|acesso|saida|saída|portal|spawn|inicio", o.name): conect.append((o.name, o.type, tuple(round(v, 1) for v in o.matrix_world.translation)))
    out[nome] = dict(arquivo=rel, objetos=len(obs), malhas=nmesh, faces=tris, min=[round(v, 1) for v in mn], max=[round(v, 1) for v in mx],
                     colecoes_raiz=[c for c in cols][:25], chao=sorted(chao, key=lambda c: -(c[2] - c[1]) * (c[4] - c[3]))[:6], conectores=conect[:20])
    print("==", nome, out[nome]["objetos"], "objetos", nmesh, "malhas", tris, "faces | min", out[nome]["min"], "max", out[nome]["max"])
    print("   chão:", out[nome]["chao"][:4]); print("   conectores:", out[nome]["conectores"][:12]); print("   coleções:", out[nome]["colecoes_raiz"][:20])
    lib = [l for l in bpy.data.libraries if os.path.normcase(bpy.path.abspath(l.filepath)) == os.path.normcase(p)]
    for l in lib: bpy.data.batch_remove(ids=[l])
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\uniao\medidas_mapas.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)

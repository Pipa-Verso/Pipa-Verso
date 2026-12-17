# [19/10/2026] Blender (fila_predios): limpeza PRÉDIO POR PRÉDIO (a versão com os 60 juntos ficou lenta demais: cada exclusão
# numa cena com dezenas de milhares de objetos). Para cada .glb: cena vazia → importa → apaga entorno (rua, calçada, faixa,
# praia, muro, chão, grama, carro, árvore, gente, céu/água) e o que fica fora do corpo do prédio → pé-centro na origem,
# metros (altura > 400 = cm → ×0,01) → exporta em cenarios/Casas/Predios/limpos/. Andamento em progresso.txt.
# 2ª passada (AJUSTE): SO = só estes; SEM_FORA = não apagar "fora do corpo" (131/73 perderam o prédio); EXTRA = entorno
# próprio do arquivo; MULT = escala contada pelos andares (~3 m/andar) nas fotos LIMPOS_*.jpg com o boneco de 1,80 m.
import bpy, os, re, json, glob, time
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios"
L = os.path.join(P, "limpos"); os.makedirs(L, exist_ok=True)
D = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro"
PROG = os.path.join(D, "progresso.txt"); OUT = os.path.join(D, "limpeza.json")
FORA = re.compile(r"road|footpath|praia|beach|^lines|street|\brua\b|calcad|calçad|sidewalk|asphalt|asfalto|grass|grama|gramado|ground|terrain|terreno|\bchao\b|chão|muro|fence|cerca|\bcar\b|carro|vehicle|tree|arvore|árvore|people|person|human|pessoa|\bsky|ocean|water|agua", re.I)

def zerar():
    bpy.data.batch_remove(list(bpy.data.objects))
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    bpy.ops.outliner.orphans_purge(do_recursive=True)

def caixa(objs):
    cs = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(c[k] for c in cs) for k in range(3)]), Vector([max(c[k] for c in cs) for k in range(3)])

AJ = globals().get("AJUSTE", {})
SO = AJ.get("SO"); SEM_FORA = set(AJ.get("SEM_FORA", [])); EXTRA = {k: re.compile(v, re.I) for k, v in AJ.get("EXTRA", {}).items()}
MULT = AJ.get("MULT", {})
rel = json.load(open(OUT, encoding="utf8")) if SO else {}
open(PROG, "w", encoding="utf8").write("")
arqs = sorted(glob.glob(os.path.join(P, "*.glb")))
for i, a in enumerate(arqs):
    nome = os.path.splitext(os.path.basename(a))[0]; t0 = time.time()
    if SO and nome not in SO: continue
    try:
        zerar()
        bpy.ops.import_scene.gltf(filepath=a)
        bpy.context.view_layer.update()
        malhas = [o for o in bpy.data.objects if o.type == "MESH"]
        lixo = [o for o in malhas if FORA.search(o.name + " " + " ".join(m.name for m in o.data.materials if m)) or (nome in EXTRA and EXTRA[nome].search(o.name + " " + " ".join(m.name for m in o.data.materials if m)))]
        malhas = [o for o in malhas if o not in lixo]
        info = [(o,) + caixa([o]) for o in malhas]
        hmax = max((mx.z - mn.z) for _, mn, mx in info)
        altas = [o for o, mn, mx in info if mx.z - mn.z >= 0.5 * hmax]
        cmn, cmx = caixa(altas); tam = cmx - cmn; area = max(tam.x * tam.y, 1e-6)
        for o, mn, mx in info:
            c = (mn + mx) / 2; d = mx - mn
            fora = c.x < cmn.x - tam.x * 0.1 or c.x > cmx.x + tam.x * 0.1 or c.y < cmn.y - tam.y * 0.1 or c.y > cmx.y + tam.y * 0.1
            chata = d.z < 0.02 * hmax and d.x * d.y > 1.5 * area
            if (fora and nome not in SEM_FORA) or chata: lixo.append(o)
        nomes_lixo = [o.name for o in lixo]
        bpy.data.batch_remove(lixo)
        bpy.context.view_layer.update()
        malhas = [o for o in bpy.data.objects if o.type == "MESH"]
        mn, mx = caixa(malhas); h = mx.z - mn.z
        esc = (0.01 if h > 400 else 1.0) * MULT.get(nome, 1.0)
        raiz = bpy.data.objects.new("PREDIO_" + nome[:50], None); bpy.context.scene.collection.objects.link(raiz)
        for o in [o for o in bpy.data.objects if o.parent is None and o is not raiz]:
            o.parent = raiz; o.matrix_parent_inverse.identity()
        raiz.location = Vector((-(mn.x + mx.x) / 2 * esc, -(mn.y + mx.y) / 2 * esc, -mn.z * esc))
        raiz.scale = (esc, esc, esc)
        bpy.context.view_layer.update()
        bpy.ops.export_scene.gltf(filepath=os.path.join(L, nome + ".glb"), export_format="GLB", use_selection=False)
        rel[nome] = {"escala": esc, "larg": round((mx.x - mn.x) * esc, 2), "prof": round((mx.y - mn.y) * esc, 2),
                     "alt": round(h * esc, 2), "removidas": len(nomes_lixo), "nomes_removidos": nomes_lixo[:12], "ficaram": len(malhas)}
        linha = f"{i + 1}/{len(arqs)} {nome}: {rel[nome]['larg']} x {rel[nome]['prof']} x {rel[nome]['alt']} m, tirei {len(nomes_lixo)}, {time.time() - t0:.0f}s"
    except Exception as e:
        rel[nome] = {"erro": repr(e)}; linha = f"{i + 1}/{len(arqs)} {nome}: ERRO {e!r}"
    open(PROG, "a", encoding="utf8").write(linha + "\n")
    json.dump(rel, open(OUT, "w", encoding="utf8"), ensure_ascii=False, indent=1)
open(PROG, "a", encoding="utf8").write("FIM\n")

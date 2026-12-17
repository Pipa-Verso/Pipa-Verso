# 17/10/2026 missão 2.2 "Mede direito": as pipas que o jogador pode construir, para o Eduardo aprovar no Blender.
# Linha de cima: os 3 formatos (clássica = a aprovada, comprida, raia) com vareta fina e grossa, completas e coloridas.
# À direita: a raia em cada etapa da construção na bancada (varetas cortadas, cruz amarrada, armação com linha, papel colado).
# Usa o gerar_pipa.py (mesmas funções da pipa aprovada); papel = textura neutra do formato × cor. Roda pela fila (bl.sh).
import bpy, math
from mathutils import Vector

PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
SAIDA = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipa_Formatos.blend"
CODIGO = open(PASTA + "/gerar_pipa.py", encoding="utf-8").read()

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for x in list(b):
        if x.users == 0: b.remove(x)

def tingido(g, formato, lado, cor):
    TEXP = g["TEXP"]; suf = "" if formato == "classica" else "_" + formato
    m = g["material"](f"Pipa_seda_{formato}_{lado}_" + "".join("%02x" % int(c * 255) for c in cor),
                      tex_cor=g["img"](f"{TEXP}/papel_neutro{suf}_cor.png"), tex_rug=g["img"](f"{TEXP}/papel_neutro{suf}_rug.png", False),
                      tex_normal=g["N_PAPEL"], forca_normal=0.6)
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; ent = bsdf.inputs["Base Color"]
    src = ent.links[0].from_socket
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs["Factor"].default_value = 1.0
    mix.inputs[7].default_value = (*(c ** 2.2 for c in cor), 1)          # cor em sRGB (igual às texturas) → linear
    nt.links.new(src, mix.inputs[6]); nt.links.new(mix.outputs[2], ent)
    return m

def fazer(prefixo, formato, vareta, etapa, cima, baixo, rab, desloc, semente):
    g = {"__name__": "__fila__", "bpy": bpy, "MODO": "exportar", "LOD": 0, "SEM_LIMPAR": True,
         "FORMATO": formato, "VARETA": vareta, "ETAPA": etapa}
    try: exec(compile(CODIGO, PASTA + "/gerar_pipa.py", "exec"), g)
    except SystemExit: pass
    g["papel"] = lambda _p: (tingido(g, formato, "cima", cima), tingido(g, formato, "baixo", baixo))
    col = g["pipa"](prefixo, None, None, rab, desloc, semente=semente)
    return g, col

VERM, AMAR, AZUL, BRANCO, VERDE, LARANJA, ROXO = (0.80, 0.07, 0.06), (0.97, 0.78, 0.08), (0.06, 0.25, 0.78), (0.95, 0.95, 0.93), (0.12, 0.58, 0.22), (0.95, 0.42, 0.05), (0.42, 0.12, 0.62)
PIPAS = [  # (nome, formato, vareta, cima, baixo, rabiola [sacolas 0 verm,1 amar,2 branca,3 azul,4 verde,5 preta])
    ("Classica_fina", "classica", "fina", VERM, AMAR, [0, 1, 2]),
    ("Classica_grossa", "classica", "grossa", AZUL, BRANCO, [3, 2]),
    ("Comprida_fina", "comprida", "fina", VERDE, AMAR, [4, 1]),
    ("Comprida_grossa", "comprida", "grossa", LARANJA, AZUL, [1, 3, 2]),
    ("Raia_fina", "raia", "fina", ROXO, BRANCO, [5, 2]),
    ("Raia_grossa", "raia", "grossa", VERM, AZUL, [0, 3, 2]),
]
GS = {}
for k, (nome, f, v, c, b, r) in enumerate(PIPAS):
    GS[nome] = fazer(nome, f, v, "completa", c, b, r, (-2.25 + 0.9 * k, 0, 1.9), k + 1)
    print(nome, "ok")
for k, et in enumerate(("varetas", "cruz", "armacao", "papel")):
    fazer("Raia_etapa_" + et, "raia", "fina", et, ROXO, BRANCO, [5, 2], (3.6 + 0.8 * k, 0, 1.9), 5)
    print("etapa", et, "ok")

# ------------------------------------------------------------------ conferidor: de frente, o papel tem que ser a 1ª coisa
# em todo ponto de dentro da pipa (nenhuma vareta, linha ou amarração na frente do papel); o cabresto passa por fora
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
def dentro(cantos, x, z):
    c = False; n = len(cantos)
    for i in range(n):
        a, b = cantos[i], cantos[(i + 1) % n]
        if (a.z > z) != (b.z > z) and x < (b.x - a.x) * (z - a.z) / (b.z - a.z + 1e-12) + a.x: c = not c
    return c
falhas = {}
for k, (nome, *_r) in enumerate(PIPAS):
    g = GS[nome][0]; dx = -2.25 + 0.9 * k; n_ok = n_tot = 0
    for ix in range(-140, 141):
        for iz in range(0, 381):
            x, z = ix * 0.002, iz * 0.002
            if not dentro(g["CANTOS"], x, z) or g["dist_borda"](Vector((x, 0, z))) < 0.012: continue
            ok, loc, nr, i, o, m = sc.ray_cast(dg, Vector((dx + x, -0.2, 1.9 + z)), Vector((0, 1, 0)))
            while ok and "cabresto" in o.name:
                ok, loc, nr, i, o, m = sc.ray_cast(dg, loc + Vector((0, 0.00002, 0)), Vector((0, 1, 0)))   # passo curto: não atravessa o papel (0,25 mm)
            if not ok: continue
            n_tot += 1
            if "_papel" in o.name: n_ok += 1
            else: falhas.setdefault(nome, {}).setdefault(o.name.split("_", 2)[2], 0); falhas[nome][o.name.split("_", 2)[2]] += 1
    print(f"conferidor {nome}: {n_tot} raios, papel na frente em {n_ok}")
print("FALHAS (peça na frente do papel):", falhas if falhas else "nenhuma")
tris = 0
for o in bpy.data.objects:
    if o.type == 'MESH':
        e = o.evaluated_get(dg); me = e.to_mesh(); tris += sum(len(p.vertices) - 2 for p in me.polygons); e.to_mesh_clear()
print("triângulos:", tris)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("salvo", SAIDA)

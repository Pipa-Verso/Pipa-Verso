# 11/11/2026 (agente 1B-pipas-remover): a encomenda rasgada da missão 2.1 na pipa de 3 VARETAS (raia), no lugar da clássica de
# 2 varetas (Eduardo: "remova as pipas simples de 2 varetas"). Mesmo gerador aprovado (tools/historia/cap2/pipa/gerar_pipa.py,
# FORMATO="raia"), mesmo rasgo em L, mesmas cores (verde e branca, rabiola verde/branca/preta), textura própria
# cenarios/pipa_realista/tex/papel_PipaC_rasgada_raia_cor.png (texturas_pipa.papel(..., rasgada=True, formato="raia")).
# Roda no Blender visível pela fila (bl.sh). Salva PARA APROVAR; NÃO exporta para o Unity.
import bpy, math, os
from mathutils import Vector
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
SAIDA = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista"
FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/fotos"
os.makedirs(FOTOS, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
CODIGO = open(PASTA + "/gerar_pipa.py", encoding="utf-8").read()
g = {"__name__": "__fila__", "bpy": bpy, "MODO": "exportar", "LOD": 0, "SEM_LIMPAR": True, "FORMATO": "raia", "VARETA": "fina"}
try: exec(compile(CODIGO, PASTA + "/gerar_pipa.py", "exec"), g)
except SystemExit: pass
col = g["pipa"]("PipaC_rasgada_raia", None, None, [4, 2, 5], (0, 0, 0), rasgada=True, semente=3)
bpy.context.view_layer.update()
# conferidor (o mesmo do gerador): de frente o papel tem de ser a 1ª coisa, fora o furo do rasgo e o cabresto
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
LARG, ALT, CRUZ = g["LARG"], g["ALT"], g["CRUZ"]
n_ok = n_tot = 0; falhas = {}; furo = 0
for ix in range(-130, 131):
    for iz in range(0, 321):
        x, z = ix * 0.002, iz * 0.002
        if abs(x) > LARG / 2 - 0.01 or z > ALT - 0.01: continue
        ok, loc, nr, i, o, m = sc.ray_cast(dg, Vector((x, -0.2, z)), Vector((0, 1, 0)))
        if not ok: continue
        if "cabresto" in o.name:
            ok, loc, nr, i, o, m = sc.ray_cast(dg, loc + Vector((0, 0.0005, 0)), Vector((0, 1, 0)))
            if not ok: continue
        n_tot += 1
        perto = math.hypot(x - 0.10, z - 0.25) < 0.1
        if "_papel" in o.name: n_ok += 1
        elif perto: n_ok += 1; furo += 1
        else: falhas[o.name] = falhas.get(o.name, 0) + 1
tris = 0
for o in col.objects:
    if o.type == 'MESH':
        e = o.evaluated_get(dg); me = e.to_mesh(); tris += sum(len(p.vertices) - 2 for p in me.polygons); e.to_mesh_clear()
print(f"conferidor raia rasgada: {n_tot} raios, papel na frente em {n_ok} (furo do rasgo mostra {furo}); FALHAS: {falhas or 'nenhuma'}")
print("triângulos:", tris, "objetos:", len(col.objects))
bpy.ops.wm.save_as_mainfile(filepath=SAIDA + "/Pipa_Raia_Rasgada_PARA_APROVAR_2026-11-11.blend")
print("salvo", SAIDA + "/Pipa_Raia_Rasgada_PARA_APROVAR_2026-11-11.blend")

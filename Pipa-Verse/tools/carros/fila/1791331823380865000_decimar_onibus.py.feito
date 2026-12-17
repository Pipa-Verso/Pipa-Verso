# Ônibus novo (Busscar) mais leve (06/10/2026, Eduardo: "diminui o ônibus"). Mesmo método do Kia aprovado:
#  • LOD0 (de perto): Decimate (colapso, mantém UV) só no que é exagerado — bancos (12 fileiras de ~7,6 mil tri),
#    balaústres (tubos com muitos lados), borrachas, rodas, painel; apaga moedas/notas de dentro do cofre (invisíveis).
#    Volante, pedais, alavanca, câmbio e banco do motorista ficam como estão (mãos e pés do motorista encostam neles).
#  • LOD1 (de longe): cópia "_LOD1" só da parte de FORA (carroceria, vidros, luzes, espelhos, limpadores, portas), a 30%;
#    o Unity troca pela distância (LODGroup do montar_veiculos.cs; as rodas ficam nos dois níveis).
import bpy
col = bpy.data.collections["Onibus"]
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def decimar(o, ratio):
    if ratio >= 0.999 or tri(o) < 400: return
    md = o.modifiers.new("dec", 'DECIMATE'); md.decimate_type = 'COLLAPSE'; md.ratio = ratio; md.use_collapse_triangulate = True
    with bpy.context.temp_override(object=o, active_object=o): bpy.ops.object.modifier_apply(modifier=md.name)
antes = sum(tri(o) for o in col.all_objects if o.type == 'MESH')
for o in [o for o in col.all_objects if o.name.endswith("_LOD1")]: bpy.data.objects.remove(o)
# moedas e notas dentro do cofre
lixo = [o for o in col.all_objects if o.type == 'MESH' and (o.name.split("_")[0] in ("1", "2", "5", "05", "10", "50") or o.name.startswith("Object.00"))]
print("apagados (cofre):", [o.name for o in lixo]); bpy.data.batch_remove(ids=lixo)
INTOCADOS = ("Volante_Mercedes", "Onibus_Pedal", "Onibus_Alavanca", "Onibus_Banco_Motorista", "cambio", "Onibus_Pivo")
REGRAS = [("bancos", 0.22), ("balaustres", 0.2), ("borrachas", 0.3), ("Onibus_Roda_T", 0.4), ("Onibus_Roda_D", 0.5),
          ("base-painel", 0.45), ("caixas", 0.4), ("botoes-base", 0.35), ("poltrona", 0.45), ("detalhe-interno", 0.4),
          ("retrovisor", 0.5), ("lanternas", 0.5), ("catraca", 0.4), ("validador", 0.35), ("chave-seta", 0.4), ("manete", 0.4),
          ("Carroceria", 0.6), ("Cubo.0", 0.5), ("painel-base", 0.5), ("caixa-dinheiro", 0.4)]
for o in [o for o in col.all_objects if o.type == 'MESH']:
    if o.name.startswith(INTOCADOS): continue
    for pref, r in REGRAS:
        if o.name.startswith(pref): decimar(o, r); break
lod0 = sum(tri(o) for o in col.all_objects if o.type == 'MESH')
# LOD1: só o de fora
FORA = ("Carroceria", "vidros", "lanternas", "retrovisor", "espelhos", "limpador", "porta", "fita_refletiva", "pino_frente",
        "Plano_0", "Cubo.006", "Cubo.009", "escotilha1e", "escotilha2e", "letreiro", "borrachas")
n1 = 0
for o in [o for o in col.all_objects if o.type == 'MESH' and o.name.startswith(FORA)]:
    c = o.copy(); c.data = o.data.copy(); c.name = o.name + "_LOD1"
    for cc in o.users_collection: cc.objects.link(c)
    c.parent = o.parent; c.matrix_parent_inverse = o.matrix_parent_inverse.copy(); decimar(c, 0.3); c.hide_set(True); n1 += tri(c)
rodas = sum(tri(o) for o in col.all_objects if "_Roda_" in o.name and not o.name.endswith("_LOD1"))
print(f"ônibus: {antes} tri -> de perto {lod0} tri; de longe {n1 + rodas} tri (fora {n1} + rodas {rodas})")
bpy.ops.wm.save_mainfile()

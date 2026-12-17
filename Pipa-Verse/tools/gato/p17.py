# Pose "pãozinho/esfinge" pelas fotos: traseiras escondidas sob o corpo, frente curta, pescoço baixo.
ANGS_D = (30, 10, -12, 42); HZ_FIXO = 0.078; globals()['COTOVELO_ATRAS'] = 0.95
globals().update(FORA_T=-0.012, FRENTE_T=0.075, JOELHO_FORA=0.05)
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\deitar_pose.py", encoding="utf-8").read()

src = src.replace("cot = Vector((ombro.x, ombro.y + math.sqrt(max(0, a * a - dz * dz)) * 0.35, E_H))", "cot = Vector((ombro.x, ombro.y + math.sqrt(max(0, a * a - dz * dz)) * globals().get('COTOVELO_ATRAS', 0.6), E_H))")
src = src.replace("        pun = cot + Vector((0, -b, 0)); pun.z = E_H + 0.004 + SOBE_F[0]", "        pun = cot + Vector((0, -b * globals().get('ANTEBRACO_FRENTE', 0.75), 0)); pun.z = E_H + 0.004 + SOBE_F[0]")
exec(src)
# traseiras escondidas? compara a largura das pernas de trás com a do corpo na mesma faixa, e a altura
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
pern = [me.vertices[v.index].co.copy() for v in g.data.vertices if _dom(v).startswith(("coxa", "perna", "canela", "dedost"))]
corpo = [me.vertices[v.index].co.copy() for v in g.data.vertices if _dom(v) in ("pelve", "lombar")]
g.evaluated_get(dg).to_mesh_clear()
print(f"pernas de trás: x {min(p.x for p in pern):.3f}..{max(p.x for p in pern):.3f} | corpo (pelve/lombar): x {min(p.x for p in corpo):.3f}..{max(p.x for p in corpo):.3f}")

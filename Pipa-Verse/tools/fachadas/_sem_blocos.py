# Pedido 07/10 ~21h: tirar os "blocos" (viga cinza sobre a porta de aço na Pipas/Wear e o bloco preto da sacada da Wear).
# A parede pintada passa a cobrir da vitrine (2,28 m) até a laje; a sacada vira guarda-corpo fino. Python comum.
import io

def ed(p, reps):
    s = io.open(p, encoding="utf-8").read()
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:60]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)

CTX_A = "    if _o.name.endswith((\"_PortaAco\", \"G124_Porta\")): _o.display_type = 'WIRE'"
CTX_B = ("    if _o.name.endswith((\"_PortaAco\", \"G124_Porta\", \"_Viga\", \"_Sacada\", \"_PlacaAntiga_SAI\")): _o.hide_set(True); _o.hide_render = True"
         "   # sai no Unity também")
ed("fachada_reelo_pipas.py", [
    ('caixa("Parede_Alta", 20.0, 30.0, 55.0, 55.025, 3.2, 5.6, "CeuParede", pai=pw)',
     'caixa("Parede_Alta", 20.0, 30.0, 55.0, 55.025, 2.28, 5.6, "CeuParede", pai=pw)      # cobre onde era a viga (sai no Unity)'),
    (CTX_A, CTX_B)])
ed("fachada_reelo_wear.py", [
    ('caixa("Parede_Alta", 9.0, 19.0, 55.0, 55.025, 3.2, 5.6, "AmareloParede", pai=pw)',
     'caixa("Parede_Alta", 9.0, 19.0, 55.0, 55.025, 2.28, 5.6, "AmareloParede", pai=pw)      # cobre onde era a viga (sai no Unity)'),
    (CTX_A, CTX_B + '''
# guarda-corpo fino na porta-sacada (no lugar do bloco preto da sacada, que sai no Unity)
gc = grupo("Guarda_Corpo_Sacada")
caixa("GC_Corrimao", 14.95, 16.39, 55.06, 55.12, 3.82, 3.86, "Turquesa", bevel=0.01, pai=gc)
caixa("GC_Base", 14.95, 16.39, 55.06, 55.12, 2.84, 2.88, "Turquesa", bevel=0.01, pai=gc)
for i in range(10):
    x = 14.97 + i * (1.4 / 9)
    caixa(f"GC_Barra_{i}", x - 0.012, x + 0.012, 55.075, 55.105, 2.88, 3.82, "Turquesa", pai=gc)''')])
ed("fachada_barbearia.py", [(CTX_A, CTX_B)])

# texturas: só a parede é áspera (reboco); placa, letras, molduras, marquise, toldo e portal = ACM brilhoso liso
p = "texturizar_fachadas.py"; s = io.open(p, encoding="utf-8").read()
a = "def tipo_de(o, m):\n    mn = m.name; on = o.name; anc = ancestrais(o)\n"
assert s.count(a) == 1
s = s.replace(a, a + '''    if any(k in mn for k in ("Vidro", "Luz", "Espelho")): return None
    parede = any(x.startswith(("Pintura_Parede", "Pintura_Laje")) for x in anc) or on.startswith(("Pilar_", "Rodape_", "Escorrido_", "Laje_", "Parede_", "Faixa_"))
    if parede: return "reboco"
    if any(x.startswith("SIGN_") for x in anc) or any(x.startswith(("Marquise", "Moldura_Porta", "Toldo_Listrado", "Guarda_Corpo")) for x in anc) or on.startswith("Portal_"):
        return "acm"
''')
a = "def variante(m, tipo):\n"
s = s.replace(a, '''def variante_acm(m):
    """ACM (chapa de alumínio composto pintada): cor lisa, verniz brilhante, sem ruído nenhum."""
    nome = f"{m.name}_acm"; v = bpy.data.materials.get(nome)
    if v is None: v = m.copy(); v.name = nome
    nt = v.node_tree
    for n in [n for n in nt.nodes if n.name.startswith("TX_")]: nt.nodes.remove(n)
    b = nt.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
    b.inputs["Roughness"].default_value = 0.16; b.inputs["Metallic"].default_value = 0.25
    try: b.inputs["Coat Weight"].default_value = 0.6; b.inputs["Coat Roughness"].default_value = 0.05
    except Exception: pass
    v["tipo_textura"] = "acm"; v["material_base"] = m.name
    return v

''' + a)
s = s.replace("            s.material = variante(base, t) if t else base",
              "            s.material = (variante_acm(base) if t == \"acm\" else variante(base, t)) if t else base")
s = s.replace("        t0 = next((t for t in tipos if t), None)", "        t0 = next((t for t in tipos if t and t != \"acm\"), None)")
io.open(p, "w", encoding="utf-8").write(s)
print("ok")

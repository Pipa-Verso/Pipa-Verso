# devolve as 6 animações do Chevette (e as das peças) da gravação de 15:29 (as que o Eduardo viu e aprovou)
import bpy
BK = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\motorista_genies_chevette_aprovado_2026-10-06.blend"
nomes = []
for base in ("dirigir", "frear", "pe_acel_freio", "marcha_1_2", "marcha_2_3", "marcha_3_4"):
    n = f"{base}_chevette"; nomes.append(n)
    for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca"): nomes.append(f"{k}_{n}")
antes = {n: bpy.data.actions.get(n) for n in nomes}
with bpy.data.libraries.load(BK, link=False) as (src, dst):
    dst.actions = [n for n in nomes if n in src.actions]
troca = 0
for novo in dst.actions:
    if novo is None: continue
    nome = novo.name.rsplit(".", 1)[0] if novo.name.rsplit(".", 1)[-1].isdigit() else novo.name
    velho = antes.get(nome)
    if velho and velho != novo:
        velho.user_remap(novo); bpy.data.actions.remove(velho)
    novo.name = nome; novo.use_fake_user = True; troca += 1
print("animações restauradas:", troca, "de", len(nomes))
bpy.ops.wm.save_mainfile()

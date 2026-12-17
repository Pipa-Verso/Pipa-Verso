import bpy, json
G = bpy.data.objects["Genies"]; print(G.matrix_world)
d = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\unity\out\segurar_bau_na_mao.json")); print(d["q"][:9])
e = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\segurar_bau_esc55_bau_na_mao.json")); print(e["quadros_bau"][0])
p = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\unity\out\pose_segurar_bau.json")); print(p["quadril"][:3])

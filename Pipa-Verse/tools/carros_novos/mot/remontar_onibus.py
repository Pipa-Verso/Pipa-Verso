import bpy
col = bpy.data.collections.get("Mot_Onibus")
if col:
    for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(col.children_recursive): bpy.data.collections.remove(c)
    bpy.data.collections.remove(col)
for a in [a for a in bpy.data.actions if a.name.endswith("_onibus") and a.users == 0]: pass
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
REF = "Onibus"; PES_REF = "Chevette"; TIRAR = ["sapata_abaixo"]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\montar_carro.py", encoding="utf-8").read())
# 16/10: almofada nova 6 cm mais baixa (coxas entravam nela); o quadril fica na altura de antes: 15,5 cm acima da almofada
import json
arq = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\carros_medidas.json"
t = json.load(open(arq, encoding="utf-8")); t["Onibus"]["quadril"] = [0.684, -4.558, 1.575]   # medido com a almofada inteira (15,5 cm acima dela; a almofada curta engana o raio)
# pés em repouso 3 cm acima: o assoalho da cabine (Object_23) sobe até 1,026 na frente do banco e o calcanhar entrava
for k in ("pe_dir", "pe_esq"): t["Onibus"][k]["calcanhar"][2] = round(t["Onibus"][k]["calcanhar"][2] + 0.03, 3)
t["Onibus"]["pe_esq"]["bola"][2] = round(t["Onibus"]["pe_esq"]["bola"][2] + 0.03, 3)
json.dump(t, open(arq, "w", encoding="utf-8"), indent=1, ensure_ascii=False); print("quadril", t["Onibus"]["quadril"])

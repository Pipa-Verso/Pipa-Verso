# quantos objetos da cena usam cada malha .asset (para nao mexer em malha compartilhada)
import json, mundo
from collections import Counter
it, _ = mundo.montar()
c = Counter(f"{i['arquivo']}|{i['mesh_fid']}" for i in it if i['arquivo'].endswith('.asset'))
json.dump(c, open("usos_malha.json", "w", encoding="utf-8"))
print(len(c))

# Lista os nós (nomes do Blender) dos .glb do Prólogo lendo só o pedaço JSON do arquivo. Uso: python nomes_glb.py
import json, struct, os
base = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\Prologo"
for nome in ("Quarto_Adulto.glb", "Quarto_Crianca.glb", "carretel_v3.glb"):
    with open(os.path.join(base, nome), "rb") as f:
        f.read(12)
        n, tipo = struct.unpack("<II", f.read(8))
        js = json.loads(f.read(n))
    nos = [x.get("name", "?") for x in js.get("nodes", [])]
    print(f"== {nome}: {len(nos)} nós, {len(js.get('meshes', []))} malhas, {len(js.get('images', []))} imagens")
    print(", ".join(nos))

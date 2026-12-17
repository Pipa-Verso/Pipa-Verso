# Indexa guid -> caminho de todos os .meta de PipaVerse-Unity63/Assets (só leitura).
import os, json, re
RAIZ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
saida = {}
rx = re.compile(rb"guid: ([0-9a-f]{32})")
for d, _, fs in os.walk(RAIZ):
    for f in fs:
        if f.endswith(".meta"):
            p = os.path.join(d, f)
            try:
                with open(p, "rb") as h:
                    m = rx.search(h.read(400))
                if m:
                    saida[m.group(1).decode()] = os.path.relpath(p[:-5], RAIZ).replace("\\", "/")
            except OSError:
                pass
json.dump(saida, open("guid_caminho.json", "w", encoding="utf-8"), ensure_ascii=False)
print(len(saida))

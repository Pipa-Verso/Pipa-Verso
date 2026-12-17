"""guid (Unity) → caminho do asset (Assets/...), lendo os .meta (só leitura). Saída: tools/godot/guid_map.tsv.
Usado pelo montar_unity.gd para resolver referências {fileID, guid, type} que o EditorJsonUtility grava."""
import os, re
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
OUT = r"D:\Pipa Verse\Pipa-Verse\tools\godot\guid_map.tsv"
n = 0
with open(OUT, "w", encoding="utf-8", newline="\n") as o:
    for dp, dn, fn in os.walk(A):
        for f in fn:
            if not f.endswith(".meta"):
                continue
            p = os.path.join(dp, f)
            try:
                head = open(p, encoding="utf-8", errors="replace").read(400)
            except OSError:
                continue
            m = re.search(r"^guid: ([0-9a-f]{32})", head, re.M)
            if m:
                rel = "Assets/" + os.path.relpath(p[:-5], A).replace("\\", "/")
                o.write(m.group(1) + "\t" + rel + "\n")
                n += 1
print(n, "guids")

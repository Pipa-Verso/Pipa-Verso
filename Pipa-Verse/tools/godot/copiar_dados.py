"""Copia para o projeto Godot os dados e recursos que o código usa (só lê o Unity):
  Assets/**/Resources/**     -> res://recursos/<caminho relativo à pasta Resources>  (+ recursos/indice.txt p/ Recursos.carregar)
  Assets/PipaVerse/**.json|txt|bytes|csv (fora de Resources) -> res://dados/unity/<caminho relativo a Assets/PipaVerse>
  vídeos .mp4 -> .ogv (Godot só toca Ogg Theora), via ffmpeg do imageio_ffmpeg
Prefabs de Resources entram no índice apontando para a cena convertida (res://cenas/unity/...); materiais (.mat) pelo id
exportado (indice_materiais.tsv). Uso: python tools/godot/copiar_dados.py"""
import os, shutil, subprocess
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
G = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot"
E = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot-Export"
COPIAR = {"png", "jpg", "jpeg", "tga", "webp", "exr", "json", "txt", "bytes", "csv", "xml", "mp3", "wav", "ogg", "ttf", "otf", "glb", "gltf", "fbx"}
TEXTO = {"json", "txt", "bytes", "csv", "xml"}

def novo(src, dst):
    return not os.path.exists(dst) or os.path.getmtime(dst) < os.path.getmtime(src)

def ffmpeg():
    import imageio_ffmpeg
    return imageio_ffmpeg.get_ffmpeg_exe()

mat_por_caminho = {}
p = os.path.join(E, "indice_materiais.tsv")
if os.path.exists(p):
    for l in open(p, encoding="utf-8"):
        k, _, v = l.rstrip("\n").partition("\t")
        mat_por_caminho.setdefault(v.split("|")[0], k)

indice, n_copia, n_video = [], 0, 0
for dp, dn, fn in os.walk(A):
    rel_a = os.path.relpath(dp, A).split(os.sep)
    # 29/11: só a pasta do PACOTE Genies (Assets/Genies) e o TextMesh Pro ficam de fora. Antes "Genies" no meio do caminho
    # excluía pastas do jogo (Resources/GeniesNpcs, DigoGenies2, MochilasGenies, AnimacoesJogadorGenies).
    if "Backups" in rel_a or rel_a[0] in ("Genies", "TextMesh Pro"):
        continue
    partes = dp.split(os.sep)
    if "Resources" not in partes:
        continue
    i = len(partes) - 1 - partes[::-1].index("Resources")
    base = os.sep.join(partes[: i + 1])
    for f in fn:
        if f.endswith(".meta"):
            continue
        src = os.path.join(dp, f)
        rel = os.path.relpath(src, base).replace("\\", "/")
        ext = f.rsplit(".", 1)[-1].lower()
        chave = rel.rsplit(".", 1)[0]
        if ext in COPIAR:
            dst = os.path.join(G, "recursos", rel)
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            if novo(src, dst):
                shutil.copy2(src, dst); n_copia += 1
            indice.append((chave, "res://recursos/" + rel))
        elif ext == "mp4":
            dst = os.path.join(G, "recursos", rel[:-4] + ".ogv")
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            if novo(src, dst):
                subprocess.run([ffmpeg(), "-y", "-loglevel", "error", "-i", src, "-c:v", "libtheora", "-q:v", "8", "-c:a", "libvorbis", "-q:a", "6", dst], check=False)
                n_video += 1
            indice.append((chave, "res://recursos/" + rel[:-4] + ".ogv"))
        elif ext == "prefab":
            ap = os.path.relpath(src, A).replace("\\", "/")
            r = ap[len("PipaVerse/"):] if ap.startswith("PipaVerse/") else ap
            indice.append((chave, "res://cenas/unity/" + r[:-len(".prefab")] + ".tscn"))
        elif ext == "mat":
            ap = "Assets/" + os.path.relpath(src, A).replace("\\", "/")
            if ap in mat_por_caminho:
                indice.append((chave, "res://materiais/unity/%s.tres" % mat_por_caminho[ap]))

os.makedirs(os.path.join(G, "recursos"), exist_ok=True)
with open(os.path.join(G, "recursos", "indice.txt"), "w", encoding="utf-8") as o:
    for k, v in sorted(set(indice)):
        o.write(k + "\t" + v + "\n")

n_dados = 0
P = os.path.join(A, "PipaVerse")
for dp, dn, fn in os.walk(P):
    if os.sep + "Backups" in dp or os.sep + "Resources" in dp + os.sep:
        continue
    for f in fn:
        ext = f.rsplit(".", 1)[-1].lower()
        if ext in TEXTO:
            src = os.path.join(dp, f)
            dst = os.path.join(G, "dados", "unity", os.path.relpath(src, P))
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            if novo(src, dst):
                shutil.copy2(src, dst); n_dados += 1
print(f"recursos: {len(indice)} no índice, {n_copia} copiados, {n_video} vídeos convertidos; dados: {n_dados} copiados")

"""Converte Resources/BancoSons.asset (ScriptableObject do Unity, só leitura) em PipaVerse-Godot/recursos/banco_sons.json e copia
os clipes de áudio referenciados para res://audio/unity/<caminho relativo a Assets>. O BancoSons.Atual (scripts/audio/banco_sons.gd)
monta o banco a partir desse JSON. Uso: python tools/godot/converter_banco_sons.py"""
import os, re, json, shutil
import yaml

A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
G = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot"
ASSET = os.path.join(A, "PipaVerse", "Resources", "BancoSons.asset")

# guid -> caminho do asset (varre os .meta de áudio)
guid_de = {}
for dp, dn, fn in os.walk(A):
    for f in fn:
        if f.endswith((".wav.meta", ".mp3.meta", ".ogg.meta", ".aif.meta", ".aiff.meta")):
            m = re.search(r"^guid: ([0-9a-f]{32})", open(os.path.join(dp, f), encoding="utf-8", errors="replace").read(), re.M)
            if m:
                guid_de[m.group(1)] = os.path.join(dp, f[:-5])

txt = open(ASSET, encoding="utf-8").read()
txt = re.sub(r"^%.*$|^--- !u!.*$", "", txt, flags=re.M)
mb = yaml.safe_load(txt)["MonoBehaviour"]

copiados, faltando = 0, []


def ref(v):
    """{fileID, guid} → caminho res:// (copiando o arquivo); lista → lista; dict de classe → dict."""
    global copiados
    if isinstance(v, list):
        return [x for x in (ref(i) for i in v) if x is not None]
    if isinstance(v, dict) and "guid" in v:
        src = guid_de.get(v["guid"])
        if src is None:
            faltando.append(v["guid"])
            return None
        rel = os.path.relpath(src, A).replace("\\", "/")
        dst = os.path.join(G, "audio", "unity", rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst):
            shutil.copy2(src, dst)
            copiados += 1
        return "res://audio/unity/" + rel
    if isinstance(v, dict) and "fileID" in v:
        return None
    if isinstance(v, dict):
        return {k: ref(x) for k, x in v.items()}
    return v


saida = {k: ref(v) for k, v in mb.items() if not k.startswith("m_")}
open(os.path.join(G, "recursos", "banco_sons.json"), "w", encoding="utf-8").write(json.dumps(saida, ensure_ascii=False, indent=1))
print(f"banco_sons.json: {len(saida)} campos, {copiados} áudios copiados, {len(faltando)} referências sem arquivo")

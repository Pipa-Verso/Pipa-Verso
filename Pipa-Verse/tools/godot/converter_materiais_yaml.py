"""Converte materiais .mat (YAML do Unity) que a exportação não pegou para o JSON de PipaVerse-Godot-Export/materiais
(mesmo formato do ExportarGodot: shader, nome, props {_Tex: {tex, escala, desloc}, _Float: n, _Cor: [r,g,b,a]}) e copia as
texturas para PipaVerse-Godot/texturas/unity/<guid>_2800000.<ext> (importar depois). Só LÊ o projeto Unity."""
import sys, os, re, json, shutil

R = r"D:\Pipa Verse\Pipa-Verse"
UNITY = os.path.join(R, "PipaVerse-Unity63")
MAT = os.path.join(R, "PipaVerse-Godot-Export", "materiais")
TEX = os.path.join(R, "PipaVerse-Godot", "texturas", "unity")
guid_map = {}
for l in open(os.path.join(R, "tools", "godot", "guid_map.tsv"), encoding="utf-8"):
    p = l.rstrip("\r\n").split("\t")
    if len(p) >= 2:
        guid_map[p[0]] = p[1]


def nome_shader(guid):
    caminho = guid_map.get(guid, "")
    if caminho.endswith(".shader"):
        m = re.search(r'Shader\s+"([^"]+)"', open(os.path.join(UNITY, caminho), encoding="utf-8", errors="ignore").read())
        if m:
            return m.group(1)
    return "?"


def tex_id(guid):
    caminho = guid_map.get(guid, "")
    if not caminho:
        return None
    ext = os.path.splitext(caminho)[1].lower()
    if ext not in (".png", ".jpg", ".jpeg", ".tga"):
        return None
    tid = guid + "_2800000"
    destino = os.path.join(TEX, tid + ext)
    if not os.path.exists(destino):
        shutil.copyfile(os.path.join(UNITY, caminho), destino)
        print("   textura copiada:", caminho)
    return tid


def converter(arq):
    guid = re.search(r"guid: (\w+)", open(arq + ".meta", encoding="utf-8").read()).group(1)
    t = open(arq, encoding="utf-8").read()
    props = {}
    sg = re.search(r"m_Shader: \{fileID: -?\d+, guid: (\w+)", t)
    for m in re.finditer(r"- (\w+):\s*\n\s*m_Texture: \{fileID: (-?\d+)(?:, guid: (\w+))?[^}]*\}\s*\n\s*m_Scale: \{x: ([-\d.e]+), y: ([-\d.e]+)\}\s*\n\s*m_Offset: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", t):
        props[m.group(1)] = {"tex": tex_id(m.group(3)) if m.group(3) else None,
                             "escala": [float(m.group(4)), float(m.group(5))], "desloc": [float(m.group(6)), float(m.group(7))]}
    sec = t[t.find("m_Floats:"):t.find("m_Colors:")]
    for m in re.finditer(r"- (\w+): ([-\d.e]+)", sec):
        props[m.group(1)] = float(m.group(2))
    sec = t[t.find("m_Colors:"):]
    for m in re.finditer(r"- (\w+): \{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}", sec):
        props[m.group(1)] = [float(m.group(k)) for k in range(2, 6)]
    d = {"nome": os.path.basename(arq)[:-4], "shader": nome_shader(sg.group(1)) if sg else "?", "props": props, "palavras": []}
    json.dump(d, open(os.path.join(MAT, guid + "_2100000.json"), "w", encoding="utf-8"), ensure_ascii=False)
    print(d["nome"], d["shader"], {k: (v["tex"] if isinstance(v, dict) else v) for k, v in props.items()})


for a in sys.argv[1:]:
    converter(a)

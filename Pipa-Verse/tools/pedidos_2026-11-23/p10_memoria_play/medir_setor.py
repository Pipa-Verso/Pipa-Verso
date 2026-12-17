# -*- coding: utf-8 -*-
"""
24/11/2026 (P10): o que uma cena (núcleo ou setor) puxa do disco, SEM abrir o Unity e sem carregar asset nenhum.
Lê os GUIDs do YAML da cena, acha cada asset pelo .meta, segue prefab -> material -> textura (até 4 níveis) e soma:
  - malhas: tamanho no disco; para .asset em YAML, binário estimado = metade (o YAML guarda em hexadecimal); legível = m_IsReadable: 1
  - texturas: dimensão lida do cabeçalho do arquivo (PNG/JPG/TGA), teto = maxTextureSize do .meta, e MEMÓRIA ESTIMADA na placa:
        comprimida 1 byte/pixel (com alfa) ou 0,5 (sem alfa), sem compressão 4 bytes/pixel, x 1,33 se tem mips, x 2 se Read/Write
É ESTIMATIVA pelo arquivo fonte + ajustes de importação: o tamanho exato está no artefato de Library/Artifacts, que só se acha pelo
banco do editor (ArtifactDB, aberto pelo Unity) — não lido aqui. Um processo só, leitura sequencial. Recusa com tools/.PARAR_MEMORIA.
Uso: python medir_setor.py [cena.unity ...]   (sem argumento: núcleo, Perto_13_1, Medio_6_0, Perto_0_1, Medio_0_0)
"""
import os, re, sys, json, struct, io

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
UNITY = os.path.join(RAIZ, "PipaVerse-Unity63")
ASSETS = os.path.join(UNITY, "Assets")
AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, "medidas")
INDICE = os.path.join(SAIDA, "indice_guid.json")
GUID = re.compile(r"guid: ([0-9a-f]{32})")
TEX = (".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".tif", ".tiff", ".bmp")
MODELO = (".fbx", ".glb", ".gltf", ".obj", ".blend", ".dae")


def indice():
    if os.path.exists(INDICE):
        return json.load(io.open(INDICE, encoding="utf-8"))
    idx = {}
    for d, _, fs in os.walk(ASSETS):
        for f in fs:
            if not f.endswith(".meta"): continue
            p = os.path.join(d, f)
            try:
                with io.open(p, encoding="utf-8", errors="replace") as h: cab = h.read(200)
            except OSError: continue
            m = GUID.search(cab)
            if m: idx[m.group(1)] = os.path.relpath(p[:-5], UNITY).replace("\\", "/")
    os.makedirs(SAIDA, exist_ok=True)
    json.dump(idx, io.open(INDICE, "w", encoding="utf-8"))
    return idx


def guids_de(caminho):
    s = set()
    try:
        with io.open(caminho, encoding="utf-8", errors="replace") as h:
            for linha in h:
                if "guid:" in linha:
                    for g in GUID.findall(linha): s.add(g)
    except OSError: pass
    return s


def dim(caminho):
    """(largura, altura, tem_alfa) pelo cabeçalho; None se não deu."""
    try:
        with open(caminho, "rb") as h:
            c = h.read(32); e = caminho.lower()
            if c[:8] == b"\x89PNG\r\n\x1a\n":
                w, a = struct.unpack(">II", c[16:24]); return w, a, c[25] in (4, 6)
            if e.endswith(".tga"):
                w, a = struct.unpack("<HH", c[12:16]); return w, a, c[16] == 32
            if c[:2] == b"\xff\xd8":
                h.seek(2)
                while True:
                    b = h.read(4)
                    if len(b) < 4: return None
                    marca, tam = b[1], struct.unpack(">H", b[2:4])[0]
                    if marca in (0xC0, 0xC1, 0xC2):
                        d = h.read(5); a, w = struct.unpack(">HH", d[1:5]); return w, a, False
                    h.seek(tam - 2, 1)
    except (OSError, struct.error): pass
    return None


def meta_tex(caminho):
    r = {"max": 2048, "leg": False, "stream": False, "mips": True, "comp": 1}
    try:
        t = io.open(caminho + ".meta", encoding="utf-8", errors="replace").read()
    except OSError: return r
    m = re.search(r"\n  maxTextureSize: (\d+)", t);   r["max"] = int(m.group(1)) if m else 2048
    # o ajuste da plataforma Standalone, quando sobrescreve, vale mais que o padrão
    for bloco in re.findall(r"buildTarget: Standalone\n(?:.*\n){0,12}", t):
        if "overridden: 1" in bloco:
            m2 = re.search(r"maxTextureSize: (\d+)", bloco)
            if m2: r["max"] = int(m2.group(1))
    r["leg"] = "isReadable: 1" in t
    r["stream"] = "streamingMipmaps: 1" in t
    r["mips"] = "enableMipMap: 0" not in t
    m = re.search(r"\n  textureCompression: (\d+)", t); r["comp"] = int(m.group(1)) if m else 1
    return r


def medir(cena, idx):
    vistos = set(); fila = [(g, 0) for g in guids_de(cena)]
    tex = {}; malhas = {}; mats = 0; prefabs = 0; modelos = {}; sem = 0; outros = 0
    while fila:
        g, nv = fila.pop()
        if g in vistos: continue
        vistos.add(g)
        rel = idx.get(g)
        if rel is None: sem += 1; continue
        p = os.path.join(UNITY, rel); e = os.path.splitext(rel)[1].lower()
        if not os.path.isfile(p): continue
        tam = os.path.getsize(p)
        if e in TEX:
            tex[rel] = tam
        elif e == ".mat":
            mats += 1
            if nv < 4: fila += [(x, nv + 1) for x in guids_de(p)]
        elif e == ".prefab":
            prefabs += 1
            if nv < 4: fila += [(x, nv + 1) for x in guids_de(p)]
        elif e in MODELO:
            modelos[rel] = tam
            # o modelo importado pode apontar materiais/texturas externos pelo .meta
            if nv < 4: fila += [(x, nv + 1) for x in guids_de(p + ".meta") if x != g]
        elif e == ".asset":
            leg = False; malha = False
            try:
                with io.open(p, encoding="utf-8", errors="replace") as h:
                    cab = h.read(4000)
                malha = "\nMesh:" in cab; leg = "m_IsReadable: 1" in cab
            except OSError: pass
            if malha: malhas[rel] = (tam, leg)
            else:
                outros += 1
                if nv < 4 and tam < 4 * 1024 * 1024: fila += [(x, nv + 1) for x in guids_de(p)]
        else: outros += 1
    L = []
    L.append("== %s (%.2f MB em disco)" % (os.path.relpath(cena, UNITY).replace("\\", "/"), os.path.getsize(cena) / 1048576.0))
    with io.open(cena, encoding="utf-8", errors="replace") as h: t = h.read()
    L.append("   objetos %d | MeshRenderer %d | MeshCollider %d | BoxCollider %d | LODGroup %d | luzes %d" % tuple(len(re.findall(r"^%s:$" % k, t, re.M)) for k in ("GameObject", "MeshRenderer", "MeshCollider", "BoxCollider", "LODGroup", "Light")))
    del t
    L.append("   assets alcançados: %d (sem .meta no projeto/embutidos: %d) | materiais %d | prefabs %d | outros %d" % (len(vistos), sem, mats, prefabs, outros))
    md = sum(v[0] for v in malhas.values()); ml = sum(v[0] for v in malhas.values() if v[1]); nl = sum(1 for v in malhas.values() if v[1])
    L.append("   malhas .asset: %d arquivos, %.1f MB em disco (~%.1f MB binário); LEGÍVEIS %d (~%.1f MB de cópia na CPU)" % (len(malhas), md / 1048576.0, md / 2097152.0, nl, ml / 2097152.0))
    L.append("   modelos (fbx/glb): %d arquivos, %.1f MB em disco (malhas dentro; não abertos)" % (len(modelos), sum(modelos.values()) / 1048576.0))
    tot = 0.0; totLeg = 0.0; nLeg = 0; nSem = 0; nStream = 0; linhas = []
    for rel, tam in tex.items():
        p = os.path.join(UNITY, rel); m = meta_tex(p); d = dim(p)
        if d is None: nSem += 1; w = a = min(1024, m["max"]); alfa = True
        else: w, a, alfa = d
        f = min(1.0, m["max"] / float(max(w, a, 1))); w2 = max(1, int(w * f)); a2 = max(1, int(a * f))
        bpp = 4.0 if m["comp"] == 0 else (1.0 if alfa else 0.5)
        mb = w2 * a2 * bpp * (1.3333 if m["mips"] else 1.0) / 1048576.0
        if m["leg"]: mb *= 2; nLeg += 1; totLeg += mb / 2
        if m["stream"]: nStream += 1
        tot += mb; linhas.append((mb, "%dx%d->%dx%d %s%s%s %s" % (w, a, w2, a2, "sem compressão" if m["comp"] == 0 else "comprimida", " LEGÍVEL" if m["leg"] else "", " streaming" if m["stream"] else "", rel)))
    L.append("   texturas: %d arquivos, %.1f MB em disco -> ~%.1f MB na memória ESTIMADO | Read/Write ligado: %d (~%.1f MB de cópia) | com streaming de mip: %d | dimensão não lida: %d" % (len(tex), sum(tex.values()) / 1048576.0, tot, nLeg, totLeg, nStream, nSem))
    for mb, s in sorted(linhas, reverse=True)[:12]: L.append("      %7.2f MB  %s" % (mb, s))
    return "\n".join(L), set(tex), tot


def main():
    if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); return 4
    S = os.path.join(ASSETS, "PipaVerse", "Gerado", "Cidade")
    cenas = sys.argv[1:] or [os.path.join(S, "ReeloCity.unity")] + [os.path.join(S, "Setores", n + ".unity") for n in ("Perto_13_1", "Medio_6_0", "Perto_0_1", "Medio_0_0")]
    idx = indice()
    out = ["P10 medir_setor.py — %d GUIDs no índice dos .meta de Assets" % len(idx)]
    nucleo = None
    for c in cenas:
        if not os.path.isfile(c): out.append("== %s: não existe" % c); continue
        txt, texs, tot = medir(c, idx)
        out.append(txt)
        if nucleo is None: nucleo = texs
        else: out.append("   texturas que o núcleo (1ª cena) já traz: %d de %d" % (len(texs & nucleo), len(texs)))
    r = "\n".join(out)
    os.makedirs(SAIDA, exist_ok=True)
    io.open(os.path.join(SAIDA, "setores_disco.txt"), "w", encoding="utf-8").write(r + "\n")
    sys.stdout.buffer.write((r + "\n").encode("utf-8"))
    return 0


if __name__ == "__main__":
    sys.exit(main())

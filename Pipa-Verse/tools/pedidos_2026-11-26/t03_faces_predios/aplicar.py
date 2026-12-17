"""T03 (26/11) - tira as faces duplicadas (coplanares e sobrepostas, voltadas para cima) de telhados/lajes de predios e casas.
Entrada: plano_asset.json (plano_mundo.py, malhas .asset no espaco do mundo) e plano_glb.json (plano_glb.py, .glb no espaco do arquivo).
Cada face perde SO a area coberta por uma face de prioridade maior no mesmo plano: sai inteira se toda coberta, ou e recortada
(polígono menos a cobertura) com vertices novos NO PLANO dela (atributos interpolados pelas baricentricas). Vertices originais
nao se movem; fileID/guid nao mudam -> a cena nao muda (exceto copia+troca de referencia, se houver malha compartilhada com corte
diferente por uso - ver compartilhadas.json).
Modos: --conferir | --aplicar | --desfazer | --copia PASTA (PASTA = copia do projeto Unity: PASTA/Assets/...). Sem modo: nada.
--aplicar/--desfazer exigem tools/.trava_unity/dono.txt com "T03" e o Unity FECHADO.
"""
import sys, os, re, json, hashlib, shutil, subprocess, struct
from collections import defaultdict
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
PROJ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
TRAVA = r"D:\Pipa Verse\Pipa-Verse\tools\.trava_unity\dono.txt"
ANTES = os.path.join(AQUI, "antes")
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
NP = {0: np.float32, 1: np.float16, 2: np.uint8, 3: np.int8, 4: np.uint16, 5: np.int16, 6: np.uint8, 7: np.int8, 8: np.uint16, 9: np.int16, 10: np.uint32, 11: np.int32}

def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()

# ---------------------------------------------------------------- plano
def plano_asset():
    """-> {arquivo: {fid: edicao}} ; edicao = {sai:set((s,t)), troca:{(s,t): {v, tris}}}; e lista de conflitos"""
    P = json.load(open(os.path.join(AQUI, "plano_asset.json"), encoding="utf-8"))["plano"]
    usos = json.load(open(os.path.join(AQUI, "usos_malha.json"), encoding="utf-8"))
    por = defaultdict(list)
    for e in P.values(): por[(e["arquivo"], e["fid"])].append(e)
    out = defaultdict(dict); copias = []
    for (arq, fid), es in por.items():
        def norm(e):
            return (tuple(sorted(map(tuple, e["sai"]))),
                    tuple(sorted((k, tuple(tuple(tuple(round(x, 6) for x in b) for b in tri) for tri in v["tris"])) for k, v in e["troca"].items())))
        n = usos.get(f"{arq}|{fid}", 1)
        iguais = len(set(norm(e) for e in es)) == 1
        if len(es) == n and iguais:
            e = es[0]
            out[arq][fid] = dict(sai={tuple(x) for x in e["sai"]}, troca={tuple(map(int, k.split(","))): v for k, v in e["troca"].items()})
        else:
            copias.append(dict(arquivo=arq, fid=fid, usos=n, com_corte=len(es), iguais=iguais, objs=[e["caminho"] for e in es]))
    return out, copias

def plano_glb():
    P = json.load(open(os.path.join(AQUI, "plano_glb.json"), encoding="utf-8"))
    return P["plano"], P["conflitos"]

# ---------------------------------------------------------------- .asset (YAML)
rxsub = re.compile(r"(- serializedVersion: 2\s*\n\s*firstByte: )(\d+)(\s*\n\s*indexCount: )(\d+)(\s*\n\s*topology: )(\d+)"
                   r"(\s*\n\s*baseVertex: )(\d+)(\s*\n\s*firstVertex: )(\d+)(\s*\n\s*vertexCount: )(\d+)")

def _decod(raw, f, dim):
    a = raw.view(NP[f]).astype(np.float64).reshape(len(raw) // (TAM[f] * dim) if False else -1, dim)
    if f == 2: a = a / 255.0
    elif f == 3: a = np.maximum(a / 127.0, -1)
    elif f == 4: a = a / 65535.0
    elif f == 5: a = np.maximum(a / 32767.0, -1)
    return a
def _cod(a, f):
    if f == 2: a = np.round(np.clip(a, 0, 1) * 255)
    elif f == 3: a = np.round(np.clip(a, -1, 1) * 127)
    elif f == 4: a = np.round(np.clip(a, 0, 1) * 65535)
    elif f == 5: a = np.round(np.clip(a, -1, 1) * 32767)
    return a.astype(NP[f]).tobytes()

def editar_asset_doc(c, ed, log):
    nome = re.search(r"m_Name: (.*)", c).group(1).strip()
    f32 = int(re.search(r"m_IndexFormat: (\d)", c).group(1)) == 1
    mib = re.search(r"m_IndexBuffer: ?([0-9a-f]*)", c)
    ind = np.frombuffer(bytes.fromhex(mib.group(1)), dtype=np.uint32 if f32 else np.uint16).astype(np.int64)
    subs = [[int(m.group(k)) for k in (2, 4, 6, 8, 10, 12)] for m in rxsub.finditer(c)]
    tb = 4 if f32 else 2
    tri = []
    for fb, ic, top, bv, fv, vc in subs:
        a = ind[fb // tb: fb // tb + ic].copy(); tri.append(a.reshape(-1, 3) + bv if top == 0 else a)
    # dados de vértice
    iv = c.index("m_VertexData:"); vd = c[iv:]
    nv = int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
    chans = [tuple(int(x) for x in ch) for ch in re.findall(r"- stream: (\d+)\s*\n\s*offset: (\d+)\s*\n\s*format: (\d+)\s*\n\s*dimension: (\d+)", vd)]
    mtd = re.search(r"_typelessdata: ?([0-9a-f]*)", vd); data = bytes.fromhex(mtd.group(1))
    strides = {}
    for s, o, f, d in chans:
        if d & 0xF: strides[s] = max(strides.get(s, 0), o + TAM[f] * (d & 0xF))
    bases = {}; b = 0
    for s in sorted(strides):
        bases[s] = b; b += strides[s] * nv; b = (b + 15) // 16 * 16
    linhas = {s: np.frombuffer(data, dtype=np.uint8, count=strides[s] * nv, offset=bases[s]).reshape(nv, strides[s]) for s in strides}
    novos_v = []; chave_v = {}
    def vertice(vv, w):
        k = int(np.argmax(w))
        if w[k] > 1 - 1e-7: return vv[k]
        ch = tuple(sorted((vv[j], round(float(w[j]), 7)) for j in range(3) if abs(w[j]) > 1e-9))
        if ch in chave_v: return chave_v[ch]
        rows = {}
        for s in strides:
            row = bytearray(linhas[s][vv[k]].tobytes())
            for ci, (cs, o, f, d) in enumerate(chans):
                dim = d & 0xF
                if cs != s or not dim or ci >= 12: continue   # 12/13 = pesos/índices de osso: copia do mais próximo
                src = np.stack([_decod(linhas[s][vv[j], o:o + TAM[f] * dim].copy(), f, dim)[0] for j in range(3)])
                val = (src * np.asarray(w)[:, None]).sum(0)
                if ci == 1 and np.linalg.norm(val) > 0: val = val / np.linalg.norm(val)
                if ci == 2: val[:3] = val[:3] / max(np.linalg.norm(val[:3]), 1e-12); val[3] = src[k, 3]
                row[o:o + TAM[f] * dim] = _cod(val, f)
            rows[s] = bytes(row)
        idx = nv + len(novos_v); novos_v.append(rows); chave_v[ch] = idx
        return idx
    tirados = postos = 0
    for s, t in ed["sai"]: pass
    novos_tri = []
    for s, t3 in enumerate(tri):
        if subs[s][2] != 0: novos_tri.append(t3); continue
        sai = {t for (ss, t) in ed["sai"] if ss == s}; tro = {t: v for (ss, t), v in ed["troca"].items() if ss == s}
        keep = []
        for t in range(len(t3)):
            if t in sai: tirados += 1; continue
            if t in tro:
                tirados += 1; v = tro[t]; vv = v["v"]
                assert sorted(vv) == sorted(int(x) for x in t3[t]), (nome, s, t)
                for tr in v["tris"]:
                    keep.append([vertice(vv, np.array(bw)) for bw in tr]); postos += 1
                continue
            keep.append(list(t3[t]))
        novos_tri.append(np.array(keep, dtype=np.int64).reshape(-1, 3))
    nv2 = nv + len(novos_v)
    if nv2 > 65535 and not f32:
        f32 = True; c = c.replace("m_IndexFormat: 0", "m_IndexFormat: 1", 1); tb = 4
    # buffer de índices e submalhas
    fb = 0; partes = []; ns = []
    for s, t3 in enumerate(novos_tri):
        bv = subs[s][3]
        arr = (t3 - bv).ravel() if subs[s][2] == 0 else t3
        if len(arr):
            u = arr + bv; fv = min(subs[s][4], int(u.min())); vc = max(subs[s][4] + subs[s][5], int(u.max()) + 1) - fv
        else: fv, vc = subs[s][4], subs[s][5]
        assert arr.min(initial=0) >= 0
        ns.append((fb, len(arr), subs[s][2], bv, fv, vc)); partes.append(arr); fb += len(arr) * tb
    hexi = np.concatenate(partes).astype(np.uint32 if f32 else np.uint16).tobytes().hex()
    # vértices
    blocos = b""
    for s in sorted(strides):
        blk = linhas[s].tobytes() + b"".join(r[s] for r in novos_v)
        blocos += blk
        pad = (-len(blocos)) % 16
        if s != max(strides): blocos += b"\0" * pad
    vd2 = vd[:mtd.start(1)] + blocos.hex() + vd[mtd.end(1):]
    vd2 = re.sub(r"m_VertexCount: \d+", f"m_VertexCount: {nv2}", vd2, count=1)
    vd2 = re.sub(r"m_DataSize: \d+", f"m_DataSize: {len(blocos)}", vd2, count=1)
    c = c[:iv] + vd2
    mib = re.search(r"m_IndexBuffer: ?([0-9a-f]*)", c)
    c = c[:mib.start(1)] + hexi + c[mib.end(1):]
    it = iter(ns)
    def rep(m):
        f = next(it); g = list(m.groups()); g[1], g[3], g[5], g[7], g[9], g[11] = (str(x) for x in f); return "".join(g)
    c = rxsub.sub(rep, c, count=len(subs))
    log.append(f"  {nome}: {tirados} faces trocadas/tiradas -> {postos} triângulos de recorte, {len(novos_v)} vértices novos")
    return c, tirados, postos, len(novos_v)

def processar_assets(raiz, gravar, log):
    pa, copias = plano_asset(); T = P = V = nm = 0; arqs = []
    for arq, mal in sorted(pa.items()):
        cam = os.path.join(raiz, "Assets", arq)
        txt = open(cam, encoding="utf-8", newline="").read()
        heads = list(re.finditer(r"^--- !u!(\d+) &(-?\d+)", txt, re.M))
        docs = {int(h.group(2)): (h.end(), heads[i + 1].start() if i + 1 < len(heads) else len(txt)) for i, h in enumerate(heads) if h.group(1) == "43"}
        log.append(arq); trocas = []
        for fid, ed in mal.items():
            f = fid if fid in docs else (next(iter(docs)) if len(docs) == 1 else None)
            if f is None: raise SystemExit(f"ERRO: fid {fid} não achado em {arq}")
            a, b = docs[f]; novo, t, p, v = editar_asset_doc(txt[a:b], ed, log)
            trocas.append((a, b, novo)); T += t; P += p; V += v; nm += 1
        for a, b, novo in sorted(trocas, reverse=True): txt = txt[:a] + novo + txt[b:]
        if gravar: open(cam, "w", encoding="utf-8", newline="").write(txt)
        arqs.append(arq)
    log.append(f"ASSET: {nm} malhas em {len(pa)} arquivos; {T} faces tiradas/recortadas; {P} triângulos de recorte; {V} vértices novos")
    if copias: log.append(f"ASSET: {len(copias)} malhas compartilhadas com corte diferente por uso (ver compartilhadas.json)")
    json.dump(copias, open(os.path.join(AQUI, "compartilhadas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return arqs, copias

# ---------------------------------------------------------------- .glb
def ler_glb(path):
    b = open(path, "rb").read(); off = 12; js = None; bin_ = None
    while off < len(b):
        ln, tp = struct.unpack_from("<II", b, off); off += 8
        if tp == 0x4E4F534A: js = json.loads(b[off:off + ln])
        elif tp == 0x004E4942: bin_ = b[off:off + ln]
        off += ln
    return js, bytearray(bin_)
NC = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
def acc(js, bin_, i):
    a = js["accessors"][i]; bv = js["bufferViews"][a["bufferView"]]
    dt = np.dtype(NC[a["componentType"]]); n = NT[a["type"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); st = bv.get("byteStride", 0) or dt.itemsize * n
    raw = np.frombuffer(bytes(bin_), dtype=np.uint8, count=st * (a["count"] - 1) + dt.itemsize * n, offset=o)
    out = np.lib.stride_tricks.as_strided(raw, shape=(a["count"], dt.itemsize * n), strides=(st, 1)).copy()
    return out.view(dt).reshape(a["count"], n)
def novo_acc(js, bin_, arr, tipo, comp, alvo=None, minmax=False):
    while len(bin_) % 4: bin_.append(0)
    off = len(bin_); dados = arr.astype(NC[comp]).tobytes(); bin_ += dados
    bv = dict(buffer=0, byteOffset=off, byteLength=len(dados))
    if alvo: bv["target"] = alvo
    js["bufferViews"].append(bv)
    a = dict(bufferView=len(js["bufferViews"]) - 1, componentType=comp, count=int(len(arr)), type=tipo)
    if minmax: a["min"] = [float(x) for x in arr.min(0)]; a["max"] = [float(x) for x in arr.max(0)]
    js["accessors"].append(a); return len(js["accessors"]) - 1
def editar_glb(path_in, path_out, pf, log):
    js, bin_ = ler_glb(path_in); T = P = V = 0
    for ch, e in pf.items():
        mi, pr = map(int, ch.split(",")); prim = js["meshes"][mi]["primitives"][pr]
        attrs = {k: acc(js, bin_, i).astype(np.float64) for k, i in prim["attributes"].items()}
        ind = acc(js, bin_, prim["indices"]).astype(np.int64).reshape(-1, 3)
        nv = len(attrs["POSITION"]); novos = {k: [] for k in attrs}; chave = {}
        def vert(vv, w):
            k = int(np.argmax(w))
            if w[k] > 1 - 1e-7: return vv[k]
            ck = tuple(sorted((vv[j], round(float(w[j]), 7)) for j in range(3) if abs(w[j]) > 1e-9))
            if ck in chave: return chave[ck]
            for nome, a in attrs.items():
                val = (a[vv] * np.asarray(w)[:, None]).sum(0)
                if nome == "NORMAL": val = val / max(np.linalg.norm(val), 1e-12)
                if nome == "TANGENT": val[:3] = val[:3] / max(np.linalg.norm(val[:3]), 1e-12); val[3] = a[vv[k], 3]
                if nome.startswith(("JOINTS", "WEIGHTS")): val = a[vv[k]]
                novos[nome].append(val)
            idx = nv + len(novos["POSITION"]); chave[ck] = idx; return idx
        sai = set(e["sai"]); keep = []
        for t in range(len(ind)):
            if t in sai: T += 1; continue
            if str(t) in e["troca"]:
                v = e["troca"][str(t)]; T += 1
                assert sorted(v["v"]) == sorted(int(x) for x in ind[t])
                for tr in v["tris"]: keep.append([vert(v["v"], np.array(bw)) for bw in tr]); P += 1
                continue
            keep.append(list(ind[t]))
        V += len(novos["POSITION"])
        for nome in attrs:
            arr = np.concatenate([attrs[nome], np.array(novos[nome]).reshape(-1, attrs[nome].shape[1])]) if novos[nome] else attrs[nome]
            comp = js["accessors"][prim["attributes"][nome]]["componentType"]
            prim["attributes"][nome] = novo_acc(js, bin_, arr, js["accessors"][prim["attributes"][nome]]["type"], comp, 34962, nome == "POSITION")
        prim["indices"] = novo_acc(js, bin_, np.array(keep, dtype=np.int64).ravel(), "SCALAR", 5125, 34963)
    while len(bin_) % 4: bin_.append(0)
    js["buffers"][0]["byteLength"] = len(bin_)
    j = json.dumps(js, separators=(",", ":")).encode()
    j += b" " * ((-len(j)) % 4)
    out = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(j) + 8 + len(bin_)) + struct.pack("<II", len(j), 0x4E4F534A) + j + struct.pack("<II", len(bin_), 0x004E4942) + bytes(bin_)
    open(path_out, "wb").write(out)
    log.append(f"  {os.path.basename(path_in)}: {T} faces tiradas/recortadas -> {P} triângulos, {V} vértices novos")
    return T, P, V

def processar_glbs(raiz, gravar, log):
    pg, conflitos = plano_glb(); T = P = V = 0; arqs = []
    import tempfile
    for rel, pf in sorted(pg.items()):
        src = os.path.join(PROJ if not gravar else raiz, "Assets", rel)
        if not os.path.exists(src): src = os.path.join(PROJ, "Assets", rel)
        dst = os.path.join(raiz, "Assets", rel) if gravar else os.path.join(tempfile.gettempdir(), "t03_conferir.glb")
        t, p, v = editar_glb(src, dst, pf, log); T += t; P += p; V += v; arqs.append(rel)
    log.append(f"GLB: {len(pg)} arquivos; {T} faces tiradas/recortadas; {P} triângulos de recorte; {V} vértices novos; conflitos {len(conflitos)}")
    return arqs, conflitos

# ---------------------------------------------------------------- modos
def arquivos_alvo():
    pa, _ = plano_asset(); pg, _ = plano_glb()
    return sorted(pa) + sorted(pg)

def processar(raiz, gravar):
    log = []
    a, copias = processar_assets(raiz, gravar, log)
    g, conf = processar_glbs(raiz, gravar, log)
    return log, copias, conf

def unity_aberto():
    return "Unity.exe" in subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True).stdout

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--conferir":
        log, c, f = processar(PROJ, False); print("\n".join(log)); return
    if modo == "--copia":
        pasta = sys.argv[2]
        for a in arquivos_alvo():
            d = os.path.join(pasta, "Assets", a)
            if not os.path.exists(d): os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(PROJ, "Assets", a), d)
        log, c, f = processar(pasta, True); print("\n".join(log)); print("aplicado na copia", pasta); return
    if modo in ("--aplicar", "--desfazer"):
        if not os.path.exists(TRAVA) or "T03" not in open(TRAVA, encoding="utf-8", errors="replace").read():
            sys.exit("ERRO: trava tools/.trava_unity/dono.txt sem 'T03'")
        if unity_aberto(): sys.exit("ERRO: Unity aberto - feche antes")
    if modo == "--aplicar":
        if os.path.exists(os.path.join(ANTES, "manifesto.json")): sys.exit("ERRO: ja aplicado (antes/manifesto.json); --desfazer primeiro")
        os.makedirs(ANTES, exist_ok=True); man = {}
        for a in arquivos_alvo():
            dst = os.path.join(ANTES, a.replace("/", "__")); shutil.copy2(os.path.join(PROJ, "Assets", a), dst); man[a] = md5(dst)
        json.dump(man, open(os.path.join(ANTES, "manifesto.json"), "w"), indent=1)
        log, c, f = processar(PROJ, True); print("\n".join(log)); print("copias em", ANTES); return
    if modo == "--desfazer":
        man = json.load(open(os.path.join(ANTES, "manifesto.json")))
        for a, h in man.items():
            src = os.path.join(ANTES, a.replace("/", "__"))
            if md5(src) != h: sys.exit("ERRO: copia alterada: " + a)
        for a in man: shutil.copy2(os.path.join(ANTES, a.replace("/", "__")), os.path.join(PROJ, "Assets", a)); print("voltou", a)
        os.replace(os.path.join(ANTES, "manifesto.json"), os.path.join(ANTES, "manifesto_desfeito.json")); return
    print(__doc__)

if __name__ == "__main__":
    main()

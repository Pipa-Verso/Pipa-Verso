# -*- coding: utf-8 -*-
"""Item 01 (03/12/2026): acha, lendo o YAML do disco (sem Unity), as malhas dos FIOS — renderizadores cujo material começa
com "Cabo_" ou "CF_Fio" (mesma regra do FiosLod.EhFio) — nas cenas e prefabs que o jogo usa, e diz se cada malha tem
Read/Write ligado.

Uso: python fios_varredura.py [unity63|web|ambos] [--json saida.json]
Só lê arquivos. Usado também por conferir_fios_legiveis.py.
"""
import os, re, sys, json

RAIZ = "D:/Pipa Verse"
PROJETOS = {
    "unity63": RAIZ + "/Pipa-Verse/PipaVerse-Unity63",
    "web": RAIZ + "/PipaVerse-Web",
}
PREFIXOS = ("Cabo_", "CF_Fio")
# pastas de cenas/prefabs que o jogo usa (fonte, núcleo e setores gerados, prefabs)
PASTAS_CENA = {
    "unity63": ["Assets/PipaVerse/Cenas", "Assets/PipaVerse/Gerado"],
    "web": ["Assets/PipaVerse/Cenas", "Assets/WebGerado"],
}
PASTAS_PREFAB = ["Assets/PipaVerse", "Assets/WebGerado", "Assets/Resources"]
FORA = ("/_Recovery/", "/Backups/", "/_X_backup/", "/Editor/")
MODELOS = (".fbx", ".obj", ".dae", ".3ds", ".blend", ".max")

RE_DOC = re.compile(r"^--- !u!(\d+) &(-?\d+)")
RE_REF = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}")


def mapa_guid(proj):
    """guid -> caminho relativo (Assets/...)."""
    m = {}
    base = PROJETOS[proj]
    for dp, dn, fn in os.walk(os.path.join(base, "Assets")):
        dps = dp.replace("\\", "/")
        if any(x.rstrip("/") in dps for x in ("/_Recovery", "/Backups", "/_X_backup")):
            dn[:] = []
            continue
        for f in fn:
            if not f.endswith(".meta"):
                continue
            p = os.path.join(dp, f)
            try:
                with open(p, "r", encoding="utf-8", errors="replace") as h:
                    for _ in range(3):
                        ln = h.readline()
                        if ln.startswith("guid:"):
                            rel = os.path.relpath(p[:-5], base).replace("\\", "/")
                            m[ln.split()[1]] = rel
                            break
            except OSError:
                pass
    return m


def materiais_fio(proj, guids):
    """(guid, fileID) dos materiais de fio: .mat cujo m_Name começa com Cabo_/CF_Fio."""
    alvo = {}
    base = PROJETOS[proj]
    for g, rel in guids.items():
        if not rel.endswith(".mat"):
            continue
        nome = os.path.basename(rel)[:-4]
        try:
            with open(os.path.join(base, rel), "r", encoding="utf-8", errors="replace") as h:
                for ln in h:
                    s = ln.strip()
                    if s.startswith("m_Name:"):
                        # m_Name vazio: o Unity dá ao material o nome do arquivo (é o que o FiosLod vê em runtime)
                        nome = s[7:].strip() or nome
                        break
        except OSError:
            continue
        if nome.startswith(PREFIXOS):
            alvo[(g, "2100000")] = nome
    return alvo


def glbs_com_fio(proj, guids):
    """guids de .glb/.gltf que têm material Cabo_/CF_Fio dentro (material embutido, referenciado por fileID do glTFast)."""
    base = PROJETOS[proj]; out = {}
    pad = re.compile(rb'"name"\s*:\s*"((?:Cabo_|CF_Fio)[^"]*)"')
    for g, rel in guids.items():
        if not rel.lower().endswith((".glb", ".gltf")):
            continue
        try:
            with open(os.path.join(base, rel), "rb") as h:
                cab = h.read(8 * 1024 * 1024)
        except OSError:
            continue
        nomes = set(x.decode("utf-8", "replace") for x in pad.findall(cab))
        if nomes:
            out[g] = nomes
    return out


def arquivos_cena(proj):
    base = PROJETOS[proj]
    out = []
    for pasta in PASTAS_CENA[proj]:
        for dp, dn, fn in os.walk(os.path.join(base, pasta)):
            for f in fn:
                if f.endswith(".unity"):
                    out.append(os.path.join(dp, f))
    for pasta in PASTAS_PREFAB:
        for dp, dn, fn in os.walk(os.path.join(base, pasta)):
            if any(x in dp.replace("\\", "/") + "/" for x in FORA):
                dn[:] = []
                continue
            for f in fn:
                if f.endswith(".prefab"):
                    out.append(os.path.join(dp, f))
    return sorted(set(out))


def varrer_arquivo(caminho, mats, guid_proprio, glbs=None):
    """Devolve lista de (nomeObjeto, nomeMaterial, meshFileID, meshGuid) dos renderizadores de fio do arquivo."""
    gos = {}       # id GameObject -> nome
    rend = {}      # id GameObject -> nome material de fio
    filt = {}      # id GameObject -> (fileID, guid)
    cls = None; doc = None; go = None; em_mats = False; mats_doc = []
    def fechar():
        if cls == "23" and go is not None:
            for r in mats_doc:
                if r in mats:
                    rend[go] = mats[r]; break
                if glbs and r[0] in glbs:
                    rend[go] = "glb:" + r[0][:8] + ":" + r[1]; break
    with open(caminho, "r", encoding="utf-8", errors="replace") as h:
        for ln in h:
            if ln.startswith("--- "):
                fechar()
                mo = RE_DOC.match(ln)
                cls, doc = (mo.group(1), mo.group(2)) if mo else (None, None)
                go = None; em_mats = False; mats_doc = []
                continue
            if cls not in ("1", "23", "33"):
                continue
            s = ln.strip()
            if cls == "1":
                if s.startswith("m_Name:"):
                    gos[doc] = s[7:].strip()
                continue
            if s.startswith("m_GameObject:"):
                r = RE_REF.search(s); go = r.group(1) if r else None
                continue
            if cls == "23":
                if s.startswith("m_Materials:"):
                    em_mats = True; continue
                if em_mats:
                    if s.startswith("- {"):
                        r = RE_REF.search(s)
                        if r: mats_doc.append((r.group(2) or guid_proprio, r.group(1)))
                    else:
                        em_mats = False
            elif cls == "33" and s.startswith("m_Mesh:"):
                r = RE_REF.search(s)
                if r and go is not None:
                    filt[go] = (r.group(1), r.group(2) or guid_proprio)
        fechar()
    out = []
    for g, mn in rend.items():
        mf = filt.get(g)
        if mf and mf[0] != "0":
            out.append((gos.get(g, "?"), mn, mf[0], mf[1]))
    return out


def legivel_asset(caminho_abs, cache):
    """fileID -> m_IsReadable (0/1) de cada Mesh de um .asset/.mesh."""
    if caminho_abs in cache:
        return cache[caminho_abs]
    res = {}; doc = None; cls = None
    with open(caminho_abs, "r", encoding="utf-8", errors="replace") as h:
        for ln in h:
            if ln.startswith("--- "):
                mo = RE_DOC.match(ln); cls, doc = (mo.group(1), mo.group(2)) if mo else (None, None)
                continue
            if cls == "43" and ln.startswith("  m_IsReadable:"):
                res[doc] = int(ln.split(":")[1])
    cache[caminho_abs] = res
    return res


def legivel_modelo(caminho_abs_meta):
    with open(caminho_abs_meta, "r", encoding="utf-8", errors="replace") as h:
        for ln in h:
            s = ln.strip()
            if s.startswith("isReadable:"):
                return int(s.split(":")[1])
    return None


def importador(caminho_abs_meta):
    with open(caminho_abs_meta, "r", encoding="utf-8", errors="replace") as h:
        for ln in h:
            if ln and not ln.startswith(" ") and ln.rstrip().endswith("Importer:"):
                return ln.strip()[:-1]
    return "?"


def varrer(proj, guids=None, log=print):
    base = PROJETOS[proj]
    guids = guids or mapa_guid(proj)
    mats = materiais_fio(proj, guids)
    glbs = glbs_com_fio(proj, guids)
    log(f"[{proj}] glb com material de fio embutido: {len(glbs)} " + "; ".join(guids[g] for g in glbs))
    arqs = arquivos_cena(proj)
    log(f"[{proj}] materiais de fio: {len(set(mats.values()))} nomes / {len(mats)} arquivos .mat; cenas+prefabs varridos: {len(arqs)}")
    malhas = {}   # (fileID, guid) -> info
    inv = {v: k for k, v in guids.items()}
    for a in arqs:
        rel = os.path.relpath(a, base).replace("\\", "/")
        try:
            achados = varrer_arquivo(a, mats, inv.get(rel, ""), glbs)
        except OSError:
            continue
        for nome, mn, fid, g in achados:
            k = (fid, g)
            i = malhas.setdefault(k, {"fileID": fid, "guid": g, "renderers": 0, "arquivos": set(), "materiais": set(), "exemplo": nome})
            i["renderers"] += 1; i["arquivos"].add(rel); i["materiais"].add(mn)
    cache = {}
    for (fid, g), i in malhas.items():
        rel = guids.get(g)
        i["caminho"] = rel or ("(embutida na cena)" if g == inv.get("", "x") else "(guid sem arquivo: " + g + ")")
        i["tipo"] = "?"; i["legivel"] = None
        if not rel:
            # malha embutida no próprio arquivo de cena (sem asset) — o m_IsReadable fica no YAML da cena
            i["tipo"] = "sem asset"
            continue
        ext = os.path.splitext(rel)[1].lower()
        ab = os.path.join(base, rel)
        if ext in (".asset", ".mesh"):
            i["tipo"] = "asset"
            i["legivel"] = legivel_asset(ab, cache).get(fid)
        elif ext in MODELOS:
            i["tipo"] = "modelo"
            i["legivel"] = legivel_modelo(ab + ".meta")
        elif ext in (".glb", ".gltf"):
            imp = importador(ab + ".meta")
            i["tipo"] = "glb (" + imp + ")"
            # glTFast (ScriptedImporter) não tem opção de Read/Write: a malha importada nasce legível
            i["legivel"] = 1 if imp == "ScriptedImporter" else legivel_modelo(ab + ".meta")
        elif ext in (".unity", ".prefab"):
            i["tipo"] = "embutida"
            i["legivel"] = legivel_asset(ab, cache).get(fid)
    return malhas


def resumo(proj, malhas, log=print):
    porcam = {}
    for i in malhas.values():
        porcam.setdefault(i["caminho"], []).append(i)
    tot = sum(i["renderers"] for i in malhas.values())
    sem = [i for i in malhas.values() if i["legivel"] != 1]
    log(f"[{proj}] {len(malhas)} malhas de fio em {len(porcam)} arquivos, {tot} renderizadores; SEM Read/Write: {len(sem)} malhas")
    for c in sorted(porcam):
        l = porcam[c]
        leg = sorted(set(str(x["legivel"]) for x in l))
        log(f"  {c}  [{l[0]['tipo']}]  malhas={len(l)} renderizadores={sum(x['renderers'] for x in l)} legivel={','.join(leg)} materiais={','.join(sorted(set().union(*[x['materiais'] for x in l])))}")
    return sem


if __name__ == "__main__":
    alvo = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else "ambos"
    projs = ["unity63", "web"] if alvo == "ambos" else [alvo]
    saida = {}
    for p in projs:
        ms = varrer(p)
        resumo(p, ms)
        saida[p] = [{**{k: v for k, v in i.items() if k not in ("arquivos", "materiais")}, "arquivos": sorted(i["arquivos"])[:5],
                     "n_arquivos": len(i["arquivos"]), "materiais": sorted(i["materiais"])} for i in ms.values()]
    if "--json" in sys.argv:
        with open(sys.argv[sys.argv.index("--json") + 1], "w", encoding="utf-8") as h:
            json.dump(saida, h, ensure_ascii=False, indent=1)

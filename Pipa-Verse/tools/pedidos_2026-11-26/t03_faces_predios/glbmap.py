# Mapeia GameObject da cena (glTFast) -> primitivas do .glb (mesma regra do analisar_mundo.py)
import os, re, glb
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
CAMS = set()
glbcache = {}
def malha_glb(rel, caminho):
    """GameObject do glTFast -> triângulos: nó (todas as primitivas, ou só a 0 se as outras viraram filhos <malha>_k),
    filho <malha>_k -> primitiva k, ou nome da malha."""
    if rel not in glbcache:
        porNo, porMalha = {}, {}
        for p in glb.triangulos(os.path.join(ASSETS, rel)):
            porNo.setdefault(p["no"], []).append(p); porMalha.setdefault(p["malha"], []).append(p)
        glbcache[rel] = (porNo, porMalha)
    porNo, porMalha = glbcache[rel]; nome = caminho.rsplit("/", 1)[1]
    m = re.match(r"^(.*)_(\d+)$", nome)
    if m and m.group(1) in porMalha:
        ps = [p for p in porMalha[m.group(1)] if p["prim"] == int(m.group(2))]
        if ps: return [p["local"] for p in ps[:1]], [(p["malha_i"], p["prim"]) for p in ps[:1]]
    ps = porNo.get(nome) or porMalha.get(nome)
    if not ps:   # nome com prefixo posto por script (ex.: Casa_G131_ + Telha_Beiral13.001)
        suf = [n for n in porNo if nome.endswith("_" + n)]
        if len(suf) == 1: ps = porNo[suf[0]]
    if not ps: return None, None
    filhos = any(c.startswith(caminho + "/" + ps[0]["malha"] + "_") for c in CAMS) if ps[0]["nprim"] > 1 else False
    if filhos: ps = [p for p in ps if p["prim"] == 0]
    ps = ps[:ps[0]["nprim"]]
    return [p["local"] for p in ps], [(p["malha_i"], p["prim"]) for p in ps]

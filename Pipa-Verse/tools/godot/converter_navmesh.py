"""Converte os NavMeshData assados do Unity (só LEITURA dos .asset, via UnityPy) para o Godot.

Formato do bloco (tile) do Unity 6 (versão 16), descoberto lendo os bytes:
  cabeçalho 72 bytes: magic 'VAND', versão, x, y, camada, polyCount, vertCount, (detail/bv: 4 ints), bmin[3], bmax[3], bvQuant
  vértices: vertCount × 3 floats (espaço de mundo do Unity)
  polígonos: polyCount × 32 bytes: verts[6] u16, neis[6] u16, flags u32, vertCount u8, área u8, 2 bytes
Saída: PipaVerse-Godot-Export/navmesh/<guid>.json = {"v":[x,y,z...] (eixos do Godot: x espelhado), "p":[[i..]...], "a":[área...]}
Vértices iguais entre blocos são unidos (1 mm) para os blocos se ligarem pelas arestas.
"""
import os, sys, json, struct, glob
import UnityPy

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
SAIDA = os.path.join(RAIZ, "PipaVerse-Godot-Export", "navmesh")
os.makedirs(SAIDA, exist_ok=True)


def converter(asset):
    guid = None
    for l in open(asset + ".meta", encoding="utf-8"):
        if l.startswith("guid:"):
            guid = l.split()[1]
    env = UnityPy.load(asset)
    tt = next(iter(env.objects)).read_typetree()
    idx = {}
    vs = []
    polys = []
    areas = []
    for tile in tt["m_NavMeshTiles"]:
        md = bytes(tile["m_MeshData"])
        if len(md) < 72 or md[:4] != b"VAND":
            continue
        npoly, nvert = struct.unpack_from("<ii", md, 20)
        locais = []
        for k in range(nvert):
            x, y, z = struct.unpack_from("<3f", md, 72 + k * 12)
            g = (-x, y, z)   # Unity → Godot: x espelhado
            chave = (round(g[0] * 1000), round(g[1] * 1000), round(g[2] * 1000))
            if chave not in idx:
                idx[chave] = len(vs) // 3
                vs.extend(round(c, 4) for c in g)
            locais.append(idx[chave])
        base = 72 + nvert * 12
        for k in range(npoly):
            o = base + k * 32
            vv = struct.unpack_from("<6H", md, o)
            n = md[o + 28]
            area = md[o + 29] & 0x3F
            if n < 3:
                continue
            p = [locais[vv[j]] for j in range(n)]
            p.reverse()   # o espelho em X inverte o sentido; desfaz para manter a orientação original
            polys.append(p)
            areas.append(area)
    json.dump({"asset": os.path.relpath(asset, RAIZ).replace("\\", "/"), "v": vs, "p": polys, "a": areas},
              open(os.path.join(SAIDA, guid + ".json"), "w", encoding="utf-8"), separators=(",", ":"))
    print(f"{os.path.basename(asset)} guid={guid}: {len(vs)//3} vértices, {len(polys)} polígonos, áreas={sorted(set(areas))}")


for a in glob.glob(os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "**", "*.asset"), recursive=True):
    if os.path.basename(a).startswith("NavMesh"):
        with open(a, "rb") as f:
            cab = f.read(4096)
        try:
            converter(a)
        except Exception as e:
            print("pulado", a, e)

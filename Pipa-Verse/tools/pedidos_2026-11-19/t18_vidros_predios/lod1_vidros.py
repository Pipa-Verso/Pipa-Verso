# T18 (19/11/2026): no LOD1 (versão de longe) dos 84 prédios low poly do O12G, as janelas/vitrines/portas chapadas (material
# LP_Fachada_Atlas) ficam só 1 cm na frente da parede inteira (gerador_predios.py, Fachada.vao com M.lod: d=0.01). De longe a
# profundidade não separa 1 cm e o vidro pisca (z-fighting). Conserto: as faces VERTICAIS do atlas do LOD1 vão para 15 cm na
# frente da parede (+0,14 m ao longo da própria normal). Só mexe nos números de POSITION (e no min/max do accessor) dentro do
# .glb: mesma estrutura, mesmos nomes, mesmos materiais — o Unity reimporta com os mesmos IDs (cena não muda).
# Uso: python -I lod1_vidros.py medir|aplicar   (aplicar guarda a cópia em antes/lod1_glb/)
import json, struct, sys, os, shutil, glob
PASTA = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\LowPoly_Predios\Glb"
ANTES = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-19\t18_vidros_predios\antes\lod1_glb"
DESLOCA = 0.14
modo = sys.argv[1] if len(sys.argv) > 1 else "medir"

def ler(caminho):
    b = open(caminho, "rb").read()
    jl = struct.unpack("<I", b[12:16])[0]
    j = json.loads(b[20:20 + jl])
    off = 20 + jl
    bl = struct.unpack("<I", b[off:off + 4])[0]
    binario = bytearray(b[off + 8:off + 8 + bl])
    return b, j, binario

def gravar(caminho, j, binario):
    js = json.dumps(j, separators=(",", ":")).encode("utf-8")
    js += b" " * ((4 - len(js) % 4) % 4)
    bn = bytes(binario) + b"\0" * ((4 - len(binario) % 4) % 4)
    total = 12 + 8 + len(js) + 8 + len(bn)
    out = struct.pack("<III", 0x46546C67, 2, total) + struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(bn), 0x004E4942) + bn
    open(caminho, "wb").write(out)

def vec3(j, binario, ia):
    a = j["accessors"][ia]; bv = j["bufferViews"][a["bufferView"]]
    base = bv.get("byteOffset", 0) + a.get("byteOffset", 0); passo = bv.get("byteStride", 12)
    assert a["componentType"] == 5126 and a["type"] == "VEC3"
    return base, passo, a["count"]

total_faces = 0; arquivos = 0
for arq in sorted(glob.glob(os.path.join(PASTA, "*_LOD1.glb"))):
    b, j, binario = ler(arq)
    mats = [m["name"] for m in j.get("materials", [])]
    mexidos = 0
    for mesh in j["meshes"]:
        for p in mesh["primitives"]:
            if p.get("material") is None or mats[p["material"]] != "LP_Fachada_Atlas": continue
            pb, ps, n = vec3(j, binario, p["attributes"]["POSITION"])
            nb, ns, nn = vec3(j, binario, p["attributes"]["NORMAL"])
            mn = [1e9] * 3; mx = [-1e9] * 3
            for i in range(n):
                px, py, pz = struct.unpack_from("<3f", binario, pb + i * ps)
                nx, ny, nz = struct.unpack_from("<3f", binario, nb + i * ns)
                if abs(ny) < 0.3:  # face vertical (no glTF o "para cima" é Y)
                    px += nx * DESLOCA; py += ny * DESLOCA; pz += nz * DESLOCA; mexidos += 1
                    if modo == "aplicar": struct.pack_into("<3f", binario, pb + i * ps, px, py, pz)
                for k, v in enumerate((px, py, pz)): mn[k] = min(mn[k], v); mx[k] = max(mx[k], v)
            if modo == "aplicar":
                a = j["accessors"][p["attributes"]["POSITION"]]; a["min"] = mn; a["max"] = mx
    if mexidos:
        arquivos += 1; total_faces += mexidos // 4
        if modo == "aplicar":
            os.makedirs(ANTES, exist_ok=True)
            if not os.path.exists(os.path.join(ANTES, os.path.basename(arq))): shutil.copy2(arq, ANTES)
            gravar(arq, j, binario)
print(f"{modo}: {arquivos} arquivos LOD1, ~{total_faces} quadros de janela/vitrine/porta afastados {DESLOCA*100+1:.0f} cm da parede")

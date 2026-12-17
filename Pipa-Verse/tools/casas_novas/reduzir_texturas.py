# Casas novas (16/10/2026): regrava cada .glb de cenarios/Casas com as texturas
# reduzidas (lado máx. 2048), para o Blender e o Unity não estourarem a memória.
# Uso: python -I reduzir_texturas.py <pasta_casas> <pasta_saida> [lado_max]
import io, json, os, struct, sys, glob, hashlib
from PIL import Image

Image.MAX_IMAGE_PIXELS = None


def ler_glb(caminho):
    with open(caminho, "rb") as f:
        dados = f.read()
    magic, ver, total = struct.unpack_from("<III", dados, 0)
    assert magic == 0x46546C67, "não é glb"
    pos = 12; js = None; binario = b""
    while pos < total:
        ln, tipo = struct.unpack_from("<II", dados, pos); pos += 8
        bloco = dados[pos:pos + ln]; pos += ln
        if tipo == 0x4E4F534A: js = json.loads(bloco)
        elif tipo == 0x004E4942: binario = bloco
    return js, binario


def gravar_glb(caminho, js, binario):
    j = json.dumps(js, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    j += b" " * ((4 - len(j) % 4) % 4)
    binario += b"\0" * ((4 - len(binario) % 4) % 4)
    total = 12 + 8 + len(j) + 8 + len(binario)
    with open(caminho, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(j), 0x4E4F534A)); f.write(j)
        f.write(struct.pack("<II", len(binario), 0x004E4942)); f.write(binario)


def reduzir(js, binario, lado_max):
    views = js.get("bufferViews", [])
    trocas = {}  # índice do bufferView da imagem -> bytes novos
    for im in js.get("images", []):
        if "bufferView" not in im: continue
        bv = views[im["bufferView"]]
        ini = bv.get("byteOffset", 0); fim = ini + bv["byteLength"]
        img = Image.open(io.BytesIO(binario[ini:fim])); img.load()
        alfa = img.mode in ("RGBA", "LA") or (img.mode == "P" and "transparency" in img.info)
        if alfa:
            a = img.convert("RGBA").getchannel("A")
            alfa = a.getextrema()[0] < 250  # alfa todo opaco não precisa de PNG
        if max(img.size) > lado_max:
            k = lado_max / max(img.size)
            img = img.resize((max(1, round(img.size[0] * k)), max(1, round(img.size[1] * k))), Image.LANCZOS)
        out = io.BytesIO()
        if alfa:
            img.convert("RGBA").save(out, "PNG", optimize=True); im["mimeType"] = "image/png"
        else:
            img.convert("RGB").save(out, "JPEG", quality=90); im["mimeType"] = "image/jpeg"
        trocas[im["bufferView"]] = out.getvalue()
    # remonta o buffer na ordem dos bufferViews, alinhado a 4 bytes
    novo = bytearray()
    for i, bv in enumerate(views):
        if bv.get("buffer", 0) != 0: continue
        ini = bv.get("byteOffset", 0)
        pedaco = trocas.get(i, binario[ini:ini + bv["byteLength"]])
        novo += b"\0" * ((4 - len(novo) % 4) % 4)
        bv["byteOffset"] = len(novo); bv["byteLength"] = len(pedaco)
        novo += pedaco
    js["buffers"][0]["byteLength"] = len(novo)
    return js, bytes(novo)


def main():
    origem, saida = sys.argv[1], sys.argv[2]
    lado = int(sys.argv[3]) if len(sys.argv) > 3 else 2048
    os.makedirs(saida, exist_ok=True)
    vistos = {}
    for f in sorted(glob.glob(os.path.join(origem, "*.glb"))):
        md5 = hashlib.md5(open(f, "rb").read()).hexdigest()
        nome = os.path.basename(f)
        if md5 in vistos:
            print("igual a", vistos[md5], "->", nome, "(pulado)"); continue
        vistos[md5] = nome
        js, b = ler_glb(f)
        js, b = reduzir(js, b, lado)
        destino = os.path.join(saida, nome)
        gravar_glb(destino, js, b)
        print("%-40s %7.1f MB -> %6.1f MB" % (nome, os.path.getsize(f) / 2**20, os.path.getsize(destino) / 2**20))


main()

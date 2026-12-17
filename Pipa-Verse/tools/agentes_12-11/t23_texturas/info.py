# imprime fatores, cor-base, alfa e se tem textura base/normal/MR de materiais (glTFast)
import re, io, os, sys
A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario"
for rel in sys.argv[1:]:
    t = io.open(os.path.join(A, rel), encoding="utf-8").read()
    f = dict(re.findall(r"- (metallicFactor|roughnessFactor|_Surface|alphaCutoff): ([-\d.]+)", t))
    c = re.search(r"baseColorFactor: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+), a: ([\d.]+)", t)
    tx = [n for n in ("baseColorTexture", "normalTexture", "metallicRoughnessTexture", "occlusionTexture") if re.search(n + r":\n\s*m_Texture: \{fileID: 28", t)]
    sh = re.search(r"m_Shader: \{fileID: (-?\d+), guid: (\w{8})", t)
    print("%-70s %s cor=(%s) tex=%s sh=%s" % (rel[-70:], f, ",".join("%.2f" % float(x) for x in c.groups()) if c else "-", ",".join(x[:4] for x in tx), sh.group(2) if sh else "?"))

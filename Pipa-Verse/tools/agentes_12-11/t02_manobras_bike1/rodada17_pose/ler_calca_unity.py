# t02 rodada17-pose — lê a malha da calça do jogador (WardrobeGear_d506d6266ee70d95, versão MASCULINA _m_11, a que o avatar do
# jogador usa: a ficha tem AvatarBase/recmdZ4c4ENEO817 = IdMasculino → partesMasculino) direto do .asset YAML do Unity:
# vértices (Unity, espaço da malha), triângulos, pesos/índices de osso, bindposes e nomes dos ossos (PecaAvatar.partesMasculino.ossos).
# Saída: calca_unity.json ao lado. Uso: python ler_calca_unity.py
import struct, json, re, os
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/AvatarProprio/Baixo/Malhas/WardrobeGear_d506d6266ee70d95_m_11.asset"
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Baixo/Pecas/WardrobeGear_d506d6266ee70d95.asset"
txt = open(A, encoding="utf-8").read()
nv = int(re.search(r"m_VertexCount: (\d+)", txt).group(1))
vd = bytes.fromhex(re.search(r"m_VertexData:.*?_typelessdata: ([0-9a-f]+)", txt, re.S).group(1))
ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", txt).group(1))
# canais: stream0 pos f32x3 @0, normal f32x3 @12, tangent f32x4 @24 (stride 40); stream1 cor u8x4 @0, uv f32x4 @4 (stride 20);
# stream2 peso unorm16x4 @0, índice u16x4 @8 (stride 16). Cada stream alinhado a 16 bytes.
def al(x): return (x + 15) // 16 * 16
s0 = 0; s1 = al(nv * 40); s2 = al(s1 + nv * 20)
assert s2 + nv * 16 == len(vd), (s2 + nv * 16, len(vd))
pos = [struct.unpack_from("<3f", vd, s0 + i * 40) for i in range(nv)]
pes = [[w / 65535.0 for w in struct.unpack_from("<4H", vd, s2 + i * 16)] for i in range(nv)]
idx = [list(struct.unpack_from("<4H", vd, s2 + i * 16 + 8)) for i in range(nv)]
tri = list(struct.unpack_from("<%dH" % (len(ib) // 2), ib))
bp = []
for m in re.finditer(r"- e00: (\S+)\n" + "".join(r"\s+e%d%d: (\S+)\n" % (r, c) for r in range(4) for c in range(4) if (r, c) != (0, 0)), txt.split("m_BoneNameHashes")[0]):
    v = [float(x) for x in m.groups()]; bp.append([v[0:4], v[4:8], v[8:12], v[12:16]])
pt = open(P, encoding="utf-8").read().split("partesMasculino:")[1]
ossos = re.findall(r"^\s+- (\w+Bind)\s*$", pt.split("escondeBaseMasculino")[0], re.M)
assert len(ossos) == len(bp) == 21, (len(ossos), len(bp))
json.dump({"pos": pos, "tri": tri, "pesos": pes, "idx": idx, "bindpose": bp, "ossos": ossos},
          open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "calca_unity.json"), "w"))
print("ok", nv, len(tri) // 3, len(bp), ossos[:3])

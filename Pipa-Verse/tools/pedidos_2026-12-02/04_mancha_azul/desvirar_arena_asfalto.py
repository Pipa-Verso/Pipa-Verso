"""Item 04 (02/12): desvira a malha Recortes/Bairro_Arena_Rua_asfalto.asset (100 % das faces de cima viradas para baixo, gerada pelo
bm_faixa da Arena, já corrigido): ordem dos triângulos invertida, normal × −1, tangente.w × −1 (mesmo conserto do t20 de 12/11).
Modos: --conferir | --aplicar (trava do Unity "item 04"; cópia em antes/)."""
import sys, os, re, shutil, numpy as np
ARQ = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Rua_asfalto.asset'
t = open(ARQ, encoding='utf-8').read()
ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", t)]
assert all(c[0] == 0 and c[2] == 0 for c in ch if c[3] & 15), ch
nv = int(re.search(r"^    m_VertexCount: (\d+)", t, re.M).group(1))
raw = bytearray(bytes.fromhex(re.search(r"^    _typelessdata: ([0-9a-f]*)$", t, re.M).group(1))); st = len(raw) // nv
f = np.frombuffer(raw, '<f4').reshape(nv, st // 4).copy()
no, to = ch[1][1] // 4, ch[2][1] // 4
f[:, no:no + 3] *= -1
if ch[2][3] & 15: f[:, to + 3] *= -1
fmt = int(re.search(r"^  m_IndexFormat: (\d+)", t, re.M).group(1)); dt = '<u2' if fmt == 0 else '<u4'
ib = np.frombuffer(bytes.fromhex(re.search(r"^  m_IndexBuffer: ([0-9a-f]*)$", t, re.M).group(1)), dt).copy()
ib = ib.reshape(-1, 3)[:, [0, 2, 1]].ravel()
P = f[:, :3]; T = ib.reshape(-1, 3); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
print('depois: faces com y>0: %d de %d, normal y média %.2f' % ((g[:, 1] > 0).sum(), len(T), f[:, no + 1].mean()))
novo = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + f.astype('<f4').tobytes().hex(), t, count=1, flags=re.M)
novo = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib.astype(dt).tobytes().hex(), novo, count=1, flags=re.M)
if '--aplicar' in sys.argv:
    dono = r'D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt'
    if not os.path.exists(dono) or 'item 04' not in open(dono, encoding='utf-8').read(): sys.exit('RECUSADO: sem a trava')
    shutil.copyfile(ARQ, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'antes', 'Bairro_Arena_Rua_asfalto.asset'))
    open(ARQ, 'w', encoding='utf-8', newline='\n').write(novo); print('APLICADO')

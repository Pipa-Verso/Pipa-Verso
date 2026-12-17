# -*- coding: utf-8 -*-
"""Lê do .blend aprovado (só o arquivo) a MALHA skinada do avatar Genies (objeto 'Default', filho do armature) e a do carretel
(t06_Carretel_Novo): posições dos vértices (atributo 'position'), grupos de vértices (pesos de pele), faces, e a matriz do objeto."""
import struct, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blend_leitor as B

BL = r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.blend"
_bl = None


def blend():
    global _bl
    if _bl is None: _bl = B.Blend(BL)
    return _bl


_ESCOPO = [None]   # (início, fim) do ID atual na lista de blocos: ponteiros repetidos entre IDs são resolvidos dentro dele


def _bloco(bl, p):
    if _ESCOPO[0] is not None:
        a, b = _ESCOPO[0]
        for blk in bl.blocos[a:b]:
            if blk[2] == p: return blk
    return bl.por_ptr.get(p)


def _escopo(bl, ptr_id):
    """Blocos que pertencem ao ID (do bloco do ID até o próximo bloco de ID, código de 2 letras)."""
    i = next(k for k, blk in enumerate(bl.blocos) if blk[2] == ptr_id and len(blk[0]) == 2)
    j = i + 1
    while j < len(bl.blocos) and not (len(bl.blocos[j][0]) == 2 or bl.blocos[j][0] in (b'DNA1', b'ENDB')): j += 1
    return (i, j)


def _str(bl, p):
    blk = _bloco(bl, p); o = blk[5]; return bl.b[o:bl.b.index(b'\0', o)].decode()


def _objeto(bl, nome):
    for blk in bl.blocos_tipo('Object'):
        if bl.nome_id(blk[5], 'Object') == nome: return blk[5]
    raise KeyError(nome)


def _euler(rx, ry, rz):
    cx, sx, cy, sy, cz, sz = np.cos(rx), np.sin(rx), np.cos(ry), np.sin(ry), np.cos(rz), np.sin(rz)
    Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Rz @ Ry @ Rx


def matriz_local(nome_obj):
    """parentinv · basis (loc, rot XYZ ou quaternion, escala) do objeto."""
    bl = blend(); o = _objeto(bl, nome_obj)
    loc = np.array(bl.f(o, 'Object', 'loc', '3f')); size = np.array(bl.f(o, 'Object', 'size', '3f'))
    modo = bl.f(o, 'Object', 'rotmode', 'h')[0]
    if modo == 0:
        w, x, y, z = bl.f(o, 'Object', 'quat', '4f'); n = np.sqrt(w * w + x * x + y * y + z * z); w, x, y, z = w / n, x / n, y / n, z / n
        R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    else:
        R = _euler(*bl.f(o, 'Object', 'rot', '3f'))
    M = np.eye(4); M[:3, :3] = R @ np.diag(size); M[:3, 3] = loc
    PI = np.array(bl.f(o, 'Object', 'parentinv', '16f')).reshape(4, 4).T   # Blender guarda coluna a coluna
    return PI @ M


def malha(nome_obj):
    """(V[n,3] no espaço do objeto, faces [lista de índices], grupos {nome: (idx[], peso[])})"""
    bl = blend(); o = _objeto(bl, nome_obj)
    _ESCOPO[0] = None
    mp = bl.ptr_de(o, 'Object', 'data')
    m = _bloco(bl, mp)[5]
    _ESCOPO[0] = _escopo(bl, mp)
    nv = bl.f(m, 'Mesh', 'totvert', 'i')[0]; nf = bl.f(m, 'Mesh', 'totpoly', 'i')[0]
    off = bl.layout('Mesh')['attribute_storage'][0]
    na = bl.f(m + off, 'AttributeStorage', 'dna_attributes_num', 'i')[0]
    arr = _bloco(bl, bl.ptr_de(m + off, 'AttributeStorage', 'dna_attributes'))
    tam = bl.tlen[bl.tipos.index('Attribute')]
    attrs = {}
    for i in range(na):
        a = arr[5] + i * tam
        nome = _str(bl, bl.ptr_de(a, 'Attribute', 'name'))
        st = bl.f(a, 'Attribute', 'storage_type', 'b')[0]
        dp = bl.ptr_de(a, 'Attribute', 'data')
        if st == 0:   # array
            aa = _bloco(bl, dp)[5]
            attrs[nome] = (_bloco(bl, bl.ptr_de(aa, 'AttributeArray', 'data')), bl.f(aa, 'AttributeArray', 'size', 'q')[0])
    pb, n = attrs['position']
    assert n == nv, (n, nv)
    V = np.frombuffer(bl.b, dtype='<f4', count=3 * nv, offset=pb[5]).reshape(nv, 3).astype(float)
    faces = []
    if '.corner_vert' in attrs:
        cb, nc = attrs['.corner_vert']
        cv = np.frombuffer(bl.b, dtype='<i4', count=nc, offset=cb[5])
        po = _bloco(bl, bl.ptr_de(m, 'Mesh', 'poly_offset_indices'))
        offs = np.frombuffer(bl.b, dtype='<i4', count=nf + 1, offset=po[5])
        faces = [cv[offs[i]:offs[i + 1]] for i in range(nf)]
    # grupos de vértices
    nomes_g = []
    first, _ = bl.f(m, 'Mesh', 'vertex_group_names', 'QQ')
    p = first
    while p:
        gb = _bloco(bl, p)[5]
        nomes_g.append(bl.campo(gb, 'bDeformGroup', 'name')[0].split(b'\0')[0].decode())
        p = bl.ptr_de(gb, 'bDeformGroup', 'next')
    grupos = {}
    vd = bl.layout('Mesh')['vdata'][0]
    tot = bl.f(m + vd, 'CustomData', 'totlayer', 'i')[0]
    if tot:
        lay = _bloco(bl, bl.ptr_de(m + vd, 'CustomData', 'layers'))[5]
        tl = bl.tlen[bl.tipos.index('CustomDataLayer')]
        for k in range(tot):
            L = lay + k * tl
            if bl.f(L, 'CustomDataLayer', 'type', 'i')[0] != 2: continue   # CD_MDEFORMVERT
            dv = _bloco(bl, bl.ptr_de(L, 'CustomDataLayer', 'data'))[5]
            tdv = bl.tlen[bl.tipos.index('MDeformVert')]
            for i in range(nv):
                b0 = dv + i * tdv
                dwp = bl.ptr_de(b0, 'MDeformVert', 'dw'); nt = bl.f(b0, 'MDeformVert', 'totweight', 'i')[0]
                if not dwp or not nt: continue
                db = _bloco(bl, dwp)[5]
                for j in range(nt):
                    g, w = struct.unpack_from('<if', bl.b, db + 8 * j)
                    if 0 <= g < len(nomes_g) and w > 0: grupos.setdefault(nomes_g[g], ([], []))[0].append(i); grupos[nomes_g[g]][1].append(w)
    _ESCOPO[0] = None
    return V, faces, grupos


if __name__ == "__main__":
    V, F, G = malha("OBDefault")
    print("corpo", V.shape, len(F), "grupos", len(G), sorted(G)[:80])
    print("matriz corpo", np.round(matriz_local("OBDefault"), 4).tolist())
    V2, F2, _ = malha("OBt06_Carretel_Novo")
    print("carretel", V2.shape, len(F2), V2.min(0).round(4), V2.max(0).round(4))

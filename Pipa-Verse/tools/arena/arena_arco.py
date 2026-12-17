# Lofts ao longo de arcos de elipse (arquibancadas, anel). Usado pelos scripts de fase da Arena.
import math
from mathutils import Vector


def ponto_arco(a, b, g, off):
    """ponto com deslocamento 'off' (somado aos semi-eixos) da elipse (a, b) no ângulo g (graus)"""
    r = math.radians(g)
    return Vector(((a + off) * math.cos(r), (b + off) * math.sin(r)))


def tangente_arco(a, b, g):
    r = math.radians(g)
    return Vector((-a * math.sin(r), b * math.cos(r))).normalized()


def loft_arco(bm, a, b, g0, g1, n, perfil, mi=0, tampas=True):
    """perfil fechado [(off, z)...] varrido pelo arco g0..g1 da elipse (a, b)"""
    aneis = []
    for k in range(n + 1):
        g = g0 + (g1 - g0) * k / n
        aneis.append([bm.verts.new((*ponto_arco(a, b, g, off), z)) for off, z in perfil])
    m = len(perfil)
    for k in range(n):
        for i in range(m):
            f = bm.faces.new([aneis[k][i], aneis[k + 1][i], aneis[k + 1][(i + 1) % m], aneis[k][(i + 1) % m]]); f.material_index = mi
    if tampas:
        f = bm.faces.new(aneis[0]); f.material_index = mi
        f = bm.faces.new(list(reversed(aneis[-1]))); f.material_index = mi
    return aneis


def caixa_radial(bm, a, b, g, off0, off1, z0, z1, larg, mi=0, z0b=None, z1b=None):
    """caixa radial no ângulo g: de off0 a off1, largura tangencial larg, alturas z0..z1 (em off0) e z0b..z1b (em off1)"""
    z0b = z0 if z0b is None else z0b
    z1b = z1 if z1b is None else z1b
    t = tangente_arco(a, b, g) * (larg / 2)
    p0, p1 = ponto_arco(a, b, g, off0), ponto_arco(a, b, g, off1)
    cs = [(p0 - t, z0, z1), (p0 + t, z0, z1), (p1 + t, z0b, z1b), (p1 - t, z0b, z1b)]
    base = [bm.verts.new((c.x, c.y, zb)) for c, zb, zt in cs]
    topo = [bm.verts.new((c.x, c.y, zt)) for c, zb, zt in cs]
    f = bm.faces.new(list(reversed(base))); f.material_index = mi
    f = bm.faces.new(topo); f.material_index = mi
    for i in range(4):
        f = bm.faces.new([base[i], base[(i + 1) % 4], topo[(i + 1) % 4], topo[i]]); f.material_index = mi

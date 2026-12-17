# Peças da BMX do Digo (só para ver no Blender; o Unity anima a própria BMX com Bicicleta.cs): pedivela e coroa giram θ,
# pedais andam nivelados, rodas e cubo 2θ (igual ao pedalar do jogador). Repouso SEMPRE do "repouso" gravado na peça.
# Selim: desce pelo eixo do tubo (como o selim_pelo_tubo_bmx do jogador, ao contrário) até a altura pedida.
import bpy, math
from mathutils import Matrix, Vector

BR = bpy.data.objects["BMX_Azul"]
ESC = 1.00                                                                       # BMX do Digo em tamanho real
from mathutils import Matrix as _M
BR.matrix_world = _M.Diagonal((ESC, ESC, ESC, 1))
PECAS = {o.name: o for o in BR.children}
CENTRO = Vector((0, 0.001, 0.2955))
BB = Vector((0, 0.001, 0.2955)); TOPO = Vector((0, 0.10, 0.585)); D = (TOPO - BB).normalized()


def M0(n):
    o = PECAS[n]; return BR.matrix_world @ Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])


def _centro_roda(n):
    cs = [M0(n) @ Vector(c) for c in PECAS[n].bound_box]; return sum(cs, Vector()) / 8


def _rep(n):
    o = PECAS[n]
    k = "repouso_digo" if "repouso_digo" in o else "repouso"
    return Matrix([o[k][i * 4:i * 4 + 4] for i in range(4)])          # no espaço da BMX (sem escala nem inclinação)


def _centro_local(n):
    m = _rep(n); cs = [m @ Vector(c) for c in PECAS[n].bound_box]; return sum(cs, Vector()) / 8


def colocar(th, inclina=0.0):
    """tudo no espaço DA BIKE (o giro do pedivela/rodas é em volta do eixo x DELA) e depois a bike inteira vai para o
    mundo com escala e inclinação — assim nada se solta quando ela deita"""
    BR.matrix_world = _M.Rotation(math.radians(inclina), 4, 'Y') @ _M.Diagonal((ESC, ESC, ESC, 1))
    W = BR.matrix_world
    rot = Matrix.Translation(CENTRO) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-CENTRO)
    cr = {"Back": _centro_local("Back Wheel"), "Front": _centro_local("Front Wheel")}
    for n, o in PECAS.items():
        m = _rep(n)
        if n.startswith(("Crankset", "Dental")): loc = rot @ m
        elif n.startswith("Pedal"):
            ctr = _centro_local(n); loc = m.copy(); loc.translation = m.translation + (rot @ ctr - ctr)
        elif "Wheel" in n or n.startswith("Hear"):
            c = cr["Back"] if (n.startswith("Back") or n.startswith("Hear")) else cr["Front"]
            loc = Matrix.Translation(c) @ Matrix.Rotation(2 * th, 4, 'X') @ Matrix.Translation(-c) @ m
        else: loc = m
        o.matrix_world = W @ loc


def selim_desce(dz):
    """desce o selim dz (m, na vertical) pelo eixo do tubo; o canote (Iron Bar) encurta junto. Grava em 'repouso_digo'."""
    t = dz / D.z
    for n, o in PECAS.items():
        if not n.startswith(("Seat", "Iron Bar")): continue
        m = Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])     # espaço da bike
        if n.startswith("Seat"):
            novo = Matrix.Translation(-D * t) @ m
        else:
            pts = [m @ v.co for v in o.data.vertices]
            proj = [(p - TOPO).dot(D) for p in pts]; base = TOPO + D * min(proj); L = max(proj) - min(proj)
            s = max(0.05, (L - t) / L)
            S = Matrix.Identity(3) + (s - 1) * Matrix(((D.x * D.x, D.x * D.y, D.x * D.z), (D.y * D.x, D.y * D.y, D.y * D.z), (D.z * D.x, D.z * D.y, D.z * D.z)))
            novo = Matrix.Translation(base) @ S.to_4x4() @ Matrix.Translation(-base) @ m
        o["repouso_digo"] = [v for linha in novo for v in linha]
        o.matrix_world = BR.matrix_world @ novo
    return -D * t

# Caixas (bounds) dos nós de um .glb no referencial do glTF, pela min/max dos accessors POSITION e as matrizes dos nós.
# Uso: python glb_caixas.py arquivo.glb
import json, struct, sys, math
d = open(sys.argv[1], "rb").read()
n = struct.unpack_from("<I", d, 12)[0]; g = json.loads(d[20:20+n])
def mat(nd):
    if "matrix" in nd: m = nd["matrix"]; return [[m[c*4+r] for c in range(4)] for r in range(4)]
    t = nd.get("translation", [0,0,0]); q = nd.get("rotation", [0,0,0,1]); s = nd.get("scale", [1,1,1])
    x,y,z,w = q
    R = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],[2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],[2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]
    return [[R[r][0]*s[0], R[r][1]*s[1], R[r][2]*s[2], t[r]] for r in range(3)] + [[0,0,0,1]]
def mul(a,b): return [[sum(a[r][k]*b[k][c] for k in range(4)) for c in range(4)] for r in range(4)]
def ap(m,p): return [sum(m[r][k]*p[k] for k in range(3)) + m[r][3] for r in range(3)]
out = {}
def walk(i, pm, top):
    nd = g["nodes"][i]; m = mul(pm, mat(nd)); nm = nd.get("name", str(i))
    t = top or nm
    if "mesh" in nd:
        for pr in g["meshes"][nd["mesh"]]["primitives"]:
            a = g["accessors"][pr["attributes"]["POSITION"]]; mn, mx = a["min"], a["max"]
            for k in range(8):
                p = ap(m, [mx[0] if k&1 else mn[0], mx[1] if k&2 else mn[1], mx[2] if k&4 else mn[2]])
                b = out.setdefault(t, [[1e9]*3, [-1e9]*3])
                for j in range(3): b[0][j] = min(b[0][j], p[j]); b[1][j] = max(b[1][j], p[j])
    for c in nd.get("children", []): walk(c, m, t if top else None if False else (t if top else None) or nm if pm is not I else None)
I = [[1,0,0,0],[0,1,0,0],[0,0,1,0],[0,0,0,1]]
for r in g["scenes"][g.get("scene",0)]["nodes"]:
    nd = g["nodes"][r]
    # raiz: cada filho direto vira um grupo
    m = mat(nd)
    if "mesh" in nd: walk(r, I, nd.get("name"))
    for c in nd.get("children", []): walk(c, m, g["nodes"][c].get("name"))
for k, (mn, mx) in sorted(out.items()):
    # Unity (glTFast): x -> -x
    print(f"{k:28s} unity x[{-mx[0]:7.3f},{-mn[0]:7.3f}] y[{mn[1]:6.3f},{mx[1]:6.3f}] z[{mn[2]:7.3f},{mx[2]:7.3f}]")

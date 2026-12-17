# API dos prédios (03/10/2026): tudo lido do próprio Blender, nada de JSON externo.
# Uso dentro de um script da fila:  exec(open(r"...\tools\predio_api.py", encoding="utf-8").read())
import bpy, json, math
from mathutils import Vector, Matrix


def predios():
    """lista de dicts: nome, e (Empty raiz), col, x0 x1 y0 y1 (planta), piso, topo, blocos (cubóides locais)"""
    out = []
    casas = bpy.data.collections.get("Casas")
    if not casas: return out
    for col in casas.children:
        e = next((o for o in col.objects if o.type == 'EMPTY' and o.get("planta_x0") is not None), None)
        if not e: continue
        out.append(dict(nome=col.name, e=e, col=col, x0=e["planta_x0"], x1=e["planta_x1"], y0=e["planta_y0"], y1=e["planta_y1"],
                        piso=e["piso"], topo=e["topo"], blocos=json.loads(e["blocos_json"])))
    return out


def mover_predio(p, dx, dy, dz=0.0):
    """move o prédio inteiro (Empty + filhos) e atualiza planta/blocos nas propriedades"""
    e = p["e"]; mw = e.matrix_world.copy(); mw.translation += Vector((dx, dy, dz)); e.matrix_world = mw
    e["planta_x0"] += dx; e["planta_x1"] += dx; e["planta_y0"] += dy; e["planta_y1"] += dy; e["piso"] += dz; e["topo"] += dz
    bl = json.loads(e["blocos_json"])
    for b in bl: b["x"] += dx; b["z"] += dy; b["y"] += dz
    e["blocos_json"] = json.dumps(bl)
    for k in ("x0", "x1"): p[k] += dx
    for k in ("y0", "y1"): p[k] += dy
    p["piso"] += dz; p["topo"] += dz; p["blocos"] = bl


def todos_blocos():
    """cubóides de colisão de todos os prédios (coordenadas atuais)"""
    return [b for p in predios() for b in p["blocos"]]


def dentro_de_predio(x, y, margem=0.0, z=None):
    for b in todos_blocos():
        if z is not None and (z < b["y"] - b["sy"] / 2 - 0.2 or z > b["y"] + b["sy"] / 2): continue
        a = math.radians(b["yaw"]); dx, dz = x - b["x"], y - b["z"]
        lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        if abs(lx) <= b["sx"] / 2 + margem and abs(lz) <= b["sz"] / 2 + margem: return b
    return None


def exportar_blocos_json(caminho):
    """gera o blocos_colisao.json a partir das propriedades (só para ferramentas antigas / Unity)"""
    import os
    atual = {b["n"]: b for b in json.load(open(caminho, encoding="utf-8-sig"))} if os.path.exists(caminho) else {}
    atual.update({b["n"]: b for b in todos_blocos()})          # blocos de escadas/carros/muros ficam; os dos prédios são atualizados
    json.dump(list(atual.values()), open(caminho, "w", encoding="utf-8"), indent=0)
    return len(atual)

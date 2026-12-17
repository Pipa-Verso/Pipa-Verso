"""Prova offline no asset relido. Executar com python -B validar_exato.py."""
import hashlib
import json
import sys
from collections import defaultdict
from pathlib import Path

import numpy as np
import shapely as sh

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import tampar_lajes_asset as gen
import verificar_asset_t2 as check

BACKUP = HERE.parent / "antes/Vila_Casas_antes_integracao.asset"
NEW = HERE / "Vila_Casas_T2_exato.asset"


def surface(mesh, y, both=False):
    # Incluir até as faces finas de contorno. Usar os três vértices, sem buffer.
    p = mesh.pos()[np.vstack([mesh.tris(i) for i in range(len(mesh.subs))])]
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
    up = abs(n[:, 1]) if both else n[:, 1]
    mask = (up > 0.98 * np.linalg.norm(n, axis=1)) & (abs(p[:, :, 1] - y).max(axis=1) < .006)
    return sh.union_all(sh.polygons(p[mask][:, :, [0, 2]]))


def samples(region, gap):
    x, z, xmax, zmax = region.bounds
    xx, zz = np.meshgrid(np.arange(x+.125, xmax, .25), np.arange(z+.125, zmax, .25))
    grid = sh.points(xx.ravel(), zz.ravel())
    grid = grid[sh.contains(region, grid)]
    edges = []
    for p in sh.get_parts(gap):
        for a, b in zip(p.exterior.coords, list(p.exterior.coords)[1:]):
            vec = np.subtract(b, a)
            length = np.linalg.norm(vec)
            if length < .001:
                continue
            normal = np.array([-vec[1], vec[0]]) / length
            for t in np.arange(.025, length, .05):
                for offset in (-.0019, -.001, -.0001, .0001, .001, .0019):
                    edges.append(a + vec * (t / length) + normal * offset)
    points = sh.points(edges)
    return grid, points[sh.contains(region, points)]


def main():
    parser = gen.parser_module()
    paths = [BACKUP, gen.DEFAULT_ASSET, NEW]
    hashes = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in paths}
    assert hashes[BACKUP.name] == "b753a8f50e011024f3229b08eddbc34116134034abd6e350e422cae8a5daa661"
    before, current, candidate = [check.meshes(p, parser) for p in paths]
    levels = defaultdict(list)
    for r in json.loads((HERE / "pecas_antes.json").read_bytes()):
        if r["cubo"] and r["malha"] not in gen.TARGET_EXCLUDED:
            levels[r["malha"], r["yb"], r["yt"]].append(sh.Point(r["c"]))
    names = {k for k, _, _ in levels}
    assert len(names) == 33 and before.keys() == candidate.keys()
    old_count = added = 0
    for k, (fid, doc, m) in before.items():
        new_id, new_doc, n = candidate[k]
        assert fid == new_id
        if k not in names:
            assert doc == new_doc, k
            continue
        assert m.chans == n.chans and len(m.subs) == len(n.subs)
        for s, data in m.streams.items():
            assert np.array_equal(data, n.streams[s][:m.nv]), k
        for i in range(len(m.subs)):
            old, new = m.tris(i), n.tris(i)
            assert np.array_equal(old, new[:len(old)]), k
            extra = n.pos()[new[len(old):]]
            normals = np.cross(extra[:, 1]-extra[:, 0], extra[:, 2]-extra[:, 0])
            assert np.all(normals[:, 1] > 1e-8) and np.all(normals[:, [0, 2]] == 0), k
            old_count += len(old)
            added += len(extra)
    rows = []
    for (k, yb, yt), centers in levels.items():
        base = surface(before[k][2], yb, True)
        original, now, after = [surface(d[k][2], yt) for d in (before, current, candidate)]
        gaps = base - original
        parts = list(sh.get_parts(gaps))
        chosen = [min(parts, key=c.distance) for c in centers]
        assert all(p.covers(c) for p, c in zip(chosen, centers)), k
        target = sh.union_all(chosen)
        if k == "Casa_G123_Laje_s":
            target = gaps
            diagonal = []
            for i in range(76):
                x, z = 67.5 + 5.3*i/75, 48.5 + 5.3*i/75
                pt = sh.Point(x, z)
                diagonal.append(dict(i=i, x=x, z=z, atual=now.covers(pt), candidato=after.covers(pt)))
            assert [d["i"] for d in diagonal if not d["atual"]] == [24, 25, 26]
            assert all(d["candidato"] for d in diagonal)
        region = (base & original) | target
        grid, edges = samples(region, target)
        outside = gaps - target
        row = dict(malha=k, y=yt, alvo_m2=target.area, falta_atual_m2=(target-now).area,
                   falta_nova_m2=(target-after).area, fora_alvo_m2=outside.area,
                   fora_alvo_coberto_m2=(outside & after).area,
                   fora_base_novo_m2=(after - (original | base)).area,
                   outros_vaos=[dict(area=p.area, centro=list(p.centroid.coords[0]))
                                for p in sh.get_parts(outside) if p.area > 1e-10])
        for label, points in (("grade", grid), ("bordas", edges)):
            row[label] = len(points)
            for phase, roof in (("atual", now), ("novo", after)):
                row[label+"_"+phase+"_falhas"] = int(sum(~sh.covers(roof, points)))
            assert not row[label+"_novo_falhas"], row
        assert row["falta_nova_m2"] < 1e-9 and row["fora_alvo_coberto_m2"] < 5e-5, row
        rows.append(row)
    totals = {key: sum(row[key] for row in rows) for key in rows[0]
              if key not in ("malha", "y", "outros_vaos")}
    print(json.dumps(dict(sha256=hashes, inalteradas=len(before)-len(names), originais=old_count,
                          adicionados=added, totais=totals, niveis=rows, diagonal=diagonal), indent=2))


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Repara no asset Unity as 35 áreas de topo identificadas pelo analisador T2.

Trabalha apenas em uma cópia indicada por --output. Usa o parser/gravador existente
de T03b e a lista pecas.json gerada pelo analisador geométrico T2. Não inicializa
Unity nem Blender.
"""
from __future__ import annotations

import argparse
import importlib.util
import itertools
import json
import re
import sys
from collections import defaultdict
from pathlib import Path

import numpy as np
from shapely import constrained_delaunay_triangles
from shapely.geometry import Polygon
from shapely.ops import unary_union


ROOT = Path(__file__).resolve().parents[3]
PARSER = ROOT / "tools/pedidos_2026-11-26/t03b_parciais/malha.py"
DEFAULT_ASSET = ROOT / "PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Casas.asset"
DEFAULT_PECAS = Path(__file__).resolve().parent / "analise/pecas.json"
TARGET_EXCLUDED = {"Casa_G122_Laje_s"}  # a cena usa outra malha para G122
VERTEX_TOL = 2e-4
MATCH_AREA_TOL = 0.20
MATCH_CENTROID_TOL = 0.15


def parser_module():
    spec = importlib.util.spec_from_file_location("t2_malha", PARSER)
    mod = importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(mod)
    return mod


def level_union(mesh, direction: int, y_level: float):
    pieces = []
    source = []
    positions = mesh.pos()
    for si in range(len(mesh.subs)):
        tris = mesh.tris(si)
        if not len(tris):
            continue
        pts = positions[tris]
        normals = np.cross(pts[:, 1] - pts[:, 0], pts[:, 2] - pts[:, 0])
        lengths = np.linalg.norm(normals, axis=1)
        valid = (lengths > 2e-5) & (direction * normals[:, 1] / np.maximum(lengths, 1e-12) > 0.98)
        ys = pts[:, :, 1].mean(axis=1)
        valid &= np.abs(ys - y_level) < 0.006
        for ti in np.flatnonzero(valid):
            tri = tris[ti]
            poly = Polygon(pts[ti][:, (0, 2)]).buffer(0)
            if poly.area > 1e-7:
                pieces.append(poly)
                source.append((si, tri))
    return (unary_union(pieces) if pieces else Polygon()), source


def top_submesh(mesh, hole: Polygon, y_level: float):
    ranked = []
    positions = mesh.pos()
    for si in range(len(mesh.subs)):
        polys = []
        tris = mesh.tris(si)
        for tri in tris:
            pts = positions[tri]
            normal = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            length = np.linalg.norm(normal)
            if length < 2e-5 or normal[1] / length <= 0.98 or abs(pts[:, 1].mean() - y_level) >= 0.006:
                continue
            polys.append(Polygon(pts[:, (0, 2)]).buffer(0))
        if polys:
            surface = unary_union(polys)
            score = hole.boundary.buffer(0.015).intersection(surface).length
            if score > 0:
                ranked.append((score, si))
    ranked.sort(reverse=True)
    if not ranked or (len(ranked) > 1 and abs(ranked[0][0] - ranked[1][0]) < 1e-6):
        raise ValueError(f"submesh superior ambígua/ausente para {mesh.nome}, y={y_level}")
    return ranked[0][1]


def find_source_weights(mesh, x: float, z: float, y_bottom: float):
    positions = mesh.pos()
    point = np.array([x, z], dtype=np.float64)
    for si in range(len(mesh.subs)):
        tris = mesh.tris(si)
        for tri in tris:
            p = positions[tri]
            if np.max(np.abs(p[:, 1] - y_bottom)) > 0.006:
                continue
            a, b, c = p[:, (0, 2)]
            den = (b[1]-c[1])*(a[0]-c[0]) + (c[0]-b[0])*(a[1]-c[1])
            if abs(den) < 1e-12:
                continue
            w0 = ((b[1]-c[1])*(point[0]-c[0]) + (c[0]-b[0])*(point[1]-c[1])) / den
            w1 = ((c[1]-a[1])*(point[0]-c[0]) + (a[0]-c[0])*(point[1]-c[1])) / den
            w2 = 1.0-w0-w1
            if min(w0,w1,w2) >= -2e-5 and max(w0,w1,w2) <= 1.00002:
                return (int(tri[0]), int(tri[1]), int(tri[2]), float(w0), float(w1), float(w2))
    raise ValueError(f"nenhum triângulo de base contém o ponto: {mesh.nome} ({x:.6f},{z:.6f}), y={y_bottom}")


def extract_holes(mesh, records):
    by_level = defaultdict(list)
    for rec in records:
        by_level[(round(float(rec["yb"]), 2), round(float(rec["yt"]), 2))].append(rec)
    result = []
    for (yb, yt), expected in by_level.items():
        bottom_down, _ = level_union(mesh, -1, yb)
        bottom_up, _ = level_union(mesh, 1, yb)
        bottom = unary_union([bottom_down, bottom_up])
        top, _ = level_union(mesh, 1, yt)
        # O buffer reproduz apenas as sementes do catálogo, nunca a fronteira gravada.
        exact = bottom.difference(top)
        gaps = [p for p in getattr(exact, "geoms", [exact]) if p.area > 0]
        selected = {}
        holes = bottom.difference(top.buffer(0.002))
        components = [g for g in getattr(holes, "geoms", [holes]) if g.geom_type == "Polygon" and g.area > 0.2]
        unused = set(range(len(components)))
        for rec in expected:
            cx, cz = map(float, rec["c"])
            candidates = []
            for idx in unused:
                poly = components[idx]
                area_error = abs(poly.area - float(rec["area"]))
                # The analyzer's c is the area centroid; compare it directly.
                center_error = ((poly.centroid.x-cx)**2 + (poly.centroid.y-cz)**2)**0.5
                if area_error <= MATCH_AREA_TOL and center_error <= MATCH_CENTROID_TOL:
                    candidates.append((area_error, center_error, idx))
            if len(candidates) != 1:
                resumo = [(round(g.area, 4), round(g.centroid.x, 4), round(g.centroid.y, 4)) for g in components]
                raise ValueError(f"componente de vão não identificado univocamente: {mesh.nome}, c={rec['c']}, área={rec['area']}, componentes={resumo}")
            idx = candidates[0][2]
            unused.remove(idx)
            seed = components[idx]
            matches = [i for i, p in enumerate(gaps) if p.covers(seed.representative_point())]
            if len(matches) != 1 or seed.difference(gaps[matches[0]]).area > 1e-8:
                raise ValueError(f"semente sem vão exato único: {mesh.nome}")
            # Dois registros podem pertencer ao mesmo vão sem o buffer (G123).
            selected[matches[0]] = rec
        if mesh.nome == "Casa_G123_Laje_s" and (yb, yt) == (5.6, 5.78):
            # Dois blocos contínuos sem abertura. Inclui canto e borda externa.
            for i, p in enumerate(gaps):
                if i not in selected:
                    if p.area > 0.006:
                        raise ValueError("vão adicional inesperado na G123")
                    selected[i] = expected[0]
        result.extend((rec, gaps[i]) for i, rec in selected.items())
    return result


def float_choices(value):
    # Interseções calculadas em double podem cair entre dois floats do asset.
    nearest = np.float32(value)
    if float(nearest) == value:
        return [value]
    direction = np.float32(np.inf if value > float(nearest) else -np.inf)
    return [float(nearest), float(np.nextafter(nearest, direction))]


def triangulated_patch(poly: Polygon):
    # Fixar vértices originais. Nas interseções escolher o arredondamento
    # representável que minimiza primeiro o vazio e depois o excesso.
    if poly.interiors:
        raise ValueError("vão T2 com anel interno inesperado")
    choices = [list(itertools.product(float_choices(x), float_choices(z)))
               for x, z in list(poly.simplify(0).exterior.coords)[:-1]]
    options = (Polygon(points) for points in itertools.product(*choices))
    simple = min((p for p in options if p.is_valid),
                 key=lambda p: (poly.difference(p).area, p.difference(poly).area))
    # Uma ponta aguda pode ficar entre floats dos dois lados da aresta.
    # Nesse caso usar dois cantos da célula float32 que contém a interseção.
    if poly.difference(simple).area > 1e-12:
        points = list(simple.exterior.coords)[:-1]
        for i, corners in enumerate(choices):
            for pair in itertools.permutations(corners, 2):
                candidate = Polygon(points[:i] + list(pair) + points[i+1:])
                if candidate.is_valid and poly.difference(candidate).area <= 1e-12:
                    if poly.difference(simple).area > 1e-12 or candidate.area < simple.area:
                        simple = candidate
    if simple.symmetric_difference(poly).area > 0.00005:
        raise ValueError("erro excessivo ao converter fronteira para float32")
    simple = simple.simplify(0)
    result = constrained_delaunay_triangles(simple)
    tris = [t for t in result.geoms if t.area > 1e-8]
    area = sum(t.area for t in tris)
    if abs(area - simple.area) > 1e-8 or poly.difference(unary_union(tris)).area > 1e-10:
        raise ValueError(f"triangulação incompleta: área do vão={simple.area}, cobertura={area}")
    return tris


def add_patch(mesh, items):
    new_vertices = []
    new_tris = defaultdict(list)
    channels = mesh.chans
    pos_channel = channels[0]
    normal_channel = next((c for c in channels if c[3] and (c[3] & 0xF) >= 3 and c[1] != pos_channel[1]), None)
    if normal_channel is None:
        raise ValueError(f"malha sem canal de normal compatível: {mesh.nome}")
    appended_by_source = {}
    appended_xyz = {}
    base_positions = mesh.pos()

    for rec, poly in items:
        yb, yt = float(rec["yb"]), float(rec["yt"])
        si = top_submesh(mesh, poly, yt)
        point_to_index = {}
        for tri_poly in triangulated_patch(poly):
            coords = list(tri_poly.exterior.coords)[:-1]
            if len(coords) != 3:
                raise ValueError("triangulação retornou face não triangular")
            # Shapely orienta CCW em XZ; invertendo obtemos normal +Y no sistema Unity.
            signed = sum(coords[i][0] * coords[(i+1)%3][1] - coords[(i+1)%3][0] * coords[i][1] for i in range(3))
            if signed > 0:
                coords.reverse()
            face = []
            for x, z in coords:
                key = (x, z, yt)
                if key not in point_to_index:
                    source = find_source_weights(mesh, x, z, yb)
                    source_key = key
                    if source_key not in appended_by_source:
                        appended_by_source[source_key] = mesh.nv + len(new_vertices)
                        new_vertices.append(source)
                        appended_xyz[appended_by_source[source_key]] = (float(x), yt, float(z))
                    point_to_index[key] = appended_by_source[source_key]
                face.append(point_to_index[key])
            new_tris[si].append(face)

    if not new_vertices:
        return 0, 0
    added_faces = sum(len(t) for t in new_tris.values())
    additions = {si: np.vstack([mesh.tris(si), np.asarray(tris, dtype=np.int64)]) for si, tris in new_tris.items()}
    # Preserva as submalhas sem adição e atualiza apenas as afetadas.
    text = mesh.gravar(new_vertices, additions)
    mesh.c = text
    mesh.nv += len(new_vertices)

    # Recarrega buffers serializados para ajustar posição e normal dos vértices recém-criados.
    # gravar() mantém os canais existentes; aqui só escrevemos os canais de posição/normal.
    data_match = re.search(r"m_VertexData:", mesh.c)
    vd = mesh.c[data_match.start():]
    raw_match = re.search(r"_typelessdata: ?([0-9a-f]*)", vd)
    blob = bytearray.fromhex(raw_match.group(1))
    stride_by_stream = {}
    sizes = {0:4, 1:2, 2:1, 3:1, 4:2, 5:2, 6:1, 7:1, 8:2, 9:2, 10:4, 11:4}
    for stream, offset, fmt, dim in mesh.chans:
        if dim:
            stride_by_stream[stream] = max(stride_by_stream.get(stream, 0), offset + sizes[fmt] * (dim & 0xF))
    stream_offsets = {}
    offset = 0
    for stream in sorted(stride_by_stream):
        stream_offsets[stream] = offset
        offset = (offset + stride_by_stream[stream] * mesh.nv + 15) // 16 * 16
    for local_i, spec in enumerate(new_vertices):
        dest_i = (mesh.nv - len(new_vertices)) + local_i
        xyz = appended_xyz[dest_i]
        for channel, value in ((pos_channel, np.asarray(xyz, dtype=np.float32)),
                               (normal_channel, np.array([0.0, 1.0, 0.0] + ([0.0] if (normal_channel[3] & 0xF) > 3 else []), dtype=np.float32))):
            stream, channel_offset, fmt, dim = channel
            byte_start = stream_offsets[stream] + dest_i * stride_by_stream[stream] + channel_offset
            blob[byte_start:byte_start + 4 * (dim & 0xF)] = value[:dim & 0xF].tobytes()
    mesh.c = mesh.c[:data_match.start() + raw_match.start(1)] + blob.hex() + mesh.c[data_match.start() + raw_match.end(1):]
    return len(new_vertices), added_faces


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--asset", type=Path, default=DEFAULT_ASSET)
    ap.add_argument("--output", type=Path, required=True)
    ap.add_argument("--pecas", type=Path, default=DEFAULT_PECAS)
    args = ap.parse_args()
    args.asset = args.asset.resolve(); args.output = args.output.resolve(); args.pecas = args.pecas.resolve()
    if args.asset == args.output:
        raise SystemExit("recusado: output deve ser cópia separada do asset de origem")

    records = [r for r in json.loads(args.pecas.read_text(encoding="utf-8")) if r.get("cubo") and r["malha"] not in TARGET_EXCLUDED]
    expected_meshes = sorted({r["malha"] for r in records})
    if len(records) != 35 or len(expected_meshes) != 33:
        raise SystemExit(f"lista de entrada inesperada: {len(records)} regiões / {len(expected_meshes)} malhas")
    grouped = defaultdict(list)
    for rec in records:
        grouped[rec["malha"]].append(rec)

    parser = parser_module()
    text = args.asset.read_bytes().decode("utf-8", errors="replace")
    docs = parser.indice_docs(text)
    by_name = {}
    for fid, (start, end) in docs.items():
        chunk = text[start:end]
        name_match = re.search(r"m_Name: (.*)", chunk)
        if name_match:
            by_name[name_match.group(1).strip()] = (fid, start, end, chunk)
    missing = sorted(set(expected_meshes) - set(by_name))
    if missing:
        raise SystemExit(f"malhas ausentes no asset: {missing}")

    reports = []
    replacements = []
    for name in expected_meshes:
        fid, start, end, chunk = by_name[name]
        mesh = parser.Malha(chunk)
        patches = extract_holes(mesh, grouped[name])
        triangles_before = sum(len(mesh.tris(si)) for si in range(len(mesh.subs)))
        added_vertices, added_faces = add_patch(mesh, patches)
        replacements.append((start, end, mesh.c))
        reports.append({"mesh":name,"fileID":fid,"areas":len(patches),"added_faces":added_faces,
                        "area_m2":round(sum(poly.area for _,poly in patches),5),
                        "triangles_before":triangles_before,
                        "triangles_added":added_faces,
                        "vertices_added":added_vertices})

    for start, end, replacement in sorted(replacements, reverse=True):
        text = text[:start] + replacement + text[end:]
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(text.encode("utf-8"))
    print(json.dumps({"input":str(args.asset),"output":str(args.output),"regions":len(records),"meshes":len(reports),"patches":reports},indent=2))


if __name__ == "__main__":
    main()

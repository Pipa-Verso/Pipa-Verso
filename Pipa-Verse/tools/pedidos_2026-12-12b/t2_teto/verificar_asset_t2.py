#!/usr/bin/env python3
"""Verificações estruturais offline do asset candidato T2 (sem Unity/Blender)."""
from __future__ import annotations

import argparse
import importlib.util
import json
import re
from pathlib import Path

import numpy as np


ROOT = Path(__file__).resolve().parents[3]
PARSER = ROOT / "tools/pedidos_2026-11-26/t03b_parciais/malha.py"
EXCLUDED = {"Casa_G122_Laje_s"}


def load_parser():
    spec = importlib.util.spec_from_file_location("t2_mesh_reader", PARSER)
    module = importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(module)
    return module


def meshes(path, parser):
    text = path.read_bytes().decode("utf-8", errors="replace")
    result = {}
    for fid, (start, end) in parser.indice_docs(text).items():
        chunk = text[start:end]
        match = re.search(r"m_Name: (.*)", chunk)
        if match:
            result[match.group(1).strip()] = (fid, chunk, parser.Malha(chunk))
    return result


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--before", type=Path, required=True)
    ap.add_argument("--after", type=Path, required=True)
    ap.add_argument("--pecas-before", type=Path, required=True)
    ap.add_argument("--pecas-after", type=Path, required=True)
    args = ap.parse_args()
    parser = load_parser()
    before, after = meshes(args.before, parser), meshes(args.after, parser)
    assert before.keys() == after.keys(), "lista de malhas alterada"
    records = [r for r in json.loads(args.pecas_before.read_text(encoding="utf-8")) if r.get("cubo") and r["malha"] not in EXCLUDED]
    targets = sorted({r["malha"] for r in records})
    assert len(records) == 35 and len(targets) == 33, (len(records), len(targets))
    untouched = set(before) - set(targets)
    unchanged = [name for name in untouched if before[name][1] != after[name][1]]
    assert not unchanged, f"documentos Mesh fora do escopo mudaram: {unchanged}"

    total_before = total_added = 0
    per_mesh = []
    for name in targets:
        old, new = before[name][2], after[name][2]
        old_count = sum(len(old.tris(si)) for si in range(len(old.subs)))
        new_count = sum(len(new.tris(si)) for si in range(len(new.subs)))
        added = new_count - old_count
        assert added > 0, f"sem faces novas: {name}"
        for si in range(len(old.subs)):
            old_tri, new_tri = old.tris(si), new.tris(si)
            assert np.array_equal(new_tri[:len(old_tri)], old_tri), f"triângulos antigos mudaram em {name}/{si}"
            extra = new_tri[len(old_tri):]
            if not len(extra):
                continue
            p = new.pos()[extra]
            n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
            ln = np.linalg.norm(n, axis=1)
            assert np.all(ln > 1e-8) and np.all(n[:, 1] / ln > 0.999), f"face nova degenerada/normal para baixo: {name}"
            levels = {round(float(r["yt"]), 2) for r in records if r["malha"] == name}
            assert np.all(np.min(np.abs(p[:, :, 1, None] - np.array(sorted(levels))[None, None, :]), axis=2) < 0.002), f"face nova fora da cota prevista: {name}"
        total_before += old_count
        total_added += added
        per_mesh.append((name, old_count, added))

    remaining = [r for r in json.loads(args.pecas_after.read_text(encoding="utf-8")) if r.get("cubo") and r["malha"] not in EXCLUDED]
    assert not remaining, f"o analisador ainda encontra regiões-alvo: {remaining}"
    print(f"PASS: {len(targets)} malhas alvo, {len(records)} regiões corrigidas")
    print(f"PASS: {len(untouched)} outros documentos Mesh byte a byte idênticos")
    print("PASS: triângulos anteriores preservados; faces novas não degeneradas, orientadas para cima e nas cotas-alvo")
    print(f"PASS: acréscimo agregado {total_added}/{total_before} triângulos ({100*total_added/total_before:.3f}%)")
    print("Diferença por malha:")
    for row in per_mesh:
        print(f"  {row[0]}: {row[1]} +{row[2]}")


if __name__ == "__main__":
    main()

"""Auditoria estática T2. Lê YAML do projeto e emite JSON em stdout."""
import hashlib
import json
import re
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
PV = HERE.parents[2] / "PipaVerse-Unity63/Assets/PipaVerse"
ASSET = PV / "Cenario/ReeloCity/Malhas/Vila_Casas.asset"
SECTORS = PV / "Gerado/Cidade/Setores"
# Instâncias adicionais observadas na origem. Exigir a mesma associação nos anéis.
SHARED = {"Casa_T09_4_Laje": "Casa_G78_Laje", "Casa_T09_6_Laje": "Casa_G105_Laje"}
HEADER = re.compile(rb"--- !u!(\d+) &(-?\d+)\r?\n")
REF = re.compile(rb"  m_Mesh: \{fileID: (-?\d+), guid: (\w+), type: (\d+)\}")


def documents(data, kinds):
    previous = None
    for match in HEADER.finditer(data):
        if previous and previous[1] in kinds:
            start, kind, fid = previous
            yield kind, fid, data[start:match.start()]
        previous = match.end(), int(match[1]), int(match[2])
    if previous and previous[1] in kinds:
        start, kind, fid = previous
        yield kind, fid, data[start:]


def field(doc, key):
    match = re.search(rb"(?m)^  " + key + rb": ([^\r\n]*)", doc)
    return match[1].decode() if match else None


def targets():
    # O levantamento anterior define o escopo, nunca os IDs ou resultados.
    records = json.loads((HERE / "evidencias_codex/pecas_antes.json").read_bytes())
    names = [r["malha"] for r in records if r.get("cubo") and r["malha"] != "Casa_G122_Laje_s"]
    if len(names) != 35 or len(set(names)) != 33:
        raise ValueError("Escopo T2 inesperado")
    guid = re.search(rb"(?m)^guid: (\w+)", ASSET.with_suffix(".asset.meta").read_bytes())[1]
    data = ASSET.read_bytes()
    refs = {}
    for _, fid, doc in documents(data, {43}):
        name = field(doc, b"m_Name")
        if name in names:
            key = name.removesuffix("_s")
            if key in refs:
                raise ValueError(f"Malha duplicada: {name}")
            refs[key] = (fid, guid.decode(), 2)
    if len(set(refs.values())) != 33:
        raise ValueError(f"Malhas ausentes ou IDs duplicados: {set(names) - {k+'_s' for k in refs}}")
    refs.update({alias: refs[source] for alias, source in SHARED.items()})
    return refs, hashlib.sha256(data).hexdigest()


def inspect(path, ring, refs):
    data = path.read_bytes()
    if not data.startswith(b"%YAML"):
        raise ValueError(f"Cena sem YAML: {path}")
    if b"Casa_G" not in data and next(iter(refs.values()))[1].encode() not in data:
        return
    objects, components = {}, {}
    reverse = {v: k for k, v in refs.items()}
    for kind, fid, doc in documents(data, {1, 23, 33, 64}):
        if kind == 1:
            objects[fid] = doc
            continue
        match = REF.search(doc)
        mesh = (int(match[1]), match[2].decode(), int(match[3])) if match else None
        components[fid] = kind, field(doc, b"m_GameObject"), mesh, doc

    for oid, obj in objects.items():
        name = field(obj, b"m_Name") or ""
        key = name.removesuffix("_medio")
        ids = [int(i) for i in re.findall(rb"component: \{fileID: (-?\d+)\}", obj)]
        parts = [components[i] for i in ids if i in components]
        if key not in refs and not any(p[2] in reverse for p in parts):
            continue
        errors = []
        if key not in refs or name != key + ("_medio" if ring == "Medio" else ""):
            errors.append("nome inesperado")
        if field(obj, b"m_IsActive") != "1":
            errors.append("objeto inativo localmente")
        if any(owner != f"{{fileID: {oid}}}" for _, owner, _, _ in parts):
            errors.append("m_GameObject divergente")
        filters = [mesh for k, _, mesh, _ in parts if k == 33]
        renderers = [field(d, b"m_Enabled") for k, _, _, d in parts if k == 23]
        colliders = [mesh for k, _, mesh, _ in parts if k == 64]
        if filters != [refs.get(key)] or key not in refs:
            errors.append("MeshFilter ausente, duplicado ou divergente")
        if renderers != ["1"]:
            errors.append("MeshRenderer ausente, duplicado ou desativado")
        if (ring != "Medio" or colliders) and colliders != [refs.get(key)]:
            errors.append("MeshCollider ausente, duplicado ou divergente")
        for k, _, _, doc in parts:
            if k == 64:
                for flag, value in [(b"m_Enabled", "1"), (b"m_IsTrigger", "0"), (b"m_Convex", "0")]:
                    if field(doc, flag) != value:
                        errors.append(f"MeshCollider {flag.decode()} != {value}")
        yield dict(cena=path.stem, objeto=name, id=oid, filtros=filters,
                   colisores=colliders, erros=errors)


def main():
    refs, digest = targets()
    report = dict(sha256=digest, referencias=refs, compartilhadas=SHARED)
    failed = False
    for ring in ("Origem", "Perto", "Medio"):
        paths = ([PV / "Cenas/ReeloCity.unity"] if ring == "Origem"
                 else sorted(SECTORS.glob(f"{ring}_*.unity")))
        rows = [row for path in paths for row in inspect(path, ring, refs)]
        counts = Counter(row["objeto"].removesuffix("_medio") for row in rows)
        gaps = {key: counts[key] for key in sorted(refs) if counts[key] != 1}
        errors = sum(bool(row["erros"]) for row in rows)
        failed |= bool(errors or gaps)
        report[ring] = dict(cenas_lidas=len(paths), cenas_alvo=len({r["cena"] for r in rows}),
                            objetos=len(rows), colisores=sum(len(r["colisores"]) for r in rows),
                            ocorrencias_fora_de_1=gaps, objetos_com_erro=errors, detalhes=rows)
    print(json.dumps(report, indent=2))
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())

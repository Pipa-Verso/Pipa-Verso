"""Prepara uma cópia física descartável ou confere o pacote local. Não inicia Unity."""
import argparse
import hashlib
import json
import re
from pathlib import Path
import shutil
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "PipaVerse-Unity63"
PROFILES = ("leve", "equilibrado")
ENTRY = "PipaVerse.EditorTools.ConteudoAndroid.Build"


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def save(path, data):
    with path.open("x", encoding="utf8") as stream:
        json.dump(data, stream, ensure_ascii=False, sort_keys=True, indent=2)


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT).decode("utf8").strip()


def inputs(project):
    for area in ("Assets", "Packages", "ProjectSettings"):
        for base, dirs, files in (project / area).walk(on_error=fail):
            if base == project / "Assets/PipaVerse" and "Gerado" in dirs:
                dirs.remove("Gerado")
            for name in dirs + files:
                p = base / name
                if p.is_symlink() or p.is_junction():
                    raise ValueError(f"Link externo ou ambíguo em {p}")
            for name in files:
                path = base / name
                key = path.relative_to(project).as_posix()
                if key == "Assets/PipaVerse/Gerado.meta":
                    continue
                if path.suffix.lower() in {".jks", ".keystore", ".pfx", ".pem", ".p12"} or name in {".env", ".npmrc", ".upmconfig.toml"}:
                    raise ValueError("Remova material privado da entrada da cópia")
                yield key, path


def fail(error):
    raise error


def android_symbols(path):
    # Antes da primeira importação. O editor deve compilar os scripts de avatar já na abertura.
    data = path.read_bytes()
    block = re.search(rb"(?m)^  scriptingDefineSymbols:\r?\n(?:    [^\n]*\n)+", data)
    if not block:
        raise ValueError("Configuração de símbolos não reconhecida")
    match = re.search(rb"(?m)^    Android: *([^\r\n]*)", block[0])
    if not match:
        raise ValueError("Faltam os símbolos Android")
    values = [v for v in match[1].split(b";") if v and v != b"GENIES_PACOTE"]
    for value in (b"GENIES_SDK", b"TOOLBOX_FORCE_DEFAULT_LISTS", b"PV_OTIMIZADO"):
        if value not in values:
            values.append(value)
    path.write_bytes(data[:block.start()+match.start(1)] + b";".join(values) + data[block.start()+match.end(1):])


def prepare(destination, profile, short=False):
    rev = git("rev-parse", "HEAD")
    work = destination.resolve() if short else destination.resolve() / "Android" / rev / profile
    if work.resolve().is_relative_to(ROOT.resolve()):
        raise ValueError("Use uma pasta nova fora do repositório")
    work.mkdir(parents=True, exist_ok=False)
    copy = work / "PVAndroid"
    state = {}
    hashes = {}
    for key, path in inputs(PROJECT):
        target = copy / key
        target.parent.mkdir(parents=True, exist_ok=True)
        state[key] = path.stat().st_mtime_ns, path.stat().st_size
        shutil.copyfile(path, target)
        if key == "ProjectSettings/ProjectSettings.asset":
            android_symbols(target)
        hashes[key] = digest(target)
    changes = git("status", "--porcelain", "--", PROJECT.name, "tools/android")
    if state != {k: (p.stat().st_mtime_ns, p.stat().st_size) for k, p in inputs(PROJECT)} or git("rev-parse", "HEAD") != rev:
        raise ValueError("Entrada mudou durante a cópia. Descarte esta rodada")
    records = [dict(arquivo=name, sha256=hashes[name]) for name in sorted(hashes)]
    save(work / "entradas.json", dict(revisao=rev, perfil=profile, arquivos=records, alteracoes=changes.splitlines(),
                                      python=sys.version, ferramenta=digest(Path(__file__))))
    save(copy / "android.json", dict(revisao=rev, perfil=profile, entrada=digest(work / "entradas.json"),
                                     fonte=hashes["Assets/PipaVerse/Cenas/ReeloCity.unity"]))
    print(f'-batchmode -quit -buildTarget Android -projectPath "{copy}" -executeMethod {ENTRY}')


def verify(folder):
    manifest = json.loads((folder / "manifesto.json").read_text("utf-8-sig"))
    if manifest["schema"] != 1 or manifest["plataforma"] != "Android":
        raise ValueError("Manifesto incompatível")
    config = manifest["config"]
    inputs_log = json.loads((folder / "entradas.json").read_text("utf8"))
    hashes = {x["arquivo"]: x["sha256"] for x in inputs_log["arquivos"]}
    if (config != json.loads((folder / "android.json").read_text("utf8"))
            or any(inputs_log[k] != config[k] for k in ("revisao", "perfil"))
            or len(hashes) != len(inputs_log["arquivos"])
            or config["fonte"] != hashes["Assets/PipaVerse/Cenas/ReeloCity.unity"]
            or config["perfil"] not in PROFILES or config["entrada"] != digest(folder / "entradas.json")):
        raise ValueError("Entrada incompatível")
    expected = {a["arquivo"]: a["sha256"] for a in manifest["saidas"]}
    actual = {p.relative_to(folder).as_posix(): digest(p) for p in folder.rglob("*")
              if p.is_file() and p != folder / "manifesto.json"}
    if len(expected) != len(manifest["saidas"]) or expected != actual:
        raise ValueError("Saídas ausentes, repetidas ou divergentes")
    if not {"PipaVerse.apk", "inventario.jsonl", "entradas.json", "interacoes.json", "layout.json",
            "ConteudoAndroid.cs"} <= expected.keys() or not any(
            k.startswith("aa/") and k.endswith(".bundle") for k in expected) or not any(
            k.startswith("aa/catalog") and k.endswith((".bin", ".json")) for k in expected):
        raise ValueError("Pacote incompleto")
    def payload(key):
        return key.startswith("aa/") and (key.endswith(".bundle") or key.startswith("aa/catalog")
                                          or key == "aa/settings.json")

    with zipfile.ZipFile(folder / "PipaVerse.apk") as apk:
        packed = {}
        for item in apk.infolist():
            name = item.filename.removeprefix("assets/")
            if item.filename.startswith("assets/") and payload(name) and not item.is_dir():
                if name in packed:
                    raise ValueError(f"Entrada repetida no APK {name}")
                with apk.open(item) as stream:
                    packed[name] = hashlib.file_digest(stream, "sha256").hexdigest()
        if packed != {k: v for k, v in expected.items() if payload(k)}:
            raise ValueError("Addressables do APK divergem do pacote")
    scenes = {s["endereco"] for s in manifest["cenas"]}
    if len(scenes) != len(manifest["cenas"]) or not {"ReeloCity", "Abertura", "Quarto"} <= scenes:
        raise ValueError("Cenas ausentes ou ambíguas")
    for prefix in ("Perto_", "Medio_", "Longe_"):
        if not any(k.startswith(prefix) for k in scenes):
            raise ValueError(prefix)
    return digest(folder / "manifesto.json")


if __name__ == "__main__":
    cli = argparse.ArgumentParser()
    commands = cli.add_subparsers(required=True, dest="cmd")
    prep = commands.add_parser("preparar")
    prep.add_argument("destino", type=Path)
    prep.add_argument("perfil", choices=PROFILES)
    prep.add_argument("--curto", action="store_true", help="Usar o destino novo diretamente para evitar MAX_PATH")
    commands.add_parser("verificar").add_argument("pacote", type=Path)
    args = cli.parse_args()
    if args.cmd == "preparar":
        prepare(args.destino, args.perfil, args.curto)
    else:
        print(verify(args.pacote))

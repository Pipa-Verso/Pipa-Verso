"""Empacota uma build do Pipa Verso para o launcher baixar.

Uso:
  python empacotar.py chaves
      Gera UMA VEZ o par Ed25519 do manifesto em tools/online/segredos/ (ignorado pelo Git)
      e copia só a chave PÚBLICA para tools/launcher/src-tauri/chaves/. A privada nunca é
      mostrada no terminal. Não sobrescreve um par que já existe.

  python empacotar.py build --entrada <pasta da build> --saida <pasta> --versao 0.1.0
                            [--comprimir] [--canal estavel] [--executavel PipaVerse.exe]
                            [--chave-privada <arquivo>]
      Calcula o SHA-256 de cada arquivo, copia (ou comprime em gzip, quando compensa) para
      <saida>/objetos/<aa>/<sha256>[.gz], escreve <saida>/versoes/<versao>/manifesto.json +
      manifesto.json.sig (Ed25519 sobre os bytes exatos) e aponta <saida>/canal/<canal>.json.
      Os objetos são por conteúdo: numa versão nova só sobem os arquivos que mudaram.

  python empacotar.py conferir --saida <pasta> [--canal estavel] [--chave-publica <arquivo>]
      Confere assinatura e hashes do que está na pasta de saída.

O conteúdo de <saida> é o que vai para downloads.pipa-verso.com (Cloudflare R2).
"""
from __future__ import annotations

import argparse
import base64
import datetime as dt
import fnmatch
import gzip
import hashlib
import json
import os
import shutil
import sys
from pathlib import Path

from cryptography.hazmat.primitives import serialization
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey, Ed25519PublicKey

RAIZ = Path(__file__).resolve().parents[2]
SEGREDOS = RAIZ / "tools" / "online" / "segredos"
CHAVE_PRIVADA = SEGREDOS / "manifesto_ed25519.key"
CHAVE_PUBLICA = SEGREDOS / "manifesto_ed25519.pub"
PUBLICA_LAUNCHER = RAIZ / "tools" / "launcher" / "src-tauri" / "chaves" / "manifesto_ed25519.pub"
# 03/12/2026 (lote 03/12, item 03 — compilação limpa): o Unity grava ao lado do .exe a pasta
# "<Produto>_BackUpThisFolder_ButDontShipItWithYourGame" (2,3 GB do IL2CPP), que "*_DoNotShip*" não pegava; e as medições
# (-medir, conferências) gravam desempenho/memória/percurso/prints ao lado do .exe. Nada disso vai para o jogador.
EXCLUIR = ["*_DoNotShip*", "*DontShip*", "*.pdb", ".pipaverso*",
           "conferir*", "teste_*", "desempenho*.txt", "memoria_*.txt", "percurso*.txt"]
BLOCO = 1 << 20


def sha256(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        while b := f.read(BLOCO):
            h.update(b)
    return h.hexdigest()


def publica_b64(pub: Ed25519PublicKey) -> str:
    raw = pub.public_bytes(serialization.Encoding.Raw, serialization.PublicFormat.Raw)
    return base64.b64encode(raw).decode()


def gerar_chaves(pasta: Path, copiar_launcher: bool) -> None:
    priv_p = pasta / CHAVE_PRIVADA.name
    pub_p = pasta / CHAVE_PUBLICA.name
    if priv_p.exists():
        print(f"Já existe um par em {pasta} — não sobrescrevo (a chave pública continua a mesma).")
    else:
        pasta.mkdir(parents=True, exist_ok=True)
        k = Ed25519PrivateKey.generate()
        pem = k.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8, serialization.NoEncryption())
        # cria o arquivo só com permissão do dono antes de escrever
        fd = os.open(priv_p, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
        with os.fdopen(fd, "wb") as f:
            f.write(pem)
        pub_p.write_text(publica_b64(k.public_key()) + "\n", encoding="ascii")
        print(f"Par Ed25519 criado. Privada: {priv_p} (não mostrada). Pública: {pub_p}")
    if copiar_launcher:
        PUBLICA_LAUNCHER.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(pub_p, PUBLICA_LAUNCHER)
        print(f"Chave pública copiada para {PUBLICA_LAUNCHER}")


def carregar_privada(p: Path) -> Ed25519PrivateKey:
    k = serialization.load_pem_private_key(p.read_bytes(), password=None)
    if not isinstance(k, Ed25519PrivateKey):
        sys.exit("A chave privada não é Ed25519.")
    return k


def listar(entrada: Path) -> list[Path]:
    arquivos = []
    for p in sorted(entrada.rglob("*")):
        if not p.is_file():
            continue
        rel = p.relative_to(entrada).as_posix()
        if any(fnmatch.fnmatch(part, pad) for part in rel.split("/") for pad in EXCLUIR):
            continue
        arquivos.append(p)
    return arquivos


def build(a) -> None:
    entrada, saida = Path(a.entrada).resolve(), Path(a.saida).resolve()
    if not entrada.is_dir():
        sys.exit(f"Pasta da build não existe: {entrada}")
    chave = carregar_privada(Path(a.chave_privada) if a.chave_privada else CHAVE_PRIVADA)
    if not (entrada / a.executavel).is_file():
        sys.exit(f"Não achei {a.executavel} na build.")
    objetos = saida / "objetos"
    lista = []
    total = 0
    for p in listar(entrada):
        rel = p.relative_to(entrada).as_posix()
        h = sha256(p)
        tam = p.stat().st_size
        total += tam
        item = {"caminho": rel, "tamanho": tam, "sha256": h}
        destino_dir = objetos / h[:2]
        destino_dir.mkdir(parents=True, exist_ok=True)
        if a.comprimir and tam >= 4096:
            gz = destino_dir / f"{h}.gz"
            if not gz.exists():
                tmp = gz.with_suffix(".tmp")
                with open(p, "rb") as fi, gzip.GzipFile(tmp, "wb", compresslevel=6, mtime=0) as fo:
                    shutil.copyfileobj(fi, fo, BLOCO)
                tmp.replace(gz)
            tam_gz = gz.stat().st_size
            if tam_gz < tam * 0.95:  # só vale comprimir se economizar 5 % ou mais
                item.update({"url": f"../../objetos/{h[:2]}/{h}.gz", "comprimido": "gzip",
                             "tamanho_baixado": tam_gz, "sha256_baixado": sha256(gz)})
                lista.append(item)
                print(f"  {rel}  {tam:,} B → gzip {tam_gz:,} B")
                continue
            gz.unlink()
        obj = destino_dir / h
        if not obj.exists():
            shutil.copyfile(p, obj)
        item["url"] = f"../../objetos/{h[:2]}/{h}"
        lista.append(item)
        print(f"  {rel}  {tam:,} B")

    manifesto = {
        "versao": a.versao,
        "criado_em": dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "executavel": a.executavel,
        "arquivos": lista,
    }
    dados = json.dumps(manifesto, ensure_ascii=False, indent=1).encode("utf-8")
    vdir = saida / "versoes" / a.versao
    vdir.mkdir(parents=True, exist_ok=True)
    (vdir / "manifesto.json").write_bytes(dados)
    (vdir / "manifesto.json.sig").write_text(base64.b64encode(chave.sign(dados)).decode() + "\n", encoding="ascii")
    canal = {"versao": a.versao, "manifesto": f"versoes/{a.versao}/manifesto.json"}
    (saida / "canal").mkdir(parents=True, exist_ok=True)
    (saida / "canal" / f"{a.canal}.json").write_text(json.dumps(canal, indent=1), encoding="utf-8")
    print(f"Versão {a.versao}: {len(lista)} arquivos, {total / 1e6:,.1f} MB. Manifesto assinado em {vdir}")


def conferir(a) -> None:
    saida = Path(a.saida).resolve()
    pub_txt = Path(a.chave_publica).read_text() if a.chave_publica else CHAVE_PUBLICA.read_text()
    pub = Ed25519PublicKey.from_public_bytes(base64.b64decode(pub_txt.strip()))
    canal = json.loads((saida / "canal" / f"{a.canal}.json").read_text(encoding="utf-8"))
    mpath = saida / canal["manifesto"]
    dados = mpath.read_bytes()
    sig = base64.b64decode((mpath.parent / "manifesto.json.sig").read_text().strip())
    pub.verify(sig, dados)  # lança se errado
    m = json.loads(dados)
    erros = 0
    for item in m["arquivos"]:
        obj = (mpath.parent / item["url"]).resolve()
        esperado = item.get("sha256_baixado", item["sha256"])
        if not obj.exists() or sha256(obj) != esperado:
            print(f"  ERRADO: {item['caminho']}")
            erros += 1
    print(f"Assinatura OK. {len(m['arquivos'])} arquivos, {erros} com problema.")
    sys.exit(1 if erros else 0)


def main() -> None:
    # 03/12/2026 (item 03): no console do Windows (cp1252) o "→" do relatório derrubava o empacotamento no 1º arquivo comprimido
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("chaves")
    c.add_argument("--pasta", help="outra pasta (para chaves de TESTE); não copia para o launcher")
    b = sub.add_parser("build")
    b.add_argument("--entrada", required=True)
    b.add_argument("--saida", required=True)
    b.add_argument("--versao", required=True)
    b.add_argument("--canal", default="estavel")
    b.add_argument("--executavel", default="PipaVerse.exe")
    b.add_argument("--comprimir", action="store_true")
    b.add_argument("--chave-privada")
    v = sub.add_parser("conferir")
    v.add_argument("--saida", required=True)
    v.add_argument("--canal", default="estavel")
    v.add_argument("--chave-publica")
    a = ap.parse_args()
    if a.cmd == "chaves":
        if a.pasta:
            gerar_chaves(Path(a.pasta), copiar_launcher=False)
        else:
            gerar_chaves(SEGREDOS, copiar_launcher=True)
    elif a.cmd == "build":
        build(a)
    else:
        conferir(a)


if __name__ == "__main__":
    main()

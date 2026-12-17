"""Sobe para o Cloudflare R2 (downloads.pipa-verso.com) a pasta gerada por tools/distribuicao/empacotar.py.

03/12/2026 — lote 03/12, item 03 (compilação limpa para o launcher baixar). Ainda NÃO rodado.

Ordem segura (o launcher nunca vê uma versão pela metade):
  1) objetos/<aa>/<sha256>[.gz]  — só os que ainda não estão no balde (mesmo nome = mesmo conteúdo);
  2) versoes/<versao>/manifesto.json e .sig;
  3) canal/<canal>.json POR ÚLTIMO (é ele que troca a versão para os jogadores).

Credencial: precisa de um token R2 com permissão de ESCRITA no balde ("Object Read & Write"). O token que está em
tools/online/segredos/beta_credenciais.env é o do servidor (só leitura, para assinar o download_link) e NÃO serve.
Arquivo esperado (nunca no Git, nunca mostrado): tools/online/segredos/r2_escrita.env com
  R2_CONTA=<id da conta Cloudflare>   R2_BALDE=<balde>   R2_ESCRITA_ID=<access key id>   R2_ESCRITA_SEGREDO=<secret>
Dependência grátis: pip install boto3

Uso:
  python subir_r2.py simular  --saida <pasta do empacotar> [--canal estavel]
  python subir_r2.py subir    --saida <pasta do empacotar> [--canal estavel] [--env <arquivo>]
  python subir_r2.py conferir [--base https://downloads.pipa-verso.com] [--canal estavel]   (pelo domínio público, sem credencial)
"""
from __future__ import annotations

import argparse, base64, json, os, sys, urllib.request
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[3]
ENV_PADRAO = RAIZ / "tools" / "online" / "segredos" / "r2_escrita.env"
PUB = RAIZ / "tools" / "launcher" / "src-tauri" / "chaves" / "manifesto_ed25519.pub"


def ler_env(p: Path) -> dict:
    if not p.is_file():
        sys.exit(f"Falta a credencial de escrita do R2: {p} (ver docstring). Nada foi enviado.")
    d = {}
    for l in p.read_text(encoding="utf-8").splitlines():
        if "=" in l and not l.lstrip().startswith("#"):
            k, v = l.split("=", 1); d[k.strip()] = v.strip()
    falta = [k for k in ("R2_CONTA", "R2_BALDE", "R2_ESCRITA_ID", "R2_ESCRITA_SEGREDO") if not d.get(k)]
    if falta:
        sys.exit(f"Credencial incompleta em {p}: faltam {falta}. Nada foi enviado.")
    return d


def arquivos(saida: Path, canal: str):
    c = json.loads((saida / "canal" / f"{canal}.json").read_text(encoding="utf-8"))
    vdir = (saida / c["manifesto"]).parent
    objs = sorted(p for p in (saida / "objetos").rglob("*") if p.is_file())
    vers = [vdir / "manifesto.json", vdir / "manifesto.json.sig"]
    return c, objs, vers, saida / "canal" / f"{canal}.json"


def chave(saida: Path, p: Path) -> str:
    return p.relative_to(saida).as_posix()


def simular(a):
    saida = Path(a.saida).resolve(); c, objs, vers, can = arquivos(saida, a.canal)
    tot = sum(p.stat().st_size for p in objs)
    print(f"versão {c['versao']}: {len(objs)} objetos ({tot / 1e9:.2f} GB a enviar no máximo), manifesto + .sig, e por último {chave(saida, can)}")


def subir(a):
    saida = Path(a.saida).resolve(); c, objs, vers, can = arquivos(saida, a.canal)
    e = ler_env(Path(a.env) if a.env else ENV_PADRAO)
    import boto3
    from boto3.s3.transfer import TransferConfig
    s3 = boto3.client("s3", endpoint_url=f"https://{e['R2_CONTA']}.r2.cloudflarestorage.com", region_name="auto",
                      aws_access_key_id=e["R2_ESCRITA_ID"], aws_secret_access_key=e["R2_ESCRITA_SEGREDO"])
    cfg = TransferConfig(multipart_threshold=64 << 20, multipart_chunksize=64 << 20, max_concurrency=4)
    balde = e["R2_BALDE"]
    def existe(k, tam):
        try: return s3.head_object(Bucket=balde, Key=k)["ContentLength"] == tam
        except Exception: return False
    env, pul = 0, 0
    for i, p in enumerate(objs, 1):
        k = chave(saida, p); tam = p.stat().st_size
        if existe(k, tam): pul += 1; continue
        s3.upload_file(str(p), balde, k, Config=cfg,
                       ExtraArgs={"ContentType": "application/octet-stream", "CacheControl": "public, max-age=31536000, immutable"})
        env += tam
        if i % 50 == 0 or tam > 100 << 20: print(f"  {i}/{len(objs)}  {env / 1e9:.2f} GB enviados  ({k})", flush=True)
    print(f"objetos: {len(objs) - pul} enviados ({env / 1e9:.2f} GB), {pul} já estavam lá")
    for p in vers + [can]:   # canal POR ÚLTIMO
        ct = "application/json" if p.suffix == ".json" else "text/plain"
        s3.upload_file(str(p), balde, chave(saida, p), ExtraArgs={"ContentType": ct, "CacheControl": "no-cache"})
        print("  enviado", chave(saida, p))
    print(f"versão {c['versao']} publicada no canal {a.canal}. Agora: python subir_r2.py conferir")


def conferir(a):
    from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PublicKey
    base = a.base.rstrip("/")
    get = lambda u: urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "pv-conferir"}), timeout=30).read()
    c = json.loads(get(f"{base}/canal/{a.canal}.json")); murl = f"{base}/{c['manifesto']}"
    dados = get(murl); sig = base64.b64decode(get(murl + ".sig").strip())
    Ed25519PublicKey.from_public_bytes(base64.b64decode(PUB.read_text().strip())).verify(sig, dados)
    m = json.loads(dados); erros = 0
    mdir = murl.rsplit("/", 1)[0]
    for it in m["arquivos"]:
        u = it["url"] if it["url"].startswith("http") else urllib.parse.urljoin(mdir + "/", it["url"])
        try:
            r = urllib.request.urlopen(urllib.request.Request(u, method="HEAD", headers={"User-Agent": "pv-conferir"}), timeout=30)
            if int(r.headers.get("Content-Length", -1)) != it.get("tamanho_baixado", it["tamanho"]): raise ValueError("tamanho")
        except Exception as ex:
            erros += 1; print("  ERRADO:", it["caminho"], ex)
    print(f"canal {a.canal} -> versão {c['versao']}; assinatura OK; {len(m['arquivos'])} arquivos, {erros} com problema")
    sys.exit(1 if erros else 0)


if __name__ == "__main__":
    import urllib.parse
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    for n in ("simular", "subir"):
        s = sub.add_parser(n); s.add_argument("--saida", required=True); s.add_argument("--canal", default="estavel")
        if n == "subir": s.add_argument("--env")
    s = sub.add_parser("conferir"); s.add_argument("--base", default="https://downloads.pipa-verso.com"); s.add_argument("--canal", default="estavel")
    a = ap.parse_args()
    {"simular": simular, "subir": subir, "conferir": conferir}[a.cmd](a)

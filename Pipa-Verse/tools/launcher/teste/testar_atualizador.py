"""Testes do atualizador contra um servidor HTTP local, com uma build falsa.

Cria (na --trabalho) uma build falsa de 5 arquivos (um de 200 MB), empacota com uma
chave Ed25519 DE TESTE e roda o pv-atualizador (o mesmo código do launcher) em 9 casos:
  T1 conexão cortada no meio → retoma com Range na mesma execução
  T2 processo morto no meio → reaberto, retoma do .parte
  T3 pausar e continuar
  T4 arquivo corrompido (hash errado) → baixa de novo
  T5 manifesto com assinatura de outra chave → recusa
  T6 manifesto adulterado com a assinatura original → recusa
  T7 reparar depois de apagar um arquivo e estragar outro
  T8 atualização 0.1.0 → 0.2.0 baixa só o que mudou e apaga o que saiu
  T9 falha no meio da atualização → jogo antigo continua inteiro
  T10 http.server puro do Python (sem Range) também instala

  python testar_atualizador.py --trabalho <pasta temporária> --cli <pv-atualizador.exe> --jogo-falso <PipaVerse.exe>
"""
from __future__ import annotations

import argparse
import hashlib
import json
import random
import shutil
import subprocess
import sys
import threading
import time
from pathlib import Path

AQUI = Path(__file__).resolve().parent
EMPACOTAR = AQUI.parents[1] / "distribuicao" / "empacotar.py"
PY = sys.executable


def sha(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        while b := f.read(1 << 20):
            h.update(b)
    return h.hexdigest()


ABERTOS: list = []


class Servidor:
    def __init__(self, pasta: Path, porta: int, *extra: str, puro: bool = False):
        if puro:
            cmd = [PY, "-m", "http.server", str(porta), "--bind", "127.0.0.1", "--directory", str(pasta)]
        else:
            cmd = [PY, str(AQUI / "servidor_downloads.py"), "--pasta", str(pasta), "--porta", str(porta), *extra]
        self.p = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
        ABERTOS.append(self.p)
        self.linhas: list[str] = []
        self.pronto = threading.Event()
        threading.Thread(target=self._ler, daemon=True).start()
        if puro:
            time.sleep(1.0)
        elif not self.pronto.wait(10):
            raise RuntimeError("servidor não subiu")
        self.url = f"http://127.0.0.1:{porta}"

    def _ler(self):
        for l in self.p.stdout:
            self.linhas.append(l.rstrip())
            if l.startswith("PRONTO"):
                self.pronto.set()

    def fechar(self):
        self.p.terminate()
        self.p.wait(5)


def rodar_cli(a, url, pasta, chave, *extra, timeout=600):
    cmd = [a.cli, "--downloads", url, "--pasta", str(pasta), "--chave", chave, *extra]
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=timeout)
    linhas = r.stdout.splitlines()
    res = next((l for l in reversed(linhas) if l.startswith("RESULTADO")), "RESULTADO ?")
    return res, linhas


def conferir_instalacao(pasta: Path, site: Path, versao: str) -> tuple[bool, str]:
    m = json.loads((site / "versoes" / versao / "manifesto.json").read_text(encoding="utf-8"))
    for item in m["arquivos"]:
        p = pasta / item["caminho"]
        if not p.exists():
            return False, f"falta {item['caminho']}"
        if sha(p) != item["sha256"]:
            return False, f"hash errado {item['caminho']}"
    estado = json.loads((pasta / ".pipaverso" / "estado.json").read_text(encoding="utf-8"))
    if estado["versao"] != versao:
        return False, f"estado {estado['versao']} != {versao}"
    return True, f"{len(m['arquivos'])} arquivos conferidos por SHA-256, versão {versao}"


def objeto_de(site: Path, versao: str, caminho: str) -> str:
    m = json.loads((site / "versoes" / versao / "manifesto.json").read_text(encoding="utf-8"))
    item = next(i for i in m["arquivos"] if i["caminho"] == caminho)
    return item["url"].split("/")[-1]


def criar_build(pasta: Path, jogo: Path) -> None:
    rnd = random.Random(20261201)
    (pasta / "PipaVerse_Data").mkdir(parents=True, exist_ok=True)
    shutil.copyfile(jogo, pasta / "PipaVerse.exe")
    (pasta / "UnityPlayer.dll").write_bytes(rnd.randbytes(6_000_000))
    (pasta / "PipaVerse_Data" / "level0").write_bytes(rnd.randbytes(3_000_000))
    (pasta / "PipaVerse_Data" / "dados.json").write_text(
        json.dumps([{"id": i, "nome": f"pipa {i}", "cor": "vermelha"} for i in range(60000)]), encoding="utf-8")
    with open(pasta / "PipaVerse_Data" / "grande.bin", "wb") as f:
        for _ in range(20):
            f.write(rnd.randbytes(10_000_000))


def empacotar(entrada, saida, versao, chave_priv):
    r = subprocess.run([PY, str(EMPACOTAR), "build", "--entrada", str(entrada), "--saida", str(saida),
                        "--versao", versao, "--comprimir", "--chave-privada", str(chave_priv)],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode != 0:
        raise RuntimeError(r.stdout + r.stderr)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--trabalho", required=True)
    ap.add_argument("--cli", required=True)
    ap.add_argument("--jogo-falso", required=True)
    ap.add_argument("--relatorio")
    a = ap.parse_args()
    a.cli = str(Path(a.cli).resolve())
    w = Path(a.trabalho)
    if w.exists():
        shutil.rmtree(w)
    w.mkdir(parents=True)
    resultados = []

    def caso(nome, ok, detalhe):
        resultados.append({"caso": nome, "ok": bool(ok), "detalhe": detalhe})
        print(f"{'PASSOU' if ok else 'FALHOU'}  {nome}: {detalhe}", flush=True)

    # chaves de TESTE (nunca as reais)
    for nome in ("chaves_teste", "chaves_outra"):
        subprocess.run([PY, str(EMPACOTAR), "chaves", "--pasta", str(w / nome)], check=True, capture_output=True)
    priv = w / "chaves_teste" / "manifesto_ed25519.key"
    pub = (w / "chaves_teste" / "manifesto_ed25519.pub").read_text().strip()

    b1 = w / "build_v1"
    criar_build(b1, Path(a.jogo_falso))
    site = w / "site"
    empacotar(b1, site, "0.1.0", priv)
    grande = objeto_de(site, "0.1.0", "PipaVerse_Data/grande.bin")
    level0 = objeto_de(site, "0.1.0", "PipaVerse_Data/level0")
    dados_gz = objeto_de(site, "0.1.0", "PipaVerse_Data/dados.json")
    print(f"build falsa: 5 arquivos, grande.bin = 200 MB; dados.json comprimido → {dados_gz}")

    # T1 corte de conexão
    s = Servidor(site, 8801, "--cortar", f"{grande}=60000000")
    t0 = time.time()
    res, linhas = rodar_cli(a, s.url, w / "inst_a", pub)
    s.fechar()
    retomou = any(grande in l and "range=bytes=" in l for l in s.linhas)
    ok, det = conferir_instalacao(w / "inst_a", site, "0.1.0")
    caso("T1 conexão cortada aos 60 MB", "pronto" in res and retomou and ok,
         f"{res}; servidor viu Range no grande.bin: {retomou}; {det}; {time.time() - t0:.1f} s")

    # T2 processo morto no meio
    s = Servidor(site, 8802)
    inst = w / "inst_b"
    cmd = [a.cli, "--downloads", s.url, "--pasta", str(inst), "--chave", pub, "--limite-kbps", "30000"]
    p = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    parte = inst / ".pipaverso" / "baixando" / "0.1.0" / "PipaVerse_Data" / "grande.bin.parte"
    limite = time.time() + 60
    while time.time() < limite and (not parte.exists() or parte.stat().st_size < 50_000_000):
        time.sleep(0.2)
    subprocess.run(["taskkill", "/F", "/PID", str(p.pid)], capture_output=True)
    p.wait()
    tam_morto = parte.stat().st_size if parte.exists() else 0
    n_antes = len(s.linhas)
    res, linhas = rodar_cli(a, s.url, inst, pub)
    s.fechar()
    ranges = [l for l in s.linhas[n_antes:] if grande in l and "range=bytes=" in l]
    ok, det = conferir_instalacao(inst, site, "0.1.0")
    caso("T2 launcher morto no meio e reaberto", tam_morto > 0 and ranges and "pronto" in res and ok,
         f"morto com {tam_morto:,} B no .parte; reaberto pediu {ranges[0].split()[2] if ranges else 'SEM RANGE'}; {res}; {det}")

    # T3 pausar e continuar
    s = Servidor(site, 8803)
    inst = w / "inst_p"
    res1, _ = rodar_cli(a, s.url, inst, pub, "--pausar-em-mb", "80", "--limite-kbps", "40000")
    partes = sum(f.stat().st_size for f in (inst / ".pipaverso" / "baixando").rglob("*") if f.is_file())
    n_antes = len(s.linhas)
    res2, _ = rodar_cli(a, s.url, inst, pub)
    s.fechar()
    retomou = any("range=bytes=" in l for l in s.linhas[n_antes:])
    ok, det = conferir_instalacao(inst, site, "0.1.0")
    caso("T3 pausar e continuar", "pausado" in res1 and partes > 0 and retomou and "pronto" in res2 and ok,
         f"{res1} com {partes:,} B guardados; continuar usou Range: {retomou}; {res2}; {det}")

    # T4 corrompido
    s = Servidor(site, 8804, "--corromper", level0)
    res, linhas = rodar_cli(a, s.url, w / "inst_c", pub)
    s.fechar()
    viu = [l for l in linhas if "hash errado" in l]
    ok, det = conferir_instalacao(w / "inst_c", site, "0.1.0")
    caso("T4 arquivo corrompido no caminho", viu and "pronto" in res and ok,
         f"{viu[0][4:] if viu else 'NÃO detectou'}; {res}; {det}")

    # T5 assinatura de outra chave
    site_falso = w / "site_falso"
    empacotar(b1, site_falso, "0.1.0", w / "chaves_outra" / "manifesto_ed25519.key")
    s = Servidor(site_falso, 8805)
    res, _ = rodar_cli(a, s.url, w / "inst_falso", pub)
    s.fechar()
    baixou = any("/objetos/" in l for l in s.linhas)
    caso("T5 manifesto assinado por outra chave", "erro assinatura" in res and not baixou and not (w / "inst_falso").exists(),
         f"{res}; baixou algum arquivo do jogo: {baixou}")

    # T6 manifesto adulterado
    site_adult = w / "site_adulterado"
    shutil.copytree(site, site_adult)
    mp = site_adult / "versoes" / "0.1.0" / "manifesto.json"
    m = json.loads(mp.read_text(encoding="utf-8"))
    m["executavel"] = "outro.exe"
    mp.write_text(json.dumps(m, ensure_ascii=False, indent=1), encoding="utf-8")
    s = Servidor(site_adult, 8806)
    res, _ = rodar_cli(a, s.url, w / "inst_adult", pub)
    s.fechar()
    caso("T6 manifesto adulterado (assinatura original)", "erro assinatura" in res, res)

    # T7 reparar
    inst = w / "inst_a"
    (inst / "UnityPlayer.dll").unlink()
    with open(inst / "PipaVerse_Data" / "level0", "r+b") as f:
        f.seek(1000)
        f.write(b"ESTRAGADO")
    s = Servidor(site, 8807)
    res, linhas = rodar_cli(a, s.url, inst, pub, "--modo", "reparar")
    s.fechar()
    conta = next((l for l in linhas if "arquivos para baixar" in l), "")
    baixados = [l.split()[1] for l in s.linhas if "/objetos/" in l]
    ok, det = conferir_instalacao(inst, site, "0.1.0")
    caso("T7 reparar (1 apagado + 1 estragado)", "pronto" in res and "2 de 5" in conta and len(baixados) == 2 and ok,
         f"{conta[4:]}; pedidos ao servidor: {len(baixados)}; {det}")

    # T8 atualização 0.1.0 → 0.2.0
    b2 = w / "build_v2"
    shutil.copytree(b1, b2)
    (b2 / "PipaVerse_Data" / "level0").write_bytes(random.Random(2).randbytes(3_000_000))
    (b2 / "PipaVerse_Data" / "dados.json").unlink()
    (b2 / "PipaVerse_Data" / "novo.txt").write_text("arquivo novo da 0.2.0\n" * 500, encoding="utf-8")
    empacotar(b2, site, "0.2.0", priv)
    s = Servidor(site, 8808)
    res, linhas = rodar_cli(a, s.url, inst, pub)
    s.fechar()
    conta = next((l for l in linhas if "arquivos para baixar" in l), "")
    ok, det = conferir_instalacao(inst, site, "0.2.0")
    sumiu = not (inst / "PipaVerse_Data" / "dados.json").exists()
    caso("T8 atualização 0.1.0 → 0.2.0", "pronto" in res and "2 de 5" in conta and ok and sumiu,
         f"{conta[4:]}; dados.json removido: {sumiu}; {det}")

    # T9 falha no meio da atualização
    b3 = w / "build_v3"
    shutil.copytree(b2, b3)
    (b3 / "PipaVerse_Data" / "level0").write_bytes(random.Random(3).randbytes(3_000_000))
    (b3 / "UnityPlayer.dll").write_bytes(random.Random(4).randbytes(6_000_000))
    empacotar(b3, site, "0.3.0", priv)
    dll3 = objeto_de(site, "0.3.0", "UnityPlayer.dll")
    s = Servidor(site, 8809, "--sumir", dll3)
    res, _ = rodar_cli(a, s.url, inst, pub)
    s.fechar()
    ok, det = conferir_instalacao(inst, site, "0.2.0")
    caso("T9 falha no meio da atualização", "erro" in res and ok,
         f"{res}; o jogo instalado continua: {det}")

    # T10 http.server puro
    s = Servidor(site, 8810, puro=True)
    res, _ = rodar_cli(a, s.url, w / "inst_d", pub)
    s.fechar()
    ok, det = conferir_instalacao(w / "inst_d", site, "0.3.0")
    caso("T10 python -m http.server (sem Range)", "pronto" in res and ok, f"{res}; {det}")

    passou = sum(r["ok"] for r in resultados)
    print(f"\n{passou}/{len(resultados)} casos passaram")
    if a.relatorio:
        Path(a.relatorio).write_text(json.dumps(resultados, ensure_ascii=False, indent=1), encoding="utf-8")
    sys.exit(0 if passou == len(resultados) else 1)


if __name__ == "__main__":
    try:
        main()
    finally:
        for p in ABERTOS:  # nunca deixa servidor de teste aberto
            if p.poll() is None:
                p.kill()

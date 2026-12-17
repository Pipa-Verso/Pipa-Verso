# -*- coding: utf-8 -*-
"""i06 (29/11/2026) — NENHUMA sombra no jogo: aplicador blindado.
As trocas estão em trocas.py: cada (arquivo, antigo, novo, n) tem de casar EXATAMENTE n vezes e o arquivo tem de estar com o md5 de
partida (MD5_PARTIDA), senão nada é gravado.
Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt com "i06" + Unity FECHADO) | --desfazer (Unity fechado) |
       --copia PASTA (raiz de uma cópia do projeto Unity; grava lá e guarda o antes em PASTA/_i06_antes) | --desfazer --copia PASTA.
Sem modo = não grava nada (código 2)."""
import sys, os, json, hashlib, subprocess, shutil, io
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import trocas as TR
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
md5 = lambda b: hashlib.md5(b).hexdigest()


def ler(p): return io.open(p, "rb").read()


def calcular(raiz):
    out, erros, por = {}, [], {}
    for rel, velho, novo, n in TR.TROCAS: por.setdefault(rel, []).append((velho, novo, n))
    for rel, lista in por.items():
        p = os.path.join(raiz, rel)
        if not os.path.exists(p): erros.append("falta o arquivo: " + rel); continue
        b0 = ler(p)
        if md5(b0) != TR.MD5_PARTIDA[rel]:
            erros.append("%s mudou desde que a correção foi escrita (md5 %s, esperado %s) — conferir antes" % (rel, md5(b0), TR.MD5_PARTIDA[rel])); continue
        bom = b0.startswith(b"\xef\xbb\xbf"); crlf = b"\r\n" in b0
        t = (b0[3:] if bom else b0).decode("utf-8").replace("\r\n", "\n")
        for i, (velho, novo, n) in enumerate(lista):
            k = t.count(velho)
            if k != n: erros.append("%s troca %d: casou %d vezes (tem de ser %d): %r" % (rel, i + 1, k, n, velho[:90])); continue
            t = t.replace(velho, novo)
        if crlf: t = t.replace("\n", "\r\n")
        out[rel] = (b0, (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8"))
    return out, erros


def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout


def desfazer(raiz, antes):
    p = os.path.join(antes, "md5.json")
    if not os.path.exists(p): print("nada a desfazer (sem %s)" % p); return 0
    reg = json.load(io.open(p, encoding="utf-8")); ruim = 0
    for rel, e in reg.items():
        alvo = os.path.join(raiz, rel); guard = os.path.join(antes, rel.replace("/", "__"))
        atual = md5(ler(alvo)) if os.path.exists(alvo) else None
        if atual == e["antes"]: print("já está como antes:", rel); continue
        if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do i06 (md5 %s) — não desfaço" % (rel, atual)); ruim += 1; continue
        shutil.copyfile(guard, alvo); print("desfeito:", rel)
    if not ruim: os.replace(p, os.path.join(antes, "md5_desfeito.json"))
    return ruim


def main():
    a = sys.argv[1:]; copia = None
    if "--copia" in a:
        k = a.index("--copia")
        if k + 1 >= len(a): print(__doc__); sys.exit(2)
        copia = os.path.abspath(a[k + 1]); a = a[:k] + a[k + 2:]
    if len(a) != 1 or a[0] not in ("--conferir", "--aplicar", "--desfazer"): print(__doc__); sys.exit(2)
    modo = a[0]; raiz = copia or UNITY
    antes = os.path.join(copia, "_i06_antes") if copia else os.path.join(AQUI, "antes")
    if modo == "--desfazer":
        if not copia and unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(3)
        sys.exit(1 if desfazer(raiz, antes) else 0)
    if modo == "--aplicar":
        if not copia:
            dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
            if not os.path.exists(dono) or "i06" not in io.open(dono, encoding="utf-8", errors="ignore").read().lower():
                print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'i06'"); sys.exit(3)
            if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(3)
        if os.path.exists(os.path.join(antes, "md5.json")): print("RECUSADO: já aplicado (%s existe) — rode --desfazer antes" % os.path.join(antes, "md5.json")); sys.exit(3)
    out, erros = calcular(raiz)
    for rel in sorted(out):
        b0, b1 = out[rel]; print("EDITA  %s  md5 %s -> %s" % (rel, md5(b0), md5(b1)))
    print("%d arquivos, %d trocas" % (len(out), len(TR.TROCAS)))
    if erros:
        for e in erros: print("ERRO:", e)
        print("RECUSADO: %d erro(s) — nada gravado" % len(erros)); sys.exit(1)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    os.makedirs(antes, exist_ok=True); reg = {}
    for rel, (b0, b1) in out.items():
        io.open(os.path.join(antes, rel.replace("/", "__")), "wb").write(b0)
        reg[rel] = {"antes": md5(b0), "depois": md5(b1)}
    for rel, (b0, b1) in out.items(): io.open(os.path.join(raiz, rel), "wb").write(b1)
    json.dump(reg, io.open(os.path.join(antes, "md5.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("APLICADO em %s. Desfazer: python aplicar.py --desfazer%s" % (raiz, " --copia " + copia if copia else ""))


if __name__ == "__main__":
    main()

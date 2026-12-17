# -*- coding: utf-8 -*-
"""T14 (26/11/2026) — aplicador blindado: a chuva sai do jogo (APAGADA).
  Eduardo: "Também pode tirar a chuva, não vamos mais ter chuva." Scripts/recursos de chuva APAGADOS (com .meta), referências
  ajustadas (clima sempre seco; sem ramo de chuva). Vai POR CIMA do aplicador do T04/T13 (t04_t13_t14_efeitos): aplique aquele antes.
  Arquivo apagado: guardado em antes/ antes de apagar (o --desfazer devolve). Não precisa de editor (nenhum componente de chuva em cena/prefab).
As trocas estão em trocas.py: cada (arquivo, texto antigo, texto novo) tem de casar EXATAMENTE 1 vez, senão nada é gravado.
Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt com "T14" + Unity FECHADO) | --desfazer |
       --copia PASTA (PASTA = raiz de uma cópia do projeto Unity, com Assets/ dentro; grava lá e guarda o antes em PASTA/_t14_antes)
       --desfazer --copia PASTA. Sem modo = não grava nada (código 2)."""
import sys, os, re, json, hashlib, subprocess, shutil, io
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import trocas as TR
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
md5 = lambda b: hashlib.md5(b).hexdigest()


def ler(p): return io.open(p, "rb").read()


def calcular(raiz):
    """Devolve ({rel: (bytes antes, bytes depois ou None = apagar)}, erros)."""
    out, erros = {}, []
    por = {}
    for rel, velho, novo in TR.TROCAS: por.setdefault(rel, []).append((velho, novo))
    ren = {}   # RENOMEAR: (arquivo, regex, novo, quantas vezes TEM de casar) — depois das trocas do arquivo
    for rel, rx, novo, n in getattr(TR, "RENOMEAR", []): ren.setdefault(rel, []).append((rx, novo, n)); por.setdefault(rel, [])
    for rel, lista in por.items():
        p = os.path.join(raiz, rel)
        if not os.path.exists(p): erros.append("falta o arquivo: " + rel); continue
        b0 = ler(p); crlf = b"\r\n" in b0
        t = b0.decode("utf-8-sig") if b0.startswith(b"\xef\xbb\xbf") else b0.decode("utf-8")
        bom = b0.startswith(b"\xef\xbb\xbf")
        t = t.replace("\r\n", "\n")
        for i, (velho, novo) in enumerate(lista):
            n = t.count(velho)
            if n != 1: erros.append("%s troca %d: casou %d vezes (tem de ser 1): %r" % (rel, i + 1, n, velho[:90])); continue
            t = t.replace(velho, novo)
        for rx, novo, n in ren.get(rel, []):
            t, k = re.subn(rx, novo, t)
            if k != n: erros.append("%s renomear %r: casou %d vezes (tem de ser %d)" % (rel, rx, k, n))
        if crlf: t = t.replace("\n", "\r\n")
        b1 = (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8")
        out[rel] = (b0, b1)
    for rel, fonte in getattr(TR, "NOVOS", {}).items():   # arquivo novo (com .meta de guid fixo): "antes" = não existia (b"" e marca no md5.json)
        for r, f in ((rel, fonte), (rel + ".meta", fonte + ".meta")):
            p = os.path.join(raiz, r)
            if os.path.exists(p): erros.append("já existe (novo): " + r); continue
            out[r] = (None, ler(os.path.join(AQUI, "novos", f)))
    for rel in getattr(TR, "PASTAS", []):   # pasta que fica vazia: sai o .meta dela (a pasta vazia é removida depois dos arquivos)
        p = os.path.join(raiz, rel)
        if not os.path.isdir(p): erros.append("falta a pasta (para apagar): " + rel); continue
        lista = set(TR.APAGAR) | set(getattr(TR, "PASTAS", []))
        sobra = [f for f in os.listdir(p) if (rel + "/" + f) not in lista and not (f.endswith(".meta") and (rel + "/" + f[:-5]) in lista)]
        if sobra: erros.append("a pasta %s ficaria com arquivos fora da lista: %s" % (rel, sobra[:5])); continue
        if not os.path.exists(p + ".meta"): erros.append("falta o .meta da pasta: " + rel); continue
        out[rel + ".meta"] = (ler(p + ".meta"), None)
    for rel in TR.APAGAR:
        for r in (rel, rel + ".meta"):
            p = os.path.join(raiz, r)
            if not os.path.exists(p): erros.append("falta (para apagar): " + r); continue
            if r in out: erros.append("arquivo trocado E apagado: " + r); continue
            out[r] = (ler(p), None)
    return out, erros


def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout


def desfazer(raiz, antes):
    reg = json.load(io.open(os.path.join(antes, "md5.json"), encoding="utf-8"))
    ruim = 0
    for rel, e in reg.items():
        alvo = os.path.join(raiz, rel); guard = os.path.join(antes, rel.replace("/", "__"))
        atual = md5(ler(alvo)) if os.path.exists(alvo) else None
        if atual == e["antes"]: print("já está como antes:", rel); continue
        if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do T14 (md5 %s) — não desfaço" % (rel, atual)); ruim += 1; continue
        if e["antes"] is None: os.remove(alvo); print("desfeito (apagado o novo):", rel); continue
        os.makedirs(os.path.dirname(alvo), exist_ok=True); shutil.copyfile(guard, alvo); print("desfeito:", rel)
    if not ruim:   # tudo de volta: o registro sai (permite aplicar de novo)
        os.replace(os.path.join(antes, "md5.json"), os.path.join(antes, "md5_desfeito.json"))
    return ruim


def main():
    a = sys.argv[1:]
    copia = None
    if "--copia" in a:
        k = a.index("--copia")
        if k + 1 >= len(a): print(__doc__); sys.exit(2)
        copia = os.path.abspath(a[k + 1]); a = a[:k] + a[k + 2:]
    if len(a) != 1 or a[0] not in ("--conferir", "--aplicar", "--desfazer"): print(__doc__); sys.exit(2)
    modo = a[0]
    raiz = copia or UNITY
    antes = os.path.join(copia, "_t14_antes") if copia else os.path.join(AQUI, "antes")
    if modo == "--desfazer":
        sys.exit(1 if desfazer(raiz, antes) else 0)
    if modo == "--aplicar" and not copia:
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "T14" not in io.open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'T14'"); sys.exit(3)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(3)
        if os.path.exists(os.path.join(antes, "md5.json")): print("RECUSADO: já aplicado (antes/md5.json existe) — rode --desfazer antes"); sys.exit(3)
    if modo == "--aplicar" and copia and os.path.exists(os.path.join(antes, "md5.json")):
        print("RECUSADO: já aplicado nesta cópia"); sys.exit(3)
    out, erros = calcular(raiz)
    ed = sum(1 for v in out.values() if v[1] is not None); ap = len(out) - ed
    for rel in sorted(out):
        b0, b1 = out[rel]
        if b0 is None: print("CRIA   " + rel + "  md5 %s" % md5(b1))
        else: print(("APAGA  " if b1 is None else "EDITA  ") + rel + ("" if b1 is None else "  md5 %s -> %s" % (md5(b0), md5(b1))))
    print("%d arquivos editados/criados, %d apagados, %d trocas" % (ed, ap, len(TR.TROCAS)))
    if erros:
        for e in erros: print("ERRO:", e)
        print("RECUSADO: %d erro(s) — nada gravado" % len(erros)); sys.exit(1)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    os.makedirs(antes, exist_ok=True); reg = {}
    for rel, (b0, b1) in out.items():
        if b0 is not None: io.open(os.path.join(antes, rel.replace("/", "__")), "wb").write(b0)
        reg[rel] = {"antes": None if b0 is None else md5(b0), "depois": None if b1 is None else md5(b1)}
    for rel, (b0, b1) in out.items():
        alvo = os.path.join(raiz, rel)
        if b1 is None: os.remove(alvo)
        else: os.makedirs(os.path.dirname(alvo), exist_ok=True); io.open(alvo, "wb").write(b1)
    for rel in sorted(getattr(TR, "PASTAS", []), key=len, reverse=True):   # a mais funda primeiro
        p = os.path.join(raiz, rel)
        if os.path.isdir(p) and not os.listdir(p): os.rmdir(p)
    json.dump(reg, io.open(os.path.join(antes, "md5.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("APLICADO em %s. Desfazer: python aplicar.py --desfazer%s" % (raiz, " --copia " + copia if copia else ""))


if __name__ == "__main__":
    main()

# -*- coding: utf-8 -*-
# T14 — compilação a seco FORA do Unity, numa cópia (pasta temporária), POR CIMA do T04/T13:
#   copia os arquivos que os dois aplicadores tocam (+ .meta das pastas que saem), aplica o T04/T13 (--aplicar --copia) e depois
#   o T14 (--conferir/--aplicar --copia), compila Assembly-CSharp e Assembly-CSharp-Editor (csc do editor 6000.3.25f1, listas do
#   Unity em Library/Bee) com os arquivos trocados e SEM os apagados, desfaz o T14 e o T04 na cópia e confere o md5. Grava compilacao.txt.
# Uso (com a trava do lote):  [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, datetime, hashlib, subprocess, importlib.util
AQUI = os.path.dirname(os.path.abspath(__file__))
T04 = os.path.abspath(os.path.join(AQUI, "..", "t04_t13_t14_efeitos"))
B19 = os.path.join(AQUI, "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19"); sys.path.insert(0, os.path.abspath(B19))
import provar as P   # csc(), base(), L, SAI, RUIM, confere — o main() dele não roda no import
UN = P.P
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)


def carregar(nome, pasta):
    if pasta not in sys.path: sys.path.insert(0, pasta)
    spec = importlib.util.spec_from_file_location(nome, os.path.join(pasta, "trocas.py"))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m


TR = carregar("trocas_t14", AQUI)
TR4 = carregar("trocas_t04", T04)


def py(pasta, *a):
    r = subprocess.run([sys.executable, os.path.join(pasta, "aplicar.py")] + list(a), capture_output=True, text=True, encoding="utf-8",
                       errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return r.returncode, (r.stdout + r.stderr).strip()


def lista(rsp, saida, c, troca, apagados, novos):
    out = []
    for l in P.base(rsp, saida, c, {}):
        k = l.strip('"').replace("\\", "/")
        if k in apagados: continue
        if k in troca: l = '"%s"' % troca[k]
        out.append(l)
    return out + ['"%s"' % os.path.join(c, r) for r in novos]


def main():
    P.L("T14 compilação a seco (compilar.py), por cima do T04/T13, em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="t14_")
    novos4 = list(getattr(TR4, "NOVOS", {}).keys())
    rels = sorted(({r for r, _, _ in TR.TROCAS} | set(TR.APAGAR) | {r for r, _, _, _ in TR.RENOMEAR}
                   | {r for r, _, _ in TR4.TROCAS} | set(TR4.APAGAR)) - set(novos4))
    ini = {}
    for r in rels:
        d = os.path.join(c, r); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(os.path.join(UN, r), d); ini[r] = md5(d)
    for r in list(TR.APAGAR) + list(TR4.APAGAR) + list(TR.PASTAS):
        shutil.copyfile(os.path.join(UN, r + ".meta"), os.path.join(c, r + ".meta")); ini[r + ".meta"] = md5(os.path.join(c, r + ".meta"))
    r4, o4 = py(T04, "--aplicar", "--copia", c); P.confere(r4 == 0, "T04/T13 --aplicar na cópia (base): código %d" % r4)
    if r4: P.L(o4[-1500:])
    r0, o0 = py(AQUI, "--conferir", "--copia", c); P.confere(r0 == 0, "T14 --conferir na cópia (sobre o T04): código %d" % r0)
    if r0: P.L(o0[-2500:])
    r1, o1 = py(AQUI, "--aplicar", "--copia", c); P.confere(r1 == 0, "T14 --aplicar na cópia %s: código %d" % (c, r1))
    if r1: P.L(o1[-2500:])
    else: P.L("  " + [l for l in o1.splitlines() if "arquivos editados" in l][0])
    r2, _ = py(AQUI, "--aplicar", "--copia", c); P.confere(r2 == 3, "2º --aplicar na cópia recusado (código %d)" % r2)
    r3, _ = py(AQUI); P.confere(r3 == 2, "sem argumento: só mostra o uso (código %d)" % r3)
    if r1 == 0 and r4 == 0:
        sobra = [p for p in TR.PASTAS if os.path.exists(os.path.join(c, p))]
        P.confere(not sobra, "pastas que saem foram removidas na cópia (%d)" % len(TR.PASTAS))
        apag = set(TR.APAGAR) | set(TR4.APAGAR)
        troca = {r: os.path.join(c, r) for r in rels if r not in apag}
        jogo = lista("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca, apag, [r for r in novos4 if "/editor/" not in r.lower()])
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), UN).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca and rel not in apag: jogo.append('"%s"' % rel)
        P.L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [T04+T13+T14]", jogo, c) == 0:
            ed = lista("Assembly-CSharp-Editor.rsp", "ed.dll", c, troca, apag, [r for r in novos4 if "/editor/" in r.lower()])
            ed = [l for l in ed if "Assembly-CSharp.ref.dll" not in l and not (l.startswith("-r:") and l.rstrip('"').endswith("Assembly-CSharp.dll"))]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.L("  Assembly-CSharp-Editor: %d arquivos .cs" % sum(1 for l in ed if l.endswith('.cs"')))
            P.csc("Assembly-CSharp-Editor [contra o Assembly-CSharp T04+T13+T14]", ed, c)
    d, od = py(AQUI, "--desfazer", "--copia", c); P.confere(d == 0, "T14 --desfazer na cópia: código %d" % d)
    if d: P.L(od[-1500:])
    d4, _ = py(T04, "--desfazer", "--copia", c); P.confere(d4 == 0, "T04 --desfazer na cópia: código %d" % d4)
    volta = all(os.path.exists(os.path.join(c, r)) and md5(os.path.join(c, r)) == m for r, m in ini.items())
    P.confere(volta, "depois dos dois desfazer: %d arquivos com o md5 de antes" % len(ini))
    P.L(""); P.L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()

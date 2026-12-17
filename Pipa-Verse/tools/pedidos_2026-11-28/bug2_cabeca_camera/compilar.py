# -*- coding: utf-8 -*-
# BUG2 — compilação a seco FORA do Unity, numa cópia (pasta temporária): copia só os arquivos que o aplicar.py toca, aplica lá
# (--aplicar --copia), compila Assembly-CSharp (csc do editor 6000.3.25f1, lista do Unity em Library/Bee) com os arquivos trocados
# + o novo, compila Assembly-CSharp-Editor contra ele, desfaz na cópia e confere o md5. Grava compilacao.txt.
# Uso (com a trava de compilação do lote):  [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, datetime, hashlib, subprocess
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
B19 = os.path.join(AQUI, "..", "..", "pedidos_2026-11-22", "t26_pipa_parede", "b19"); sys.path.insert(0, os.path.abspath(B19))
import provar as P   # csc(), base(), L, SAI, RUIM — o main() dele não roda no import
import importlib.util as _iu   # o b19 também tem um aplicar.py no sys.path: carrega o DESTA pasta pelo caminho
_sp = _iu.spec_from_file_location("aplicar_bug2", os.path.join(AQUI, "aplicar.py")); TR = _iu.module_from_spec(_sp); _sp.loader.exec_module(TR)
TR.APAGAR = []; TR.NOVOS = {}
UN = P.P
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)


def py(*a):
    r = subprocess.run([sys.executable, os.path.join(AQUI, "aplicar.py")] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace",
                       env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return r.returncode, (r.stdout + r.stderr).strip()


def main():
    P.L("BUG2 compilação a seco (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="bug2_")
    rels = sorted({r for r, _, _ in TR.TROCAS} | set(TR.APAGAR))
    ini = {}
    for r in rels:
        d = os.path.join(c, r); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(os.path.join(UN, r), d); ini[r] = md5(d)
    for r in TR.APAGAR: shutil.copyfile(os.path.join(UN, r + ".meta"), os.path.join(c, r + ".meta"))
    r0, o0 = py("--conferir", "--copia", c); P.confere(r0 == 0, "--conferir na cópia: código %d" % r0)
    r1, o1 = py("--aplicar", "--copia", c); P.confere(r1 == 0, "--aplicar na cópia %s: código %d" % (c, r1))
    if r1: P.L(o1[-1500:])
    r2, _ = py("--aplicar", "--copia", c); P.confere(r2 == 3, "2º --aplicar na cópia recusado (código %d)" % r2)
    r3, _ = py(); P.confere(r3 == 2, "sem argumento: só mostra o uso (código %d)" % r3)
    if r1 == 0:
        troca = {r: os.path.join(c, r) for r in rels}
        jogo = []
        for l in P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {}):
            k = l.strip('"').replace("\\", "/")
            if k in troca: l = '"%s"' % troca[k]
            if k in TR.APAGAR: continue
            jogo.append(l)
        tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
        for d_, _, fs_ in os.walk(P.SCR):      # .cs no disco que a lista do Unity ainda não tem (outra sessão)
            if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
            for f_ in fs_:
                rel = os.path.relpath(os.path.join(d_, f_), UN).replace("\\", "/")
                if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca and rel not in TR.APAGAR: jogo.append('"%s"' % rel)
        for rel in TR.NOVOS: jogo.append('"%s"' % os.path.join(c, rel))
        P.L("  Assembly-CSharp: %d arquivos .cs" % sum(1 for l in jogo if l.endswith('.cs"')))
        if P.csc("Assembly-CSharp [BUG2]", jogo, c) == 0:
            ed = P.base("Assembly-CSharp-Editor.rsp", "ed.dll", c, {})
            ed = [l for l in ed if "Assembly-CSharp.ref.dll" not in l and not (l.startswith("-r:") and l.rstrip('"').endswith("Assembly-CSharp.dll"))]
            ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
            P.csc("Assembly-CSharp-Editor [contra o Assembly-CSharp BUG2]", ed, c)
    d, od = py("--desfazer", "--copia", c); P.confere(d == 0, "--desfazer na cópia: código %d" % d)
    volta = all(md5(os.path.join(c, r)) == ini[r] for r in rels) and not any(os.path.exists(os.path.join(c, r)) for r in TR.NOVOS)
    P.confere(volta, "depois do desfazer: %d arquivos com o md5 de antes e o arquivo novo removido" % len(rels))
    P.L(""); P.L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    sys.exit(1 if P.RUIM[0] else 0)


if __name__ == "__main__":
    main()

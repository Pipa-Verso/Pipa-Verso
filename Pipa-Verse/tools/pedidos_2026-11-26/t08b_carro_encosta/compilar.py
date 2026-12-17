# -*- coding: utf-8 -*-
# T08b — compilação a seco fora do Unity, em CÓPIA: base = patch do T01/T08 (t01_t08_skate_bike/aplicar.py --copia) + o T08b por cima.
#   [ ! -e tools/.PARAR_MEMORIA ] && mkdir tools/.trava_compilar && python compilar.py; rmdir tools/.trava_compilar
import os, sys, io, shutil, tempfile, subprocess, datetime, hashlib
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = r"D:\Pipa Verse\Pipa-Verse"
sys.path.insert(0, os.path.join(RAIZ, r"tools\pedidos_2026-11-22\t26_pipa_parede\b19"))
import provar as P
APL = os.path.join(AQUI, "aplicar.py"); APL01 = os.path.join(RAIZ, r"tools\pedidos_2026-11-26\t01_t08_skate_bike\aplicar.py")
BASE = {"Assets/PipaVerse/Scripts/Skate.cs": r"Skate.cs", "Assets/PipaVerse/Scripts/GTA4/Corpo/QuedaBicicleta.cs": r"GTA4\Corpo\QuedaBicicleta.cs",
        "Assets/PipaVerse/Scripts/Bike/AjustesBike.cs": r"Bike\AjustesBike.cs"}
MEUS = {"Assets/PipaVerse/Scripts/GTA4/Veiculos/AtropelamentoTrafego.cs": r"GTA4\Veiculos\AtropelamentoTrafego.cs",
        "Assets/PipaVerse/Scripts/Trafego/TrafegoCidade.cs": r"Trafego\TrafegoCidade.cs"}
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def py(script, *a):
    r = subprocess.run([sys.executable, script] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace"); return r.returncode, r.stdout + r.stderr

def main():
    L = P.L; ok = P.confere
    L("T08b — compilação a seco (compilar.py) em %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
    c = tempfile.mkdtemp(prefix="t08b_")
    for rel, r in list(BASE.items()) + list(MEUS.items()):
        p = os.path.join(P.SCR, r); shutil.copy2(p, os.path.join(c, os.path.basename(p))); L("projeto: %s md5 %s" % (rel, md5(p)))
    r0, o0 = py(APL01, "--aplicar", "--copia", c); ok(r0 == 0, "base T01/T08 aplicada na cópia (%d)" % r0)
    if r0: L(o0)
    ini = {n: md5(os.path.join(c, n)) for n in os.listdir(c) if n.endswith(".cs")}
    for a in ([], ["--help"], ["--aplcar"], ["--aplicar", "--conferir"]):
        r, _ = py(APL, *a); ok(r == 2, "aplicar.py %s -> código %d (só mostra o uso)" % (" ".join(a) or "(sem argumento)", r))
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T05 outra sessão\n")
    r, _ = py(APL, "--aplicar", "--copia", c)
    ok(r == 3 and all(md5(os.path.join(c, n)) == ini[n] for n in ini) and not os.path.exists(os.path.join(c, "EncostoMontado.cs")), "dono.txt de outro dono: --aplicar RECUSADO (%d), intactos" % r)
    io.open(os.path.join(c, "dono.txt"), "w", encoding="utf-8").write("T08\n")
    r1, o1 = py(APL, "--conferir", "--copia", c); r2, o2 = py(APL, "--aplicar", "--copia", c)
    ok(r1 == 0 and r2 == 0, "--conferir %d, --aplicar %d na cópia %s" % (r1, r2, c)); L(o1.strip()); L(o2.strip())
    r3, _ = py(APL, "--aplicar", "--copia", c); ok(r3 == 3, "2º --aplicar RECUSADO (%d)" % r3)
    troca = {rel: os.path.basename(r) for rel, r in list(BASE.items()) + list(MEUS.items())}
    jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, troca)
    tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}
    for d_, _, fs_ in os.walk(P.SCR):
        if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
        for f_ in fs_:
            rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
            if f_.endswith(".cs") and rel.lower() not in tem and rel not in troca: jogo.append('"%s"' % rel)
    jogo.append('"%s"' % os.path.join(c, "EncostoMontado.cs"))
    L("  Assembly-CSharp: %d arquivos .cs (base T08 + T08b + EncostoMontado.cs novo)" % sum(1 for l in jogo if l.endswith('.cs"')))
    P.csc("Assembly-CSharp [T08+T08b]", jogo, c)
    d, od = py(APL, "--desfazer", "--copia", c)
    ok(d == 0 and all(md5(os.path.join(c, n)) == ini[n] for n in ini) and not os.path.exists(os.path.join(c, "EncostoMontado.cs")),
       "--desfazer (%d): os 2 arquivos voltam ao md5 da base e o EncostoMontado.cs some" % d)
    L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
    io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
    shutil.rmtree(c, ignore_errors=True)
    sys.exit(1 if P.RUIM[0] else 0)

if __name__ == "__main__":
    main()

# -*- coding: utf-8 -*-
# i04 — prova do aplicador.py em CÓPIA (pasta temporária nova): nada é gravado no projeto, na PipaVerse-Web nem na trava real.
# Monta PASTA/Pipa-Verse/{PipaVerse-Unity63/ProjectSettings, tools/web/sincronizar.py} e PASTA/PipaVerse-Web/ProjectSettings com
# CÓPIAS dos arquivos reais e roda: uso, conferir, aplicar, 2º aplicar, web antes do editor, (editor simulado), web, 2º web,
# desfazer antes do i04_desfazer.cs, (i04_desfazer.cs simulado), desfazer — e confere md5 de volta. Saída: teste.txt
import os, sys, io, shutil, tempfile, hashlib, subprocess, py_compile, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); APL = os.path.join(AQUI, "aplicar.py")
REAL = {"orig_ps": r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\ProjectSettings\ProjectSettings.asset",
        "sinc": r"D:\Pipa Verse\Pipa-Verse\tools\web\sincronizar.py",
        "web_ps": r"D:\Pipa Verse\PipaVerse-Web\ProjectSettings\ProjectSettings.asset"}
GUID = "083c5a1e6fcf41e7ad798ceb33cca296"
SAI = []; RUIM = [0]
sys.stdout.reconfigure(encoding="utf-8")
def L(s=""): SAI.append(s); print(s)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest() if os.path.isfile(p) else None
def py(*a):
    r = subprocess.run([sys.executable, APL] + list(a), capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return r.returncode, r.stdout + r.stderr
def confere(ok, t): L(("OK    " if ok else "FALHA ") + t); RUIM[0] += 0 if ok else 1

base = tempfile.mkdtemp(prefix="i04_")
P = {"orig_ps": os.path.join(base, r"Pipa-Verse\PipaVerse-Unity63\ProjectSettings\ProjectSettings.asset"),
     "sinc": os.path.join(base, r"Pipa-Verse\tools\web\sincronizar.py"),
     "web_ps": os.path.join(base, r"PipaVerse-Web\ProjectSettings\ProjectSettings.asset")}
for k in P: os.makedirs(os.path.dirname(P[k]), exist_ok=True); shutil.copy2(REAL[k], P[k])
os.makedirs(os.path.join(base, r"Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse")); os.makedirs(os.path.join(base, r"PipaVerse-Web\Assets\PipaVerse"))
m0 = {k: md5(P[k]) for k in P}
L("i04 — teste do aplicar.py em cópia %s (%s)" % (base, datetime.datetime.now().strftime("%d/%m/%Y %H:%M")))
for k in P: L("  partida %s md5 %s (real %s)" % (k, m0[k], md5(REAL[k])))
for a in ([], ["--help"], ["--aplicar", "--web"]):
    r, o = py(*a); confere(r == 2, "aplicar.py %s -> código %d (só mostra o uso)" % (" ".join(a) or "(sem argumento)", r))
r, o = py("--conferir", "--copia", base); confere(r == 0 and "PASSO 1 (--aplicar) pode aplicar" in o, "--conferir -> %d" % r); L("        " + o.strip().replace("\n", "\n        "))
r, o = py("--aplicar", "--copia", base); confere(r == 0, "--aplicar -> %d" % r)
ic = os.path.join(base, r"Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\UI\Icone\pipaverso_icon.png")
confere(md5(ic) == md5(r"D:\Pipa Verse\pipaverso_icon.png"), "textura no Assets da cópia = pipaverso_icon.png do Eduardo (md5 %s)" % md5(ic))
try: py_compile.compile(P["sinc"], doraise=True); confere(True, "sincronizar.py com o remendo compila (py_compile)")
except Exception as e: confere(False, "sincronizar.py com o remendo: %s" % e)
# o remendo, rodado sozinho sobre a cópia, põe a textura na lista (o .meta e o das pastas-mãe entram pelo laço de metas que vem logo depois)
t = io.open(P["sinc"], encoding="utf-8").read(); ini = t.index("    # 29/11/2026 (i04"); fim = t.index("    # metas dos arquivos e de todas")
ns = {"os": os, "ORIG": os.path.join(base, r"Pipa-Verse\PipaVerse-Unity63"), "lista": set()}
import textwrap; exec(textwrap.dedent(t[ini:fim]), ns)
confere(ns["lista"] == {"Assets/PipaVerse/UI/Icone/pipaverso_icon.png"}, "remendo do sincronizar põe na lista: %s" % sorted(ns["lista"]))
r, o = py("--aplicar", "--copia", base); confere(r == 3, "2º --aplicar RECUSADO (%d)" % r)
r, o = py("--web", "--copia", base); confere(r == 3 and "i04_aplicar.cs" in o, "--web antes do i04_aplicar.cs no editor: RECUSADO (%d)" % r)
# editor simulado (o i04_aplicar.cs grava o bloco pelo próprio Unity; aqui só um bloco com o guid para provar o transplante)
s = io.open(P["orig_ps"], encoding="utf-8", newline="").read(); ps_ed = s.replace("  m_BuildTargetIcons: []\n",
    "  m_BuildTargetIcons:\n  - m_BuildTarget: \n    m_Icons:\n    - serializedVersion: 2\n      m_Icon: {fileID: 2800000, guid: %s, type: 3}\n      m_Width: 128\n      m_Height: 128\n      m_Kind: 0\n"
    "  - m_BuildTarget: Standalone\n    m_Icons:\n    - serializedVersion: 2\n      m_Icon: {fileID: 2800000, guid: %s, type: 3}\n      m_Width: 1024\n      m_Height: 1024\n      m_Kind: 0\n" % (GUID, GUID))
io.open(P["orig_ps"], "w", encoding="utf-8", newline="").write(ps_ed)
r, o = py("--web", "--copia", base); confere(r == 0, "--web (depois do editor simulado) -> %d" % r)
w = io.open(P["web_ps"], encoding="utf-8", newline="").read()
confere(w.count(GUID) == 2 and len(w.splitlines()) == len(io.open(REAL["web_ps"], encoding="utf-8", newline="").read().splitlines()) + 14,
        "ProjectSettings da cópia: guid 2 vezes, +14 linhas (só o bloco m_BuildTargetIcons trocado)")
d = [l for l in w.splitlines() if l not in set(io.open(REAL["web_ps"], encoding="utf-8").read().splitlines())]
confere(all(("m_" in l or "serializedVersion" in l or l.strip().startswith("-")) for l in d), "linhas novas na cópia são só do bloco: %d" % len(d))
wi = os.path.join(base, r"PipaVerse-Web\Assets\PipaVerse\UI\Icone\pipaverso_icon.png.meta"); confere(md5(wi) == md5(os.path.join(AQUI, "pipaverso_icon.png.meta")), "textura + .meta na PipaVerse-Web da cópia")
r, o = py("--web", "--copia", base); confere(r == 3, "2º --web RECUSADO (%d)" % r)
r, o = py("--desfazer", "--copia", base); confere(r == 3 and "i04_desfazer.cs" in o, "--desfazer com o ícone ainda no ProjectSettings do original: RECUSADO depois de devolver a cópia (%d)" % r)
confere(md5(P["web_ps"]) == m0["web_ps"], "cópia da build: ProjectSettings de volta ao md5 de partida")
shutil.copy2(REAL["orig_ps"], P["orig_ps"])   # i04_desfazer.cs simulado
r, o = py("--desfazer", "--copia", base); confere(r == 0, "--desfazer -> %d" % r)
for k in P: confere(md5(P[k]) == m0[k], "%s de volta: md5 %s" % (k, md5(P[k])))
confere(not os.path.exists(os.path.join(base, r"Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\UI")) and not os.path.exists(os.path.join(base, r"PipaVerse-Web\Assets\PipaVerse\UI")), "pastas UI/Icone apagadas nas duas")
L(""); L("RESULTADO: %s" % ("TUDO OK" if RUIM[0] == 0 else "%d FALHA(S)" % RUIM[0]))
io.open(os.path.join(AQUI, "teste.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
shutil.rmtree(base, ignore_errors=True)
sys.exit(1 if RUIM[0] else 0)

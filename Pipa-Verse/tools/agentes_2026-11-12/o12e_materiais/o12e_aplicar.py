# o12e (12/11/2026) — aplica a lista de materiais (o12e_lista.tsv) por edição de texto dos .mat (sem carregar nada no Unity).
# Uso: python o12e_aplicar.py aplicar | desfazer | conferir
# TSV: caminho \t tipo(gltf|lit) \t metal(-1 = não mexe) \t lisura(-1 = não mexe) \t tirar_mapa(0/1) \t refl_off(0/1)
# Cópia de cada .mat (e .meta) antes: tools/agentes_2026-11-12/o12e_materiais_antes/<caminho>
import sys, os, re, shutil
RAIZ = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/"
AQUI = os.path.dirname(os.path.abspath(__file__))
BK = os.path.join(os.path.dirname(AQUI), "o12e_materiais_antes")
LISTA = os.path.join(AQUI, sys.argv[2] if len(sys.argv) > 2 else "o12e_lista.tsv")

def linhas():
    for l in open(LISTA, encoding="utf-8"):
        c = l.rstrip("\n").split("\t")
        if len(c) >= 6: yield c[0], c[1], float(c[2]), float(c[3]), c[4] == "1", c[5] == "1"

def fmt(v): return ("%.3f" % v).rstrip("0").rstrip(".") if v not in (0, 1) else str(int(v))

def troca_float(t, nome, v):
    novo, n = re.subn(r"(\n\s+- " + re.escape(nome) + r": )[-0-9.eE]+", lambda m: m.group(1) + fmt(v), t)
    if n == 0: raise Exception("sem " + nome)
    return novo

def add_kw(t, kw):
    m = re.search(r"\n  m_ValidKeywords:( \[\])?\n((?:  - .*\n)*)", t)
    if not m: raise Exception("sem m_ValidKeywords")
    atuais = re.findall(r"  - (.*)\n", m.group(2))
    if kw in atuais: return t
    lista = sorted(atuais + [kw])
    bloco = "\n  m_ValidKeywords:\n" + "".join("  - %s\n" % k for k in lista)
    t = t[:m.start()] + bloco + t[m.end():]
    # tira de m_InvalidKeywords se estiver lá
    t = re.sub(r"(\n  m_InvalidKeywords:\n(?:  - .*\n)*?)  - " + re.escape(kw) + r"\n", r"\1", t)
    return t

def aplicar():
    n = 0
    for p, tipo, met, smo, tirar, refl in linhas():
        src = RAIZ + p; dst = os.path.join(BK, p)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst):  # nunca sobrescreve a cópia original
            shutil.copy2(src, dst); shutil.copy2(src + ".meta", dst + ".meta")
        t = open(src, encoding="utf-8", newline="").read()
        if tipo == "gltf":
            if met >= 0: t = troca_float(t, "metallicFactor", met)
            if smo >= 0: t = troca_float(t, "roughnessFactor", round(1 - smo, 3))
            if tirar:
                t, k = re.subn(r"(- metallicRoughnessTexture:\n\s+m_Texture: )\{[^}]*\}", r"\1{fileID: 0}", t)
                if k != 1: raise Exception("mapa? " + p)
        else:
            if met >= 0: t = troca_float(t, "_Metallic", met)
            if smo >= 0: t = troca_float(t, "_Smoothness", smo)
            if refl:
                t = troca_float(t, "_EnvironmentReflections", 0); t = troca_float(t, "_SpecularHighlights", 0)
                t = add_kw(t, "_ENVIRONMENTREFLECTIONS_OFF"); t = add_kw(t, "_SPECULARHIGHLIGHTS_OFF")
        open(src, "w", encoding="utf-8", newline="").write(t); n += 1
    print("aplicados", n)

def desfazer():
    n = 0
    for p, *_ in linhas():
        b = os.path.join(BK, p)
        if os.path.exists(b): shutil.copy2(b, RAIZ + p); n += 1
    print("restaurados", n, "(depois: AssetDatabase.Refresh no editor)")

def conferir():
    ok = ruim = 0
    for p, tipo, met, smo, tirar, refl in linhas():
        t = open(RAIZ + p, encoding="utf-8").read()
        def f(nome):
            m = re.search(r"\n\s+- " + re.escape(nome) + r": ([-0-9.eE]+)", t); return float(m.group(1))
        bom = True
        if tipo == "gltf":
            if met >= 0 and abs(f("metallicFactor") - met) > 1e-3: bom = False
            if smo >= 0 and abs(1 - f("roughnessFactor") - smo) > 1e-3: bom = False
            if tirar and not re.search(r"- metallicRoughnessTexture:\n\s+m_Texture: \{fileID: 0\}", t): bom = False
        else:
            if met >= 0 and abs(f("_Metallic") - met) > 1e-3: bom = False
            if smo >= 0 and abs(f("_Smoothness") - smo) > 1e-3: bom = False
            if refl and ("_ENVIRONMENTREFLECTIONS_OFF" not in t or f("_EnvironmentReflections") != 0): bom = False
        if bom: ok += 1
        else: ruim += 1; print("DIFERENTE", p)
    print("conferidos ok", ok, "diferentes", ruim)

{"aplicar": aplicar, "desfazer": desfazer, "conferir": conferir}[sys.argv[1]]()

# -*- coding: utf-8 -*-
# i04 (29/11/2026) — ícone do jogo (pipaverso_icon.png) no .exe do Windows, na janela e na barra de tarefas.
#
# USO (sem modo = só mostra isto, não grava nada; código 2):
#   python aplicar.py --conferir            diz o que mudaria (projeto original e cópia da build), não grava
#   python aplicar.py --aplicar             PASSO 1 (Unity FECHADO + trava com "I04" no dono.txt):
#                                           - PipaVerse-Unity63/Assets/PipaVerse/UI/Icone/pipaverso_icon.png (+ .meta e metas das pastas)
#                                           - tools/web/sincronizar.py: leva a pasta do ícone para a cópia (recusa se o md5 de partida mudou)
#   (PASSO 2, editor do original ABERTO:  bash tools/rs.sh ".../i04_icone/i04_aplicar.cs" 120   -> PlayerSettings.SetIcons; feche o editor)
#   python aplicar.py --web                 PASSO 3 (Unity FECHADO + trava): leva à cópia D:\Pipa Verse\PipaVerse-Web a textura (+metas) e
#                                           copia o bloco m_BuildTargetIcons do ProjectSettings.asset do original (gravado pelo passo 2)
#                                           para o ProjectSettings.asset da cópia — os scripts de build (build18.sh) guardam e DEVOLVEM as
#                                           ProjectSettings próprias da cópia depois do sincronizar.py, então o ícone tem de estar nelas.
#   python aplicar.py --desfazer            volta tudo o que este aplicador gravou (original e cópia), pelos md5 de antes/
#                                           (rodar ANTES o i04_desfazer.cs no editor para tirar o ícone das ProjectSettings do original)
#   --copia PASTA                           com qualquer modo: PASTA faz as vezes de D:\Pipa Verse (PASTA/Pipa-Verse/... e
#                                           PASTA/PipaVerse-Web/...), sem trava nem tasklist — para testar/compilar numa cópia.
import os, sys, io, json, shutil, hashlib, subprocess

AQUI = os.path.dirname(os.path.abspath(__file__))
TAREFA = "I04"
GUID = "083c5a1e6fcf41e7ad798ceb33cca296"
SINC_MD5_PARTIDA = "00aaa351f49827ab3f41df28ccbce975"   # tools/web/sincronizar.py em 29/11/2026 19:50
ANCORA = "    # metas dos arquivos e de todas as pastas-mãe\n"
MARCA = "# 29/11/2026 (i04, ícone do jogo)"
REMENDO = ("    # 29/11/2026 (i04, ícone do jogo): a textura do ícone só é citada pelo ProjectSettings (PlayerSettings.SetIcons), não por\n"
           "    # cena — não entra na dependencias.txt; sem isto a cópia não a recebia (e a apagava) e o .exe saía com o ícone do Unity\n"
           "    for r, ds, fs in os.walk(os.path.join(ORIG, 'Assets', 'PipaVerse', 'UI', 'Icone')):\n"
           "        for f in fs:\n"
           "            if not f.endswith('.meta'): lista.add(os.path.relpath(os.path.join(r, f), ORIG).replace(os.sep, '/'))\n")
# arquivo da pasta i04_icone -> caminho relativo dentro de Assets
ARQS = [("UI.meta", "Assets/PipaVerse/UI.meta"), ("Icone.meta", "Assets/PipaVerse/UI/Icone.meta"),
        ("pipaverso_icon.png", "Assets/PipaVerse/UI/Icone/pipaverso_icon.png"),
        ("pipaverso_icon.png.meta", "Assets/PipaVerse/UI/Icone/pipaverso_icon.png.meta")]
PASTAS = ["Assets/PipaVerse/UI/Icone", "Assets/PipaVerse/UI"]   # apagadas no desfazer se ficarem vazias (filha antes da mãe)


LF = chr(10); CRLF = chr(13) + chr(10)
def fim_linha(t): return CRLF if CRLF in t else LF
def ancora(t): return ANCORA.replace(LF, fim_linha(t))
def remendo(t): return REMENDO.replace(LF, fim_linha(t))   # sincronizar.py é CRLF: o remendo segue o fim de linha do arquivo


def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest() if os.path.isfile(p) else None


def caminhos(copia):
    base = copia if copia else r"D:\Pipa Verse"
    repo = os.path.join(base, "Pipa-Verse")
    return dict(orig=os.path.join(repo, "PipaVerse-Unity63"), sinc=os.path.join(repo, "tools", "web", "sincronizar.py"),
                web=os.path.join(base, "PipaVerse-Web"), trava=os.path.join(repo, "tools", ".trava_unity", "dono.txt"),
                antes=os.path.join(copia, "antes_i04") if copia else os.path.join(AQUI, "antes"))


def pode_gravar(c, copia):
    if copia: return True
    if not os.path.isfile(c["trava"]) or TAREFA.lower() not in io.open(c["trava"], encoding="utf-8", errors="ignore").read().lower():
        print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não cita %s" % TAREFA); return False
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="ignore")
    if "unity.exe" in r.stdout.lower():
        print("RECUSADO: Unity.exe aberto (tasklist) — feche o editor antes"); return False
    return True


def bloco_icones(texto):
    """(início, fim) das linhas do bloco 'm_BuildTargetIcons:' do ProjectSettings.asset (a lista do Unity fica no mesmo recuo, com '- ')."""
    ls = texto.splitlines(True)
    ini = [i for i, l in enumerate(ls) if l.startswith("  m_BuildTargetIcons:")]
    if len(ini) != 1: return None
    i = ini[0] + 1
    while i < len(ls) and (ls[i].startswith("   ") or ls[i].startswith("  - ")): i += 1
    return ls, ini[0], i


def registro(c):
    p = os.path.join(c["antes"], "registro.json")
    return json.load(open(p, encoding="utf-8")) if os.path.isfile(p) else {}


def salvar_registro(c, reg):
    os.makedirs(c["antes"], exist_ok=True)
    json.dump(reg, open(os.path.join(c["antes"], "registro.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


def plano_original(c):
    msgs, ok = [], True
    for f, rel in ARQS:
        d = os.path.join(c["orig"], rel)
        if os.path.exists(d): msgs.append("JÁ EXISTE (recusa): " + d); ok = False
        else: msgs.append("cria " + d)
    m = md5(c["sinc"]); t = io.open(c["sinc"], encoding="utf-8", newline="").read() if m else ""
    if MARCA in t: msgs.append("sincronizar.py JÁ tem o remendo i04 (recusa)"); ok = False
    elif m != SINC_MD5_PARTIDA: msgs.append("sincronizar.py md5 %s DIFERENTE do de partida %s (recusa: outra tarefa mexeu; refazer o remendo)" % (m, SINC_MD5_PARTIDA)); ok = False
    elif t.count(ancora(t)) != 1: msgs.append("sincronizar.py: âncora não encontrada uma única vez (recusa)"); ok = False
    else: msgs.append("sincronizar.py (md5 %s): +5 linhas antes de '# metas dos arquivos...' (walk em Assets/PipaVerse/UI/Icone)" % m)
    return ok, msgs


def plano_web(c):
    msgs, ok = [], True
    po = os.path.join(c["orig"], "ProjectSettings", "ProjectSettings.asset"); pw = os.path.join(c["web"], "ProjectSettings", "ProjectSettings.asset")
    for f, rel in ARQS:
        o = os.path.join(c["orig"], rel)
        if not os.path.isfile(o): msgs.append("FALTA no original (rode --aplicar antes): " + o); ok = False
        elif os.path.exists(os.path.join(c["web"], rel)) and md5(os.path.join(c["web"], rel)) != md5(o): msgs.append("JÁ EXISTE diferente na cópia (recusa): " + rel); ok = False
        else: msgs.append("copia para a cópia: " + rel)
    if not os.path.isfile(po) or not os.path.isfile(pw): return False, msgs + ["ProjectSettings.asset não encontrado"]
    bo = bloco_icones(io.open(po, encoding="utf-8", newline="").read()); bw = bloco_icones(io.open(pw, encoding="utf-8", newline="").read())
    if not bo or not bw: return False, msgs + ["bloco m_BuildTargetIcons não encontrado (uma vez) num dos ProjectSettings.asset"]
    novo = "".join(bo[0][bo[1]:bo[2]]); velho = "".join(bw[0][bw[1]:bw[2]])
    n = novo.count(GUID)
    if n < 2: msgs.append("ProjectSettings do ORIGINAL cita o guid do ícone %d vez(es): rode antes o i04_aplicar.cs no editor (passo 2)" % n); ok = False
    elif GUID in velho: msgs.append("ProjectSettings da cópia JÁ tem o ícone (recusa)"); ok = False
    else: msgs.append("ProjectSettings da cópia (md5 %s): bloco m_BuildTargetIcons (%d linhas) -> o do original (%d linhas, guid %d vezes)" % (md5(pw), bw[2] - bw[1], bo[2] - bo[1], n))
    return ok, msgs


def aplicar_original(c):
    reg = registro(c); os.makedirs(c["antes"], exist_ok=True)
    shutil.copy2(c["sinc"], os.path.join(c["antes"], "sincronizar.py"))
    t = io.open(c["sinc"], encoding="utf-8", newline="").read()
    io.open(c["sinc"], "w", encoding="utf-8", newline="").write(t.replace(ancora(t), remendo(t) + ancora(t)))
    criados = []
    for f, rel in ARQS:
        d = os.path.join(c["orig"], rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        shutil.copy2(os.path.join(AQUI, f), d); criados.append(rel)
    reg["original"] = dict(sinc_antes=SINC_MD5_PARTIDA, sinc_depois=md5(c["sinc"]), criados=criados)
    salvar_registro(c, reg)
    print("OK --aplicar: %d arquivos em Assets; sincronizar.py %s -> %s" % (len(criados), SINC_MD5_PARTIDA, reg["original"]["sinc_depois"]))
    print("PRÓXIMO: abrir o editor do original e rodar  bash tools/rs.sh \"%s\" 120 ; fechar o editor; depois  python aplicar.py --web" % os.path.join(AQUI, "i04_aplicar.cs").replace("\\", "/"))


def aplicar_web(c):
    reg = registro(c); os.makedirs(c["antes"], exist_ok=True)
    po = os.path.join(c["orig"], "ProjectSettings", "ProjectSettings.asset"); pw = os.path.join(c["web"], "ProjectSettings", "ProjectSettings.asset")
    shutil.copy2(pw, os.path.join(c["antes"], "ProjectSettings_web.asset"))
    bo = bloco_icones(io.open(po, encoding="utf-8", newline="").read()); ls, a, b = bloco_icones(io.open(pw, encoding="utf-8", newline="").read())
    md5_antes = md5(pw)
    io.open(pw, "w", encoding="utf-8", newline="").write("".join(ls[:a] + bo[0][bo[1]:bo[2]] + ls[b:]))
    criados = []
    for f, rel in ARQS:
        d = os.path.join(c["web"], rel)
        if os.path.isfile(d): continue
        os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(c["orig"], rel), d); criados.append(rel)
    reg["web"] = dict(ps_antes=md5_antes, ps_depois=md5(pw), criados=criados)
    salvar_registro(c, reg)
    print("OK --web: ProjectSettings da cópia %s -> %s; %d arquivos copiados para a cópia" % (md5_antes, reg["web"]["ps_depois"], len(criados)))


def apagar(base, rels):
    for rel in rels:
        p = os.path.join(base, rel)
        if os.path.isfile(p): os.remove(p)
    for rel in PASTAS:
        p = os.path.join(base, rel)
        if os.path.isdir(p) and not os.listdir(p): os.rmdir(p)


def desfazer(c):
    reg = registro(c)
    if not reg: print("nada a desfazer (sem antes/registro.json)"); return 0
    ruim = 0
    if "web" in reg:
        pw = os.path.join(c["web"], "ProjectSettings", "ProjectSettings.asset")
        if md5(pw) == reg["web"]["ps_depois"]:
            shutil.copy2(os.path.join(c["antes"], "ProjectSettings_web.asset"), pw); print("cópia: ProjectSettings.asset devolvido (md5 %s)" % md5(pw))
        else:
            print("cópia: ProjectSettings.asset mudou depois do i04 (md5 %s): NÃO devolvido inteiro — tire o ícone à mão (bloco m_BuildTargetIcons)" % md5(pw)); ruim = 1
        apagar(c["web"], reg["web"]["criados"]); print("cópia: %d arquivos do ícone apagados" % len(reg["web"]["criados"]))
        del reg["web"]
    if "original" in reg:
        po = os.path.join(c["orig"], "ProjectSettings", "ProjectSettings.asset")
        if md5(po) and GUID in io.open(po, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: o ProjectSettings do original ainda cita o ícone — rode antes o i04_desfazer.cs no editor"); salvar_registro(c, reg); return 3
        if md5(c["sinc"]) == reg["original"]["sinc_depois"]:
            shutil.copy2(os.path.join(c["antes"], "sincronizar.py"), c["sinc"]); print("sincronizar.py devolvido (md5 %s)" % md5(c["sinc"]))
        else:
            t = io.open(c["sinc"], encoding="utf-8", newline="").read()
            if remendo(t) in t: io.open(c["sinc"], "w", encoding="utf-8", newline="").write(t.replace(remendo(t), "")); print("sincronizar.py mudou depois do i04: só o remendo i04 retirado")
            else: print("sincronizar.py: remendo i04 não encontrado"); ruim = 1
        apagar(c["orig"], reg["original"]["criados"]); print("original: %d arquivos do ícone apagados" % len(reg["original"]["criados"]))
        del reg["original"]
    salvar_registro(c, reg)
    return ruim


def main(a):
    copia = None
    if "--copia" in a:
        i = a.index("--copia")
        if i + 1 >= len(a): print(__doc__ or ""); return 2
        copia = os.path.abspath(a[i + 1]); a = a[:i] + a[i + 2:]
    modos = [x for x in a if x in ("--conferir", "--aplicar", "--web", "--desfazer")]
    if len(modos) != 1 or len(a) != 1:
        print(io.open(os.path.abspath(__file__), encoding="utf-8").read().split("import os")[0]); return 2
    c = caminhos(copia); m = modos[0]
    if m == "--conferir":
        ok1, m1 = plano_original(c); ok2, m2 = plano_web(c)
        print("== PASSO 1 (--aplicar) %s" % ("pode aplicar" if ok1 else "NÃO aplicável agora")); [print("  " + x) for x in m1]
        print("== PASSO 3 (--web) %s" % ("pode aplicar" if ok2 else "NÃO aplicável agora")); [print("  " + x) for x in m2]
        return 0
    if m == "--desfazer":
        if not pode_gravar(c, copia): return 3
        return desfazer(c)
    ok, msgs = plano_original(c) if m == "--aplicar" else plano_web(c)
    if not ok:
        print("RECUSADO:"); [print("  " + x) for x in msgs]; return 3
    if not pode_gravar(c, copia): return 3
    aplicar_original(c) if m == "--aplicar" else aplicar_web(c)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

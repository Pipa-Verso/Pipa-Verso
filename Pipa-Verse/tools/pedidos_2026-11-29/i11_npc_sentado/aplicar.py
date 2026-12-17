# -*- coding: utf-8 -*-
"""i11 (29/11/2026) — NPC sentado (encaixe no banco; ninguém anda/desliza sentado): aplicador blindado.

  python aplicar.py --conferir              diz o que mudaria (não grava)
  python aplicar.py --aplicar               grava em PipaVerse-Unity63/Assets (exige tools/.trava_unity/dono.txt com "i11" e Unity FECHADO)
  python aplicar.py --desfazer              volta os originais (só se o arquivo no projeto for exatamente o que o i11 gravou)
  ... --copia PASTA                         o mesmo numa cópia: os arquivos são PASTA/<nome>.cs e a trava é PASTA/dono.txt (se existir)
Sem modo = só mostra isto (código 2). Códigos: 0 ok, 1 md5 de partida diferente, 2 uso, 3 trava/Unity.
Muda só 4 scripts (nada de cena, prefab, json, nem os arquivos de população PopCiclo/ReguladorPedestres/SorteioCalcada):
  Assets/PipaVerse/Scripts/Morador.cs
  Assets/PipaVerse/Scripts/Mundo/AssentoNpc.cs
  Assets/PipaVerse/Scripts/Mundo/VidaNpc.cs
  Assets/PipaVerse/Scripts/GTA4/Populacao/OcupanteCenario.cs
Não precisa regerar os setores (só código).
"""
import os, sys, io, hashlib, shutil, subprocess

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
SCR = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")
TRAVA = os.path.join(RAIZ, "tools", ".trava_unity", "dono.txt")
TAREFA = "i11"
# nome -> caminho dentro de Scripts
ARQS = {
    "Morador.cs": "Morador.cs",
    "AssentoNpc.cs": os.path.join("Mundo", "AssentoNpc.cs"),
    "VidaNpc.cs": os.path.join("Mundo", "VidaNpc.cs"),
    "OcupanteCenario.cs": os.path.join("GTA4", "Populacao", "OcupanteCenario.cs"),
}
# md5 de partida (projeto em 29–30/11/2026, iguais aos de antes/; nenhum dos 4 tinha mudança não commitada)
MD5_ANTES = {
    "Morador.cs": "4e0fa84c07060877c152117dc43365f4",
    "AssentoNpc.cs": "68bba678bc13c630230f73689d96de5e",
    "VidaNpc.cs": "c75e22810fa0e91f606317b41adc8da7",
    "OcupanteCenario.cs": "a9d4b6e0d040ce9cc09391a2b80f3011",
}


def md5(p):
    return hashlib.md5(open(p, "rb").read()).hexdigest() if os.path.exists(p) else "(não existe)"


def uso():
    print(__doc__); sys.exit(2)


def unity_aberto():
    try:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="replace")
        return "unity.exe" in r.stdout.lower()
    except Exception:
        return True   # sem como conferir = não grava


def main():
    a = sys.argv[1:]
    modos = [m for m in ("--conferir", "--aplicar", "--desfazer") if m in a]
    conhecidos = {"--conferir", "--aplicar", "--desfazer", "--copia"}
    copia = None
    if "--copia" in a:
        i = a.index("--copia")
        if i + 1 >= len(a): uso()
        copia = a[i + 1]; a = a[:i] + a[i + 2:]
    if len(modos) != 1 or any(x not in conhecidos for x in a): uso()
    modo = modos[0]
    alvo = (lambda n: os.path.join(copia, n)) if copia else (lambda n: os.path.join(SCR, ARQS[n]))
    MD5_NOVO = {n: md5(os.path.join(AQUI, "novo", n)) for n in ARQS}
    for n in ARQS:
        if md5(os.path.join(AQUI, "antes", n)) != MD5_ANTES[n]:
            print("RECUSADO: antes/%s não é o original guardado" % n); sys.exit(1)

    estado = {n: md5(alvo(n)) for n in ARQS}
    for n in ARQS:
        e = estado[n]
        tag = "original" if e == MD5_ANTES[n] else "já com o i11" if e == MD5_NOVO[n] else "DIFERENTE (outra tarefa mexeu?)"
        print("%s: md5 %s — %s" % (alvo(n), e, tag))

    if modo == "--conferir":
        for n in ARQS:
            if estado[n] == MD5_ANTES[n]: print("  --aplicar trocaria %s pelo novo/%s (md5 %s)" % (n, n, MD5_NOVO[n]))
        print("conferir: nada gravado"); sys.exit(0)

    # trava: na cópia, só se houver dono.txt nela; no projeto, sempre, e Unity fechado
    if copia:
        dono = os.path.join(copia, "dono.txt")
        if os.path.exists(dono) and TAREFA not in io.open(dono, encoding="utf-8", errors="replace").read():
            print("RECUSADO: dono.txt da cópia é de outra tarefa"); sys.exit(3)
    else:
        if not os.path.exists(TRAVA) or TAREFA not in io.open(TRAVA, encoding="utf-8", errors="replace").read():
            print("RECUSADO: pegue a trava (tools/.trava_unity/dono.txt com \"%s\")" % TAREFA); sys.exit(3)
        if unity_aberto():
            print("RECUSADO: Unity aberto (feche antes de gravar .cs em Assets)"); sys.exit(3)

    if modo == "--aplicar":
        if any(estado[n] != MD5_ANTES[n] for n in ARQS):
            print("RECUSADO: md5 de partida diferente do original (nada gravado)"); sys.exit(1)
        for n in ARQS:
            shutil.copyfile(os.path.join(AQUI, "novo", n), alvo(n)); print("  gravado %s" % alvo(n))
    else:
        if any(estado[n] != MD5_NOVO[n] for n in ARQS):
            print("RECUSADO: o arquivo no alvo não é o que o i11 gravou (nada desfeito)"); sys.exit(1)
        for n in ARQS:
            shutil.copyfile(os.path.join(AQUI, "antes", n), alvo(n)); print("  devolvido %s" % alvo(n))
    for n in ARQS: print("  %s md5 agora %s" % (n, md5(alvo(n))))
    sys.exit(0)


if __name__ == "__main__":
    main()

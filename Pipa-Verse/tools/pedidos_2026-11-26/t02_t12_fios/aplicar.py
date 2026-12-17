# -*- coding: utf-8 -*-
# T02 (26/11/2026) — aplicador blindado do FiosLod.cs corrigido (pontos pretos parados no céu).
# Troca SÓ Assets/PipaVerse/Scripts/FiosLod.cs pela cópia novo/FiosLod.cs. Nenhuma cena muda; não precisa regerar setores.
#   python aplicar.py --conferir            diz o que mudaria (não grava)
#   python aplicar.py --aplicar             grava (exige tools/.trava_unity/dono.txt com "T02" e o Unity FECHADO)
#   python aplicar.py --desfazer            volta a cópia de antes (antes/FiosLod_<md5>.cs), conferindo o md5
#   python aplicar.py --conferir|--aplicar|--desfazer --copia PASTA   o mesmo numa cópia (PASTA/FiosLod.cs; trava = PASTA/dono.txt)
# Sem modo = só mostra o uso (código 2). Códigos: 0 ok, 2 uso, 3 recusado (trava/Unity/estado), 4 PARAR_MEMORIA.
import os, sys, io, hashlib, shutil, subprocess
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
ALVO = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "FiosLod.cs")
NOVO = os.path.join(AQUI, "novo", "FiosLod.cs"); ANTES = os.path.join(AQUI, "antes")
TRAVA = os.path.join(RAIZ, "tools", ".trava_unity", "dono.txt"); PARAR = os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")
MD5_BASE = "9bb1549611cb3554f41e5fcf2a22f2c1"      # FiosLod.cs do commit 620102ceb (o que a correção edita)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def unity_aberto():
    try: o = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="replace").stdout
    except Exception: return True
    return "Unity.exe" in o
def main(a):
    modos = [m for m in ("--conferir", "--aplicar", "--desfazer") if m in a]
    if len(modos) != 1 or any(x.startswith("--") and x not in ("--conferir", "--aplicar", "--desfazer", "--copia") for x in a):
        print(__doc__ or open(__file__, encoding="utf-8").read().split("import os")[0]); return 2
    modo = modos[0]; copia = a[a.index("--copia") + 1] if "--copia" in a else None
    alvo = os.path.join(copia, "FiosLod.cs") if copia else ALVO; trava = os.path.join(copia, "dono.txt") if copia else TRAVA
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA"); return 4
    m_alvo = md5(alvo) if os.path.exists(alvo) else None; m_novo = md5(NOVO)
    print(f"alvo {alvo}\n  md5 hoje {m_alvo} | base {MD5_BASE} | corrigido {m_novo}")
    if modo == "--conferir":
        if m_alvo == m_novo: print("JÁ APLICADO (nada a fazer)")
        elif m_alvo == MD5_BASE: print("MUDARIA: FiosLod.cs -> novo/FiosLod.cs (filhos _1/_2 do glTF fora do LOD do pai ganham LOD próprio)")
        else: print("RECUSARIA: FiosLod.cs não é o da base (outra sessão mexeu) — não sobrescrevo")
        return 0
    if not copia and unity_aberto(): print("RECUSADO: Unity aberto (o .cs só entra com o editor fechado)"); return 3
    dono = io.open(trava, encoding="utf-8").read() if os.path.exists(trava) else ""
    if "T02" not in dono: print(f"RECUSADO: trava sem 'T02' ({trava}: {dono.strip()[:60] or 'livre'})"); return 3
    if modo == "--aplicar":
        if m_alvo != MD5_BASE: print("RECUSADO: FiosLod.cs não está no md5 da base (já aplicado ou mudado por outra sessão)"); return 3
        os.makedirs(ANTES, exist_ok=True); shutil.copy2(alvo, os.path.join(ANTES, f"FiosLod_{m_alvo}.cs"))
        shutil.copy2(NOVO, alvo); print(f"APLICADO: md5 {md5(alvo)}; cópia de antes em antes/FiosLod_{m_alvo}.cs"); return 0
    # --desfazer
    if m_alvo != m_novo: print("RECUSADO: FiosLod.cs não é o corrigido (nada meu para desfazer)"); return 3
    c = os.path.join(ANTES, f"FiosLod_{MD5_BASE}.cs")
    if not os.path.exists(c) or md5(c) != MD5_BASE: print("RECUSADO: falta a cópia de antes com o md5 da base"); return 3
    shutil.copy2(c, alvo); print(f"DESFEITO: md5 {md5(alvo)}"); return 0
if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

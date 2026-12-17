# -*- coding: utf-8 -*-
# T12c (26/11/2026) — aplicador blindado do obstaculos_pipa.bytes sem os fios dos 315 cabos apagados hoje (T12 + T12b).
# Troca SÓ Assets/PipaVerse/Resources/obstaculos_pipa.bytes por obstaculos_pipa_T12.bytes (gerado por tira_fios.py). O .meta
# não muda (mesmo GUID). Nenhuma cena muda; não precisa regerar setores por causa deste arquivo.
#   python aplicar.py --conferir            diz o que mudaria (não grava)
#   python aplicar.py --aplicar             grava (exige tools/.trava_unity/dono.txt com "T12" e o Unity FECHADO)
#   python aplicar.py --desfazer            volta a cópia de antes (antes/obstaculos_pipa_<md5>.bytes), conferindo o md5
#   python aplicar.py --conferir|--aplicar|--desfazer --copia PASTA   o mesmo numa cópia (PASTA/obstaculos_pipa.bytes; trava = PASTA/dono.txt)
# Sem modo = só mostra o uso (código 2). Códigos: 0 ok, 2 uso, 3 recusado (trava/Unity/estado), 4 PARAR_MEMORIA.
import os, sys, io, hashlib, shutil, subprocess
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
ALVO = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "obstaculos_pipa.bytes")
NOVO = os.path.join(AQUI, "obstaculos_pipa_T12.bytes"); ANTES = os.path.join(AQUI, "antes")
TRAVA = os.path.join(RAIZ, "tools", ".trava_unity", "dono.txt"); PARAR = os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")
MD5_BASE = "c2afa38067de121423872fd1ce4f4256"   # Resources/obstaculos_pipa.bytes de 26/11 03:55 (o que tira_fios.py leu)
MD5_NOVO = "b5c6a9dad136c69d50b2d16bc1cb516e"   # obstaculos_pipa_T12.bytes (5148 -> 4278 linhas, 1360 postes iguais)
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def unity_aberto():
    try: o = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="replace").stdout
    except Exception: return True
    return "Unity.exe" in o
def main(a):
    modos = [m for m in ("--conferir", "--aplicar", "--desfazer") if m in a]
    if len(modos) != 1 or any(x.startswith("--") and x not in ("--conferir", "--aplicar", "--desfazer", "--copia") for x in a):
        print(open(__file__, encoding="utf-8").read().split("import os")[0]); return 2
    modo = modos[0]; copia = a[a.index("--copia") + 1] if "--copia" in a else None
    alvo = os.path.join(copia, "obstaculos_pipa.bytes") if copia else ALVO; trava = os.path.join(copia, "dono.txt") if copia else TRAVA
    if os.path.exists(PARAR): print("RECUSADO: tools/.PARAR_MEMORIA"); return 4
    if md5(NOVO) != MD5_NOVO: print("RECUSADO: obstaculos_pipa_T12.bytes não tem o md5 conferido (regerado sem atualizar o aplicador?)"); return 3
    m_alvo = md5(alvo) if os.path.exists(alvo) else None
    print(f"alvo {alvo}\n  md5 hoje {m_alvo} | base {MD5_BASE} | novo {MD5_NOVO}")
    if modo == "--conferir":
        if m_alvo == MD5_NOVO: print("JÁ APLICADO (nada a fazer)")
        elif m_alvo == MD5_BASE: print("MUDARIA: obstaculos_pipa.bytes -> obstaculos_pipa_T12.bytes (linhas de fio 5148 -> 4278: saem 870 dos cabos apagados; postes 1360 iguais)")
        else: print("RECUSARIA: obstaculos_pipa.bytes não é o da base (outra sessão regerou) — rodar tira_fios.py de novo sobre o atual")
        return 0
    if not copia and unity_aberto(): print("RECUSADO: Unity aberto (o .bytes só entra com o editor fechado)"); return 3
    dono = io.open(trava, encoding="utf-8").read() if os.path.exists(trava) else ""
    if "T12" not in dono: print(f"RECUSADO: trava sem 'T12' ({trava}: {dono.strip()[:60] or 'livre'})"); return 3
    if modo == "--aplicar":
        if m_alvo != MD5_BASE: print("RECUSADO: obstaculos_pipa.bytes não está no md5 da base (já aplicado ou mudado por outra sessão)"); return 3
        os.makedirs(ANTES, exist_ok=True); c = os.path.join(ANTES, f"obstaculos_pipa_{m_alvo}.bytes"); shutil.copy2(alvo, c)
        if md5(c) != MD5_BASE: print("RECUSADO: cópia de antes saiu diferente"); return 3
        tmp = alvo + ".t12tmp"; shutil.copy2(NOVO, tmp); os.replace(tmp, alvo)   # troca atômica
        print(f"APLICADO: md5 {md5(alvo)}; cópia de antes em antes/obstaculos_pipa_{m_alvo}.bytes"); return 0
    # --desfazer
    if m_alvo != MD5_NOVO: print("RECUSADO: obstaculos_pipa.bytes não é o do T12c (nada meu para desfazer)"); return 3
    c = os.path.join(ANTES, f"obstaculos_pipa_{MD5_BASE}.bytes")
    if not os.path.exists(c) or md5(c) != MD5_BASE: print("RECUSADO: falta a cópia de antes com o md5 da base"); return 3
    tmp = alvo + ".t12tmp"; shutil.copy2(c, tmp); os.replace(tmp, alvo); print(f"DESFEITO: md5 {md5(alvo)}"); return 0
if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

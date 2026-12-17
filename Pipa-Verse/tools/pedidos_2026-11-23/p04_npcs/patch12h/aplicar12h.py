# -*- coding: utf-8 -*-
"""P04 patch 12h (25/11) = patch 12 v2 do BANCO feito para aplicar sobre o disco DEPOIS da P04_DEVOLVER (HEAD nos arquivos do P04, sem
AssentoNpc). Leva consigo tudo o que precisa: AssentoNpc.cs inteiro (+ .meta com o GUID de antes), as chamadas em AgendaNpc e OcupanteCenario,
o PesNoChaoNpc com a base do P04 + 12 v2 (teto 0,40 m, mão fora do tampo pelo braço, coxa alta medida) e a linha do patch 7 no LugaresCidade
(chegada do banco 0,20 m). Aplica SÓ se cada arquivo-alvo estiver exatamente na base (md5); guarda a base em antes/ e o --desfazer devolve a base
EXATA e apaga o AssentoNpc.cs + .meta.
Uso: python -I aplicar12h.py [--copia DIR | --desfazer]   (no Assets exige as travas; quem chama confere play=False antes)"""
import os, sys, shutil, hashlib
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); ARQ = os.path.join(AQUI, "arquivos"); ANTES = os.path.join(AQUI, "antes"); NL = chr(10)
BASE = {  # md5 da base pós-devolução (devolver_head.py)
 "Avatar/PesNoChaoNpc.cs": "ee2fb87d4ed9e0f5f93d58db9562ebc4", "Mundo/AgendaNpc.cs": "ce78ea93ca4633d9a51b2071ddb87c8d",
 "GTA4/Populacao/OcupanteCenario.cs": "da6fc7894b20a5617b4f08279c0d2cc8", "Mundo/LugaresCidade.cs": "1be8ae711e1a96fe5c55ad3301b7bd77"}
COPIAR = ["Mundo/AssentoNpc.cs", "Mundo/AssentoNpc.cs.meta", "Mundo/AgendaNpc.cs", "GTA4/Populacao/OcupanteCenario.cs", "Avatar/PesNoChaoNpc.cs"]
LINHA = ("        const float BANCO_CHEGADA_CHAO = 0.08f;",
         "        const float BANCO_CHEGADA_CHAO = 0.20f;   // 25/11/2026 (P04 patch 12h): o NavMesh fica 10–18 cm acima do chão real (17 lugares saíam)")
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest() if os.path.exists(p) else "-"
def travas(): return os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if "--desfazer" in sys.argv:
        if not travas(): print("FALHA: exige as travas"); return 1
        for rel in BASE:
            shutil.copyfile(os.path.join(ANTES, rel), os.path.join(RAIZ, rel)); print("base devolvida:", rel, md5(os.path.join(RAIZ, rel))[:8])
        for rel in ["Mundo/AssentoNpc.cs", "Mundo/AssentoNpc.cs.meta"]:
            p = os.path.join(RAIZ, rel)
            if os.path.exists(p): os.remove(p); print("apagado:", rel)
        return 0
    if not copia and not travas(): print("FALHA: exige as travas"); return 1
    origem = RAIZ
    for rel, m in BASE.items():
        if md5(os.path.join(origem, rel)) != m:
            if copia: print("aviso (ensaio):", rel, "fora da base — o ensaio usa a base do devolver_head"); continue
            print(f"FALHA: {rel} não está na base (md5 {md5(os.path.join(origem, rel))[:8]} ≠ {m[:8]}) — não aplico"); return 1
    if os.path.exists(os.path.join(origem, "Mundo/AssentoNpc.cs")) and not copia: print("FALHA: AssentoNpc.cs já existe — não aplico"); return 1
    destino = copia or RAIZ
    if not copia:
        for rel in BASE: os.makedirs(os.path.dirname(os.path.join(ANTES, rel)), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(ANTES, rel))
    for rel in COPIAR:
        if copia and rel.endswith(".meta"): continue
        p = os.path.join(destino, rel); os.makedirs(os.path.dirname(p), exist_ok=True); shutil.copyfile(os.path.join(ARQ, rel), p); print("copiado:", rel)
    base_lug = os.path.join(copia, "Mundo/LugaresCidade.cs") if copia and os.path.exists(os.path.join(copia, "Mundo/LugaresCidade.cs")) else os.path.join(RAIZ, "Mundo/LugaresCidade.cs")
    raw = open(base_lug, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if t.count(LINHA[0]) != 1: print("FALHA: linha do patch 7 não achada no LugaresCidade"); return 1
    t = t.replace(LINHA[0], LINHA[1]); p = os.path.join(destino, "Mundo/LugaresCidade.cs"); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("linha do patch 7: LugaresCidade")
    return 0
if __name__ == "__main__": sys.exit(main())

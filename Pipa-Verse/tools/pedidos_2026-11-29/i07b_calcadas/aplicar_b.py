"""I07b (30/11/2026) — aplicador ÚNICO blindado das calçadas/pisos remendados refeitos como peças contínuas (gerar_b.py).

Grava só as malhas listadas em novos/relatorio.json ("arquivos": caminho no projeto -> arquivo novo, md5 de partida, md5 novo).
Nenhuma cena, prefab, .meta, material ou .cs muda (guid/fileID iguais). Partida = estado de 30/11 com o i07 já aplicado.
RECUSA se o md5 de qualquer arquivo mudou desde o gerar_b.py (aí: python gerar_b.py; python conferir_b.py; --conferir de novo).

Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt contendo "I07" e Unity FECHADO) | --desfazer (volta de
antes/ pelo md5) | --copia PASTA (raiz de uma cópia do projeto Unity com Assets/ dentro). Sem modo = não grava nada.
Depois de aplicar: REGERAR OS SETORES (pisos > 160 m são recortados em Gerado/Cidade/PisosCelula).
"""
import sys, os, json, hashlib, subprocess, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.stdout.reconfigure(encoding="utf-8")
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
NOVOS = os.path.join(AQUI, "novos"); ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "md5.json")
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()

def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout

def conferir(raiz):
    rel = json.load(open(os.path.join(NOVOS, "relatorio.json"), encoding="utf-8")); ok = True
    for alvo, e in rel["arquivos"].items():
        p = os.path.join(raiz, alvo)
        if not os.path.exists(p): print("FALTA", alvo); ok = False; continue
        atual = md5(p)
        estado = "JÁ APLICADO" if atual == e["md5_novo"] else ("ok (md5 de partida)" if atual == e["md5_partida"] else "RECUSA: md5 mudou (%s)" % atual)
        if estado.startswith("RECUSA"): ok = False
        print("%s\n   %s -> %s   %s" % (alvo, e["md5_partida"], e["md5_novo"], estado))
    return ok, rel

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        if unity_aberto(): print("RECUSADO: Unity.exe aberto"); sys.exit(1)
        reg = json.load(open(REG, encoding="utf-8"))
        for alvo, e in reg.items():
            p = os.path.join(UNITY, alvo); atual = md5(p)
            if atual == e["antes"]: print("já está como antes:", alvo); continue
            if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do I07b (md5 %s) — não desfaço" % (alvo, atual)); continue
            shutil.copyfile(os.path.join(ANTES, alvo.replace("/", "__")), p); print("desfeito:", alvo)
        return
    if modo not in ("--conferir", "--aplicar", "--copia"): print(__doc__); return
    raiz = UNITY if modo != "--copia" else os.path.abspath(sys.argv[2])
    ok, rel = conferir(raiz)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if not ok: print("RECUSADO: md5 de partida diferente"); sys.exit(1)
    if modo == "--aplicar":
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "I07" not in open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'I07'"); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
        os.makedirs(ANTES, exist_ok=True); reg = {}
        for alvo, e in rel["arquivos"].items():
            p = os.path.join(UNITY, alvo); antes = md5(p)
            if antes == e["md5_novo"]: continue
            shutil.copyfile(p, os.path.join(ANTES, alvo.replace("/", "__")))
            shutil.copyfile(os.path.join(NOVOS, e["novo"]), p); reg[alvo] = {"antes": antes, "depois": md5(p)}
        json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
        print("APLICADO (%d arquivos). REGERAR OS SETORES. Desfazer: python aplicar_b.py --desfazer" % len(reg))
    else:
        for alvo, e in rel["arquivos"].items():
            os.makedirs(os.path.dirname(os.path.join(raiz, alvo)), exist_ok=True)
            shutil.copyfile(os.path.join(NOVOS, e["novo"]), os.path.join(raiz, alvo))
        print("gravado na cópia", raiz)

if __name__ == "__main__":
    main()

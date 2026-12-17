"""I07c (30/11/2026) — aplicador blindado da última parte: o resto do remendo (Preenchimento_frestas) vira piso de verdade
nas malhas donas (Calcadas / Asfalto / Canteiros, + colisão delas) e sai do Preenchimento (gerar_c.py -> novos_c/).

Partida = estado DEPOIS do i07b (aplicar_b.py). Recusa se algum arquivo do i07b não estiver aplicado (rode antes
aplicar_b.py --aplicar) ou se o md5 de partida de qualquer arquivo do i07c mudou.
Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt contendo "I07" e Unity FECHADO) | --desfazer (volta
de antes_c/ pelo md5) | --copia PASTA (raiz de cópia do projeto, com o i07b já aplicado nela). Sem modo = não grava nada.
Depois de aplicar: REGERAR OS SETORES.
"""
import sys, os, json, hashlib, subprocess, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.stdout.reconfigure(encoding="utf-8")
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
NOVOS = os.path.join(AQUI, "novos_c"); ANTES = os.path.join(AQUI, "antes_c"); REG = os.path.join(ANTES, "md5.json")
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()

def unity_aberto():
    return "Unity.exe" in subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True).stdout

def conferir(raiz):
    b = json.load(open(os.path.join(AQUI, "novos", "relatorio.json"), encoding="utf-8"))["arquivos"]
    c = json.load(open(os.path.join(NOVOS, "relatorio_c.json"), encoding="utf-8")); ok = True
    for rp, e in b.items():
        if rp in c["arquivos"]: continue
        if md5(os.path.join(raiz, rp)) != e["md5_novo"]: print("RECUSA: i07b não aplicado em", rp); ok = False
    for rp, e in c["arquivos"].items():
        atual = md5(os.path.join(raiz, rp))
        estado = "JÁ APLICADO" if atual == e["md5_novo"] else ("ok (partida = depois do i07b)" if atual == e["md5_partida_c"] else "RECUSA: md5 %s (esperado %s)" % (atual, e["md5_partida_c"]))
        if estado.startswith("RECUSA"): ok = False
        print("%s\n   %s -> %s   %s" % (rp, e["md5_partida_c"], e["md5_novo"], estado))
    return ok, c

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        if unity_aberto(): print("RECUSADO: Unity.exe aberto"); sys.exit(1)
        for rp, e in json.load(open(REG, encoding="utf-8")).items():
            p = os.path.join(UNITY, rp); atual = md5(p)
            if atual == e["antes"]: print("já está como antes:", rp); continue
            if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do I07c — não desfaço" % rp); continue
            shutil.copyfile(os.path.join(ANTES, rp.replace("/", "__")), p); print("desfeito:", rp)
        return
    if modo not in ("--conferir", "--aplicar", "--copia"): print(__doc__); return
    raiz = UNITY if modo != "--copia" else os.path.abspath(sys.argv[2])
    ok, c = conferir(raiz)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if not ok: print("RECUSADO"); sys.exit(1)
    if modo == "--aplicar":
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "I07" not in open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'I07'"); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
        os.makedirs(ANTES, exist_ok=True); reg = {}
        for rp, e in c["arquivos"].items():
            p = os.path.join(UNITY, rp); antes = md5(p)
            if antes == e["md5_novo"]: continue
            shutil.copyfile(p, os.path.join(ANTES, rp.replace("/", "__"))); shutil.copyfile(os.path.join(NOVOS, e["novo"]), p)
            reg[rp] = {"antes": antes, "depois": md5(p)}
        json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
        print("APLICADO (%d arquivos). REGERAR OS SETORES. Desfazer: python aplicar_c.py --desfazer" % len(reg))
    else:
        for rp, e in c["arquivos"].items(): shutil.copyfile(os.path.join(NOVOS, e["novo"]), os.path.join(raiz, rp))
        print("gravado na cópia", raiz)

if __name__ == "__main__":
    main()

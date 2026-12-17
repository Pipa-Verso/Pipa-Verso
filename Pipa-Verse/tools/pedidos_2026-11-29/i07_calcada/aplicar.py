"""I07 (29-30/11/2026) — aplicador blindado da calçada externa contínua do anel do Parque.

Grava 4 malhas da cena fonte ReeloCity (nenhuma cena, prefab, .meta, material ou .cs muda; guid/fileID iguais):
  Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_externa.asset   peça nova contínua (topo + meio-fio de fora)
  Assets/PipaVerse/Cenario/Colisao_T14/Calcada_externa_colisao.asset                 colisão = a mesma peça
  Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset        só índice: sai a faixa de 4 m que virou peça
  Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset  só índice: sai o remendo debaixo dela
As malhas novas são as de novos/ (python gerar.py). O aplicador RECUSA se o md5 de partida de qualquer uma mudou
(outra tarefa mexeu): aí roda-se gerar.py de novo e confere-se de novo.

Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt com "I07" e Unity FECHADO) | --desfazer (volta de antes/
pelo md5) | --copia PASTA (PASTA = raiz de uma cópia do projeto Unity, com Assets/ dentro). Sem modo = não grava nada.
Depois de aplicar: REGERAR OS SETORES (os pisos > 160 m são recortados em Gerado/Cidade/PisosCelula na geração).
"""
import sys, os, json, hashlib, subprocess, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.stdout.reconfigure(encoding="utf-8")
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
NOVOS = os.path.join(AQUI, "novos"); ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "md5.json")
ALVOS = {   # caminho no projeto -> (arquivo em novos/, chave do md5 de partida no relatorio.json)
    "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_externa.asset": ("Bairro_Parque_Calcada_externa.asset", "externa"),
    "Assets/PipaVerse/Cenario/Colisao_T14/Calcada_externa_colisao.asset": ("Calcada_externa_colisao.asset", "colisao"),
    "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset": ("Calcadas_t18.asset", "calcadas"),
    "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset": ("Preenchimento_frestas_t18.asset", "preench"),
}
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()

def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout

def conferir(raiz):
    rel = json.load(open(os.path.join(NOVOS, "relatorio.json"), encoding="utf-8"))
    ok = True
    for alvo, (arq, chave) in ALVOS.items():
        p = os.path.join(raiz, alvo); atual = md5(p); partida = rel["md5_partida"][chave]; novo = md5(os.path.join(NOVOS, arq))
        if atual == novo: estado = "JÁ APLICADO"
        elif atual == partida: estado = "ok (md5 de partida)"
        else: estado = "RECUSA: md5 mudou desde o gerar.py (%s, esperado %s) — rode gerar.py de novo" % (atual, partida); ok = False
        print("%s\n   %s -> %s   %s" % (alvo, atual, novo, estado))
    print("peça nova: %.1f m², %d vértices, %d triângulos de topo + %d de meio-fio; da Calcadas saem %d de topo + %d de parede; "
          "do Preenchimento saem %s" % (rel["area_m2"], rel["novo_vertices"], rel["novo_tri_topo"], rel["novo_tri_parede"],
                                       rel["calcadas_topo_sai"], rel["calcadas_parede_sai"], rel["preench_sai"]))
    return ok

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        reg = json.load(open(REG, encoding="utf-8"))
        for alvo, e in reg.items():
            p = os.path.join(UNITY, alvo); atual = md5(p)
            if atual == e["antes"]: print("já está como antes:", alvo); continue
            if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do I07 (md5 %s) — não desfaço" % (alvo, atual)); continue
            if unity_aberto(): print("RECUSADO: Unity.exe aberto"); sys.exit(1)
            shutil.copyfile(os.path.join(ANTES, os.path.basename(alvo)), p); print("desfeito:", alvo)
        return
    if modo not in ("--conferir", "--aplicar", "--copia"):
        print(__doc__); return
    raiz = UNITY if modo != "--copia" else os.path.abspath(sys.argv[2])
    ok = conferir(raiz)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if not ok: print("RECUSADO: md5 de partida diferente"); sys.exit(1)
    if modo == "--aplicar":
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "I07" not in open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'I07'"); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
        os.makedirs(ANTES, exist_ok=True); reg = {}
        for alvo, (arq, chave) in ALVOS.items():
            p = os.path.join(UNITY, alvo); antes = md5(p)
            if antes == md5(os.path.join(NOVOS, arq)): continue
            shutil.copyfile(p, os.path.join(ANTES, os.path.basename(alvo)))
            shutil.copyfile(os.path.join(NOVOS, arq), p); reg[alvo] = {"antes": antes, "depois": md5(p)}
        json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
        print("APLICADO (%d arquivos). REGERAR OS SETORES. Desfazer: python aplicar.py --desfazer" % len(reg))
    else:
        for alvo, (arq, chave) in ALVOS.items(): shutil.copyfile(os.path.join(NOVOS, arq), os.path.join(raiz, alvo))
        print("gravado na cópia", raiz)

if __name__ == "__main__":
    main()

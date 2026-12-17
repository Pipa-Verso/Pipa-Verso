"""Item 04 (02/12/2026) — APAGA (não troca material) os triângulos do slot do Rua_Calcada_Centro (o "chão azul" do T06b, que voltou
com o 7b) nas calçadas do Centro. Embaixo de 100 % dessa área já existe chão de verdade (editor, fora do Play: centro_chao.txt,
centro_sem_calcadas.png): Calcadas/outras quadras/pisos dos prédios na mesma altura e, na calçada 15, o Asfalto_base 15 cm abaixo.
Só o índice da submalha 0 muda (fica vazia); vértices, UV e as outras submalhas ficam byte a byte. Usa ler/tris/regravar do T06b.
Modos: --conferir | --aplicar (trava do Unity "item 04"; cópia em antes/centro_apagar/) | --desfazer."""
import sys, os, json, shutil, hashlib, numpy as np
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "pedidos_2026-11-26", "t06b_chao_azul")))
import aplicar as t06b
AQUI = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63"); ANTES = os.path.join(AQUI, "antes", "centro_apagar"); REG = os.path.join(ANTES, "md5.json")
REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_%d.asset"
ALVOS = [REC % n for n in (4, 7, 8, 9, 12, 15, 16, 17, 18, 20, 21, 22, 23, 25)] + \
        ["Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset"]
md5 = lambda b: hashlib.md5(b).hexdigest()
def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else "--conferir"
    if modo == "--desfazer":
        for rel, e in json.load(open(REG, encoding="utf-8")).items():
            alvo = os.path.join(UNITY, rel)
            if md5(open(alvo, "rb").read()) == e["depois"]: shutil.copyfile(os.path.join(ANTES, os.path.basename(rel)), alvo); print("desfeito:", rel)
        return
    novos, md5s, tot = {}, {}, 0
    for rel in ALVOS:
        c = os.path.join(UNITY, rel); md5s[rel] = md5(open(c, "rb").read()); m = t06b.ler(c)
        n0 = len(t06b.tris(m, 0))
        if not n0: continue
        subs = [np.zeros((0, 3), np.int64) if si == 0 else t06b.tris(m, si) for si in range(len(m["subs"]))]
        novos[rel] = t06b.regravar(m, subs); tot += n0
        print("%-46s APAGADOS %4d triângulos azuis | outras submalhas mantidas: %s" % (rel.split("/")[-1], n0, [len(s) for s in subs[1:]]))
    print("TOTAL APAGADO: %d triângulos (nenhum trocado de material)" % tot)
    if modo != "--aplicar": print("(conferir: nada gravado)"); return
    dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
    if not os.path.exists(dono) or "item 04" not in open(dono, encoding="utf-8", errors="ignore").read(): sys.exit("RECUSADO: trava")
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for rel, txt in novos.items():
        alvo = os.path.join(UNITY, rel); shutil.copyfile(alvo, os.path.join(ANTES, os.path.basename(rel)))
        t06b.gravar(alvo, txt); reg[rel] = {"antes": md5s[rel], "depois": md5(open(alvo, "rb").read())}
    json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1); print("APLICADO (%d malhas)" % len(reg))
if __name__ == "__main__": main()

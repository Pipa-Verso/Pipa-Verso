"""06/12/2026 — calçadas do Centro sem calçada (Eduardo: "tem um monte de calçada no centro sem calçada").

CAUSA (git + arquivos): o item 04 de 02/12 (tools/pedidos_2026-12-02/04_mancha_azul/item04_centro_apagar.py, commit cf14ffaf8)
APAGOU a submalha 0 (slot do material azul Rua_Calcada_Centro) de 14 calçadas Bairro_Centro/Calcada_quadra_N e do visual da 15.
Esses triângulos eram o TAMPO da calçada que o 7b (30/11, peças contínuas) tinha posto no slot errado (o azul). Apagar deixou a
quadra sem calçada: na 15 aparece o Asfalto_base 15 cm abaixo (a quadra inteira, 208 m de beira de rua), nas outras, buracos.

CORREÇÃO (mesma regra única do T06b de 26/11, que o Eduardo já aprovou — "o azul vira o chão neutro das vizinhas"):
  a geometria contínua do 7b volta INTEIRA (nenhum recorte novo, nenhum vértice movido, nenhum vértice novo), mas no slot do
  material neutro do próprio renderer (submalha 1 = Meio_fio.002, o mesmo material das calçadas vizinhas do Centro), com o UV
  do destino (u = x/1,5, v = z/1,5 — o mapa da submalha 1, medido em cada malha). Triângulo igual (±1 mm) a um que já existe
  na submalha 1 não volta (seria camada dupla). O slot azul fica VAZIO (nada azul volta).
  Fonte: as próprias malhas de antes do item 04 (tools/pedidos_2026-12-02/04_mancha_azul/antes/centro_apagar/). Só serve se o
  buffer de vértices de hoje for byte a byte o de lá e as outras submalhas iguais (o item 04 só esvaziou o índice da 0) — conferido.
Modos: (sem) conferir e gravar em novos/ | --aplicar (trava do Unity com "calcadas centro" + Unity fechado; cópia em antes/) |
       --desfazer (volta as cópias de antes/ se o md5 for o gravado)."""
import sys, os, json, shutil, hashlib, numpy as np
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t06b_chao_azul"); import aplicar as T
AQUI = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63"); FONTE = os.path.join(REPO, "tools", "pedidos_2026-12-02", "04_mancha_azul", "antes", "centro_apagar")
NOVOS = os.path.join(AQUI, "novos"); ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "md5.json")
REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_%d.asset"
ALVOS = [REC % n for n in (4, 7, 8, 9, 12, 15, 16, 17, 18, 20, 21, 22, 23, 25)] + \
        ["Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset"]
# u = x_mundo/1,5, v = z_mundo/1,5 (objeto em 371; 0; 371,5) = o mapa medido nas submalhas 1 das quadras vizinhas (u=0,6667x+247,333)
UV_MUNDO = (np.array([1 / 1.5, 0, 371.0 / 1.5]), np.array([0, 1 / 1.5, 371.5 / 1.5]))
md5 = lambda b: hashlib.md5(b).hexdigest()

def vbuf(m): return bytes(m["raw"])

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        for rel, e in json.load(open(REG, encoding="utf-8")).items():
            alvo = os.path.join(UNITY, rel)
            if md5(open(alvo, "rb").read()) == e["depois"]: shutil.copyfile(os.path.join(ANTES, os.path.basename(rel)), alvo); print("desfeito:", rel)
            else: print("NÃO desfeito (mudou depois):", rel)
        return
    os.makedirs(NOVOS, exist_ok=True); rel_out = {}; novos = {}; md5s = {}; tot_v = tot_d = 0
    for rel in ALVOS:
        hoje_c = os.path.join(UNITY, rel); fonte_c = os.path.join(FONTE, os.path.basename(rel))
        b_hoje = open(hoje_c, "rb").read(); md5s[rel] = md5(b_hoje)
        mh, mf = T.ler(hoje_c), T.ler(fonte_c)
        # a fonte só serve se o item 04 tiver mudado SÓ o índice da submalha 0
        if vbuf(mh) != vbuf(mf): raise SystemExit("vértices de hoje diferentes da fonte: " + rel)
        if len(mh["subs"]) != len(mf["subs"]): raise SystemExit("nº de submalhas mudou: " + rel)
        for si in range(1, len(mh["subs"])):
            if not np.array_equal(T.tris(mh, si), T.tris(mf, si)): raise SystemExit("submalha %d mudou depois do item 04: %s" % (si, rel))
        if len(T.tris(mh, 0)): raise SystemExit("submalha 0 de hoje não está vazia (já corrigido?): " + rel)
        n0 = len(T.tris(mf, 0))
        # UV do destino medido na própria submalha 1 (se tiver vértices suficientes); senão o mapa do T06b (x/1,5)
        Tp = T.tris(mf, 1); uvfixo = None
        if len(np.unique(Tp.ravel())) < 3: uvfixo = T.UV_CALCADA
        txt, r = T.calcular(T.ler(fonte_c), 0, 1, uvfixo)
        if "só escala" in r.get("uv_destino", ""):   # submalha 1 sem mapa planar (q15: só 18 tri de guia) -> mapa de MUNDO das vizinhas
            txt, r = T.calcular(T.ler(fonte_c), 0, 1, UV_MUNDO); r["uv_destino"] = "mapa de mundo das calçadas vizinhas: " + r["uv_destino"]
        novos[rel] = txt; tot_v += r["movidos"]; tot_d += r["apagados_copia"]
        open(os.path.join(NOVOS, os.path.basename(rel)), "w", encoding="utf-8", newline="\n").write(txt)
        rel_out[rel] = dict(r, md5_hoje=md5s[rel], md5_novo=md5(txt.encode()))
        print("%-42s tampo 7b %4d tri: voltam %4d no slot neutro, %3d eram cópia | %s" % (os.path.basename(rel), n0, r["movidos"], r["apagados_copia"], r.get("uv_destino", "")))
    print("TOTAL: %d triângulos voltam (slot neutro Meio_fio.002), %d não voltam (cópia já existente); 0 vértice movido/criado" % (tot_v, tot_d))
    json.dump(rel_out, open(os.path.join(AQUI, "restaurar.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    if modo != "--aplicar": print("(novos/ gravado; nada em Assets)"); return
    dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
    if not os.path.exists(dono) or "calcadas centro" not in open(dono, encoding="utf-8", errors="ignore").read(): sys.exit("RECUSADO: trava do Unity")
    if T.unity_aberto(): sys.exit("RECUSADO: Unity aberto")
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for rel, txt in novos.items():
        alvo = os.path.join(UNITY, rel); shutil.copyfile(alvo, os.path.join(ANTES, os.path.basename(rel)))
        T.gravar(alvo, txt); reg[rel] = {"antes": md5s[rel], "depois": md5(open(alvo, "rb").read())}
    json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1); print("APLICADO (%d malhas). Desfazer: python restaurar.py --desfazer" % len(reg))

if __name__ == "__main__": main()

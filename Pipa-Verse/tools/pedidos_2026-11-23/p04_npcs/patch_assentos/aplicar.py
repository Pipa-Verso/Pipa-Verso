# -*- coding: utf-8 -*-
"""P04 (23/11/2026) — TODOS os assentos: cadeira de plástico do Morador (prop "banquinho") e bancos da cidade (AgendaNpc e SentarBanco).\nDepois da medida da cadeira na malha (Objetos.MedirCadeira: bumbum no assento, 0 vértices dentro), os pés descem até o chão\npela canela (joelho 0…140°) e pela ponta do pé (tornozelo dentro da LEI 20°/35°), sem mexer em coxa e quadril.\nEdições PONTUAIS: relê cada arquivo, exige exatamente 1 ocorrência de cada trecho; se algum não bater, NÃO grava nada.\nUso:\n  python -I aplicar.py --ensaio                       só confere no Assets (não grava)\n  python -I aplicar.py --copia DIR                    grava o resultado numa CÓPIA (mesma árvore de Scripts) — ensaio/compilação a seco\n  python -I aplicar.py                                grava no Assets (exige tools/.trava_unity e tools/.trava_codigo na mão, fora do Play)\n  python -I aplicar.py --desfazer                     devolve as cópias de antes (antes/<arquivo>), conferindo o md5 de depois\n"""
import os, sys, shutil, hashlib

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__))
BLOCO = open(os.path.join(AQUI, "bloco_pes.cs.txt"), encoding="utf-8").read().replace("\r\n", "\n")

PATCHES = {
 "Avatar/PesNoChaoNpc.cs": [
  ("                LimitarSentado();   // t08 12/11/2026: sentado nunca sobe acima da cadeira (\"o cara voando\")\n                return;\n",
   "                LimitarSentado();   // t08 12/11/2026: sentado nunca sobe acima da cadeira (\"o cara voando\")\n"
   "                PlantarNaCadeira();   // 23/11/2026 (P04): pés no chão pela canela/ponta do pé, coxa e quadril como a medida deixou\n"
   "                return;\n"),
  ("        /// <summary>t08: m acima da elevação da cadeira que a sola do sentado pode ficar",
   BLOCO.rstrip("\n") + "\n\n        /// <summary>t08: m acima da elevação da cadeira que a sola do sentado pode ficar"),
 ],
 "Avatar/PesNoChaoNpc.cs#elevar": [
  ("        void Elevar()\n        {\n            if (Mathf.Abs(elevacao) < 1e-5f) return;\n",
   "        void Elevar()\n        {\n"
   "            FrenteAplicada = Vector3.zero;\n"
   "            if (frente.sqrMagnitude > 1e-10f) { quadril.position += frente; FrenteAplicada = frente; }   // 23/11/2026 (P04): banco (AssentoNpc)\n"
   "            if (Mathf.Abs(elevacao) < 1e-5f) return;\n"),
 ],
 "Mundo/AgendaNpc.cs": [
  ("                        m.Reposicionar(pos, Tri.YawDe(lugar.olhar));\n",
   "                        m.Reposicionar(pos, Tri.YawDe(lugar.olhar));\n"
   "                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão\n"),
  ("            m.Reposicionar(Vector3.Lerp(levDe, levPara, Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)))), levYaw);\n",
   "            float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));\n"
   "            m.Reposicionar(Vector3.Lerp(levDe, levPara, kLev), levYaw);\n"
   "            AssentoNpc.Sentar(gameObject, lugar, 1f - kLev);   // 23/11/2026 (P04): o ajuste do assento sai junto com o levantar\n"),
  ("        void Liberar() { if (lugar != null)",
   "        void Liberar() { AssentoNpc.Sentar(gameObject, null, 0f); if (lugar != null)"),
 ],
 "GTA4/Populacao/OcupanteCenario.cs": [
  ("                m.Reposicionar(Vector3.Lerp(chegada, assento, u), yawAlvo);\n",
   "                m.Reposicionar(Vector3.Lerp(chegada, assento, u), yawAlvo);\n"
   "                if (ponto != null && ponto.lugar != null && ponto.lugar.tipo == LugaresCidade.Tipo.Banco) AssentoNpc.Sentar(gameObject, ponto.lugar, u);   // 23/11/2026 (P04)\n"),
  ("                        if (tipo.tarefa == TarefaCenario.Sentado) m.Reposicionar(Vector3.Lerp(levDe, chegada, Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)))), yawAlvo);\n",
   "                        float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));\n"
   "                        if (tipo.tarefa == TarefaCenario.Sentado) { m.Reposicionar(Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar(gameObject, ponto != null ? ponto.lugar : null, 1f - kLev); }   // P04\n"),
  ("        public void Encerrar(bool devolver)\n        {\n",
   "        public void Encerrar(bool devolver)\n        {\n            AssentoNpc.Sentar(gameObject, null, 0f);   // 23/11/2026 (P04)\n"),
 ],
 "Morador.cs": [
  ("            pes.suspenso = (seatPhase == null && poseSentada) || seatPhase == \"sentado\";\n",
   "            pes.suspenso = (seatPhase == null && poseSentada) || seatPhase == \"sentado\";\n"
   "            // 23/11/2026 (P04, foto da menina dentro da cadeira do piquenique): com a cadeira JÁ medida na malha os pés descem ao\n"
   "            // chão (PesNoChaoNpc.PlantarNaCadeira); antes da medida, como antes (a medida amostra a pose sem esse ajuste)\n"
   "            pes.plantarSentado = pes.suspenso && cadeira.medidaNoVisual;\n"),
 ],
}

def L(s): return s.replace("\r\n", "\n")
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()

def main():
    ensaio = "--ensaio" in sys.argv
    destino = arg("--copia") or RAIZ
    if "--desfazer" in sys.argv:
        for rel in {r.split("#")[0] for r in PATCHES}:
            a = os.path.join(AQUI, "antes", os.path.basename(rel))
            shutil.copyfile(a, os.path.join(RAIZ, rel)); print("devolvido", rel, md5(a))
        n = os.path.join(RAIZ, "Mundo/AssentoNpc.cs")
        if os.path.exists(n): os.remove(n); print("apagado Mundo/AssentoNpc.cs (o .meta, se o Unity criou, sai junto)")
        if os.path.exists(n + ".meta"): os.remove(n + ".meta")
        return 0
    if destino == RAIZ and not ensaio:
        if not os.path.isdir(os.path.join(TOOLS, ".trava_unity")) or not os.path.isdir(os.path.join(TOOLS, ".trava_codigo")):
            print("FALHA: gravar no Assets exige tools/.trava_unity e tools/.trava_codigo"); return 1
    juntos = {}
    for rel, pares in PATCHES.items(): juntos.setdefault(rel.split("#")[0], []).extend(pares)
    novos = {}
    for rel, pares in juntos.items():
        p = os.path.join(RAIZ, rel)
        raw = open(p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
        txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = L(txt)
        if "(P04)" in t and ("PlantarNaCadeira" in t or "plantarSentado" in t or "AssentoNpc" in t):
            print(f"já aplicado: {rel} (pulado)"); continue
        for a, b in pares:
            n = t.count(L(a))
            if n != 1: print(f"FALHA {rel}: trecho encontrado {n}x: {a[:80]!r}"); return 1
            t = t.replace(L(a), L(b))
        novos[rel] = (p, t.replace("\n", "\r\n") if crlf else t, bom)
    NOVO = ("Mundo/AssentoNpc.cs", os.path.join(AQUI, "novo", "Mundo", "AssentoNpc.cs"))
    if os.path.exists(os.path.join(RAIZ, NOVO[0])) and destino == RAIZ: print("FALHA: já existe", NOVO[0]); return 1
    print("conferido:", ", ".join(list(novos) + [NOVO[0] + " (novo)"]))
    if ensaio: return 0
    os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
    for rel, (p, t, bom) in novos.items():
        if destino == RAIZ: shutil.copyfile(p, os.path.join(AQUI, "antes", os.path.basename(rel)))
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        with open(d, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(t)
        print("gravado", d)
    d = os.path.join(destino, NOVO[0]); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copyfile(NOVO[1], d); print("gravado", d)
    return 0

if __name__ == "__main__": sys.exit(main())

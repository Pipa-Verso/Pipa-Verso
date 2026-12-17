# -*- coding: utf-8 -*-
"""P04 patch 11 (25/11/2026) — REGRA DO BANCO (ordem do coordenador), sobre AssentoNpc 33938966 e AgendaNpc atual:
 1. sentado = pés SOLTOS do plantio desde o 1º quadro sentado (AssentoNpc.cs:102 era `sentado && vale`): o ajuste dos pés nunca puxa o quadril de
    quem está sentado (V5c: −7,4…−9,0 cm puxando o corpo para dentro do banco quando a solução não valia);
 2. a altura vem do TAMPO do assento: o tampo só vale a ±3 cm da altura medida do assento do lugar (LugaresCidade.alturaAssento) — sem isso, com
    subida grande, a busca (TopoAbaixo até 30 cm acima, AssentoNpc.cs:184) achava a travessa do ENCOSTO e "sentava" o NPC em cima dele;
 3. teto da subida 0,20 -> 0,32 m (era o patch 9): Banco_027 pede 24,7 cm e o passeio 28,0 cm com os pés soltos (repro_regra.py);
 4. sem solução com 0 vértices dentro e bumbum −2…+8 mm: o lugar é RECUSADO em tempo de jogo — o NPC levanta e o lugar sai da lista (cap = 0);
    nunca "aplica 0 e fica afundado".
Uso: python -I aplicar11.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
P = {
 "Mundo/AssentoNpc.cs": [
  ("SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.20f;", "SUBIDA_MIN = -0.04f, SUBIDA_MAX = 0.32f;   // 25/11/2026 (P04 patch 11): era 0,20 — Banco/passeio pedem 25–28 cm com os pés soltos"),
  ("        public bool Valendo { get; private set; }" + NL,
   "        public bool Valendo { get; private set; }" + NL +
   "        /// <summary>25/11/2026 (P04 patch 11): medido e sem solução (0 vértices dentro, bumbum −2…+8 mm do tampo) — o NPC não senta neste lugar.</summary>" + NL +
   "        public bool Recusado => Medido && !Valendo;" + NL +
   "        bool TampoDoAssento(float topo) => lugar == null || float.IsNaN(lugar.alturaAssento) || Mathf.Abs(topo - lugar.alturaAssento) < 0.03f;   // P04 patch 11: nunca o encosto" + NL),
  ("            pes.suspenso = sentado && vale;" + NL,
   "            pes.suspenso = sentado;   // 25/11/2026 (P04 patch 11): sentado = pés soltos do plantio (o ajuste dos pés nunca puxa o quadril de quem está sentado)" + NL),
  ("if (!g.TopoAbaixo(w, 0.30f, out float topo)) continue;", "if (!g.TopoAbaixo(w, 0.30f, out float topo) || !TampoDoAssento(topo)) continue;"),
  ("if (g.TopoAbaixo(w, 0.05f, out float topo)) bmin = Mathf.Min(bmin, w.y - topo);", "if (g.TopoAbaixo(w, 0.05f, out float topo) && TampoDoAssento(topo)) bmin = Mathf.Min(bmin, w.y - topo);"),
 ],
 "Mundo/AgendaNpc.cs": [
  ("                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão" + NL,
   "                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão" + NL +
   "                        // 25/11/2026 (P04 patch 11): lugar sem solução na malha (corpo entraria no banco): RECUSADO — levanta e o lugar sai da lista" + NL +
   "                        { var asn = GetComponent<AssentoNpc>(); if (asn != null && asn.Recusado && lugar != null) { lugar.cap = 0; Debug.Log($\"[Assento] {name}: {lugar.nome} recusado (sem solução na malha)\"); p?.Tocar(\"levantar\", 0.2f); gestos?.Parar(); ComecarLevantar(); return; } }" + NL),
 ],
}
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, trocas in P.items():
        src = os.path.join(destino, rel) if os.path.exists(os.path.join(destino, rel)) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 patch 11" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            n = t.count(a)
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:80]!r}"); return 1
            t = t.replace(a, b)
        saida[rel] = (t.replace(NL, "\r\n") if crlf else t, bom); print("conferido:", rel)
    if ensaio: return 0
    for rel, (t, bom) in saida.items():
        if destino == RAIZ:
            d = os.path.join(AQUI, "antes", os.path.dirname(rel)); os.makedirs(d, exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, "antes", rel))
        pf = os.path.join(destino, rel); os.makedirs(os.path.dirname(pf), exist_ok=True)
        open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())

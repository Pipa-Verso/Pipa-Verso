# -*- coding: utf-8 -*-
"""P04 patch 13b (25/11/2026, cadeira de plástico do Morador): (a) o NPC vai para o assento (até 25 cm para a frente) quando a pelve não está
sobre o tampo; (b) a elevação é conferida na malha do corpo REAL (pelve a 0…+8 mm do tampo) a cada 0,5 s até 8 vezes, desde que o corpo
está sentado — também antes da medida da cadeira (a provisória deixa de valer sozinha), e zera quando a medida nova chega; (c) o ajuste dos pés
do PesNoChaoNpc nunca DESCE o quadril de quem está sentado (só sobe). Arquivo novo: Mundo/CadeiraConferida.cs.
Trechos só do P04: Morador.cs (ElevarNaCadeira e SincronizarVisual) e PesNoChaoNpc.cs (1 linha). Objetos.cs NÃO é tocado.
Uso: python -I aplicar13b.py [--copia DIR]   (sem --copia grava no Assets e exige as travas; guarda antes/)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
P = {
 "Morador.cs": [
  ("        float elevSuave;",
   "        float elevSuave;" + NL +
   "        // 25/11/2026 (P04 patch 13b): correções conferidas no corpo REAL contra a cadeira (CadeiraConferida)" + NL +
   "        float subidaConferida, frenteConferida, proxConferir; int conferencias; bool medidaAntes;"),
  ("            pes.elevacao = w * elevSuave;" + NL,
   "            // 25/11/2026 (P04 patch 13b): sentado, o corpo real é conferido contra a cadeira (pelve no tampo 0…+8 mm, 0 vértice dentro);" + NL +
   "            // a medida nova da cadeira (Objetos.MedirCadeira move a cadeira) zera as correções e a conferência recomeça" + NL +
   "            if (cadeira.medidaNoVisual != medidaAntes) { medidaAntes = cadeira.medidaNoVisual; subidaConferida = 0f; frenteConferida = 0f; conferencias = 0; }" + NL +
   "            if (w < 0.999f || !poseSentada) { if (subidaConferida != 0f || frenteConferida != 0f) { subidaConferida = 0f; frenteConferida = 0f; SincronizarVisual(); } conferencias = 0; }" + NL +
   "            else if (conferencias < 8 && Mathf.Abs(elevSuave - alvo) < 0.002f && Time.time >= proxConferir)" + NL +
   "            {" + NL +
   "                proxConferir = Time.time + 0.5f;" + NL +
   "                if (CadeiraConferida.Conferir(cadeira, out float cs, out float cf, out int cd, out float cp))" + NL +
   "                {" + NL +
   "                    conferencias = Mathf.Abs(cs) < 1e-4f && cf <= 0f ? 8 : conferencias + 1;" + NL +
   "                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -0.10f, 0.30f);" + NL +
   "                    float fAntes = frenteConferida; frenteConferida = Mathf.Clamp(frenteConferida + cf, 0f, 0.25f);" + NL +
   "                    if (frenteConferida != fAntes) SincronizarVisual();" + NL +
   "                    if (Objetos.AjusteCadeira.LOG) Debug.Log($\"[Cadeira] {name}: conferida {conferencias}: pelve {cp:F1} mm, {cd} vértices dentro -> sobe {subidaConferida * 100f:F1} cm, frente {frenteConferida * 100f:F0} cm\");" + NL +
   "                }" + NL +
   "            }" + NL +
   "            pes.elevacao = w * (elevSuave + subidaConferida);" + NL),
  ("                var p = basePos + Tri.Frente(yaw) * seatOffset;",
   "                var p = basePos + Tri.Frente(yaw) * (seatOffset + frenteConferida);   // 25/11/2026 (P04 patch 13b): para o assento"),
 ],
 "Avatar/PesNoChaoNpc.cs": [
  ("                if (!primeiro) quadril.position += Vector3.up * ajuste;",
   "                if (!primeiro) quadril.position += Vector3.up * Mathf.Max(0f, ajuste);   // 25/11/2026 (P04 patch 13b): o ajuste dos pés nunca DESCE quem está sentado"),
 ],
}
NOVO = {"Mundo/CadeiraConferida.cs": os.path.join(AQUI, "Scripts", "Mundo", "CadeiraConferida.cs")}
def main():
    destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, trocas in P.items():
        src = os.path.join(destino, rel) if os.path.exists(os.path.join(destino, rel)) else os.path.join(RAIZ, rel)   # ensaio: a base da cópia
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 patch 13b" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            n = t.count(a)
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:90]!r}"); return 1
            t = t.replace(a, b)
        saida[rel] = (t.replace(NL, "\r\n") if crlf else t, bom); print("conferido:", rel)
    for rel, (t, bom) in saida.items():
        if destino == RAIZ:
            d = os.path.join(AQUI, "antes", os.path.dirname(rel)); os.makedirs(d, exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, "antes", rel))
        pf = os.path.join(destino, rel); os.makedirs(os.path.dirname(pf), exist_ok=True)
        open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("gravado", pf)
    for rel, src in NOVO.items():
        pf = os.path.join(destino, rel); os.makedirs(os.path.dirname(pf), exist_ok=True); shutil.copyfile(src, pf); print("novo", pf)
    return 0
if __name__ == "__main__": sys.exit(main())

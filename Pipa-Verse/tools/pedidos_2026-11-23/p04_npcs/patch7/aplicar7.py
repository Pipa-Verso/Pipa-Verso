# -*- coding: utf-8 -*-
"""P04 patch 7 (25/11/2026, preparo da V4) — sobre o estado REVERTIDO (PesNoChaoNpc c1ba7873, AssentoNpc 33938966).
 1. SOLA (PesNoChaoNpc.cs:71 `solaPe = 0.11f * perna`): a sola era 11 % da perna, não o calçado vestido → calçados Genies 15–33 mm dentro do chão
    (censo v3: 19 de 19). Agora a sola é medida UMA vez na malha mais baixa do corpo vestido (BakeMesh, em pé, pés nivelados, visível): só muda
    a ALTURA do corpo (Elevar), nunca gira junta (LEI: o pé só inclina o que o chão inclina).
 2. TORNOZELO SENTADO (PesNoChaoNpc.cs:346 `PlantarNaCadeira()`, código do P04 de 23/11): girava o pé para plantá-lo → Pai/Mãe do piquenique
    −45°/−37° (LEI −35). Sai a chamada: o pé fica na pose do clipe "sentado" (e o pendurado das crianças continua).
 3. BANCOS REJEITADOS (LugaresCidade.cs:39/232 `BANCO_CHEGADA_CHAO = 0.08f`): o ponto do NavMesh fica 10–18 cm acima do chão real por
    construção (voxel), e 17 dos 33 lugares saíam por isso (t29 da V3). Agora até 0,20 m; acima disso (20–53 cm = outro nível) continua fora.
 4. ASSENTO (AssentoNpc.cs, versão 33938966): 1 vértice dentro em ~9000 derrubava a solução inteira (corpo sem subir → 133–350 vértices).
    Agora, nessa frente, o corpo sobe de 2 em 2 mm até 6 mm (o bumbum continua ≤ 8 mm do assento) até 0 dentro; se não zerar, segue
    sem solução como antes (nada de aceitar vértice dentro).
Uso: python -I aplicar7.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
SOLA = [
 "        // 25/11/2026 (P04 patch 7): a sola de verdade é a do CALÇADO vestido (a malha mais baixa), não 11 % da perna (calçados Genies",
 "        // ficavam 15–33 mm dentro do chão). Medida UMA vez, em pé com os pés nivelados e o corpo visível; muda só a altura do corpo.",
 "        bool solaReal; static Mesh bakeSola;",
 "        void MedirSolaReal()",
 "        {",
 "            if (solaReal || anim == null || peE == null || peD == null || solaPe < 0f) return;",
 "            if (Mathf.Abs(peE.position.y - peD.position.y) > 0.03f) return;",
 "            float menor = float.PositiveInfinity; bool visivel = false;",
 "            if (bakeSola == null) bakeSola = new Mesh();",
 "            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))",
 "            {",
 "                if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;",
 "                if (r.isVisible) visivel = true;",
 "                r.BakeMesh(bakeSola, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bakeSola.vertices;",
 "                for (int i = 0; i < vs.Length; i++) { float y = mt.MultiplyPoint3x4(vs[i]).y; if (y < menor) menor = y; }",
 "            }",
 "            if (!visivel || float.IsInfinity(menor)) return;",
 "            float nova = Mathf.Min(peE.position.y, peD.position.y) - menor;",
 "            if (nova < 0.03f || nova > 0.20f) { solaReal = true; return; }   // malha fora do esperado: fica a anatômica",
 "            float d = nova - solaPe; solaPe = nova; if (solaDedo >= 0f) solaDedo = Mathf.Max(0.005f, solaDedo + d);",
 "            solaReal = true;",
 "        }",
 ""]
P = {
 "Avatar/PesNoChaoNpc.cs": [
  ("            solaDedo = solaPe = -1f;" + NL, "            solaDedo = solaPe = -1f; solaReal = false;   // P04 patch 7" + NL),
  ("            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }" + NL,
   "            if (solaPe < 0f && !Calibrar()) { Elevar(); return; }" + NL + "            MedirSolaReal();   // 25/11/2026 (P04 patch 7)" + NL),
  ("                PlantarNaCadeira();   // 23/11/2026 (P04)",
   "                // PlantarNaCadeira();   // 25/11/2026 (P04 patch 7): SAI — girava o pé para plantar (−45°/−37°, LEI −35°)  (23/11/2026 (P04)"),
  ("        /// <summary>19/11/2026 (T21): folga (m) da sola mais baixa ao chão AGORA",
   NL.join(SOLA) + NL + "        /// <summary>19/11/2026 (T21): folga (m) da sola mais baixa ao chão AGORA"),
 ],
 "Mundo/LugaresCidade.cs": [
  ("        const float BANCO_CHEGADA_CHAO = 0.08f;",
   "        const float BANCO_CHEGADA_CHAO = 0.20f;   // 25/11/2026 (P04 patch 7): era 0,08 — o NavMesh fica 10–18 cm acima do chão real (17 lugares saíam)"),
 ],
 "Mundo/AssentoNpc.cs": [
  ("                foreach (var l in pts) if (g.Dentro(Mundo(l, s, f))) dentro++;" + NL,
   "                foreach (var l in pts) if (g.Dentro(Mundo(l, s, f))) dentro++;" + NL +
   "                // 25/11/2026 (P04 patch 7): poucos vértices dentro não derrubam a frente inteira — sobe 2, 4, 6 mm (bumbum segue ≤ 8 mm) até 0" + NL +
   "                for (float extra = 0.002f; dentro > 0 && dentro <= 200 && extra <= 0.0061f && s + extra <= SUBIDA_MAX + 1e-4f; extra += 0.002f)" + NL +
   "                {" + NL +
   "                    int d2 = 0; foreach (var l in pts) if (g.Dentro(Mundo(l, s + extra, f))) d2++;" + NL +
   "                    if (d2 < dentro) { dentro = d2; if (d2 == 0) { s += extra; break; } }" + NL +
   "                }" + NL),
 ],
}
def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, trocas in P.items():
        src = os.path.join(destino, rel) if os.path.exists(os.path.join(destino, rel)) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 patch 7" in t: print("já aplicado:", rel); continue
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

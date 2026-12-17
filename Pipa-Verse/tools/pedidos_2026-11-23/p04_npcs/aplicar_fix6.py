# -*- coding: utf-8 -*-
"""P04 FIX6 (25/11 17:00, ordem do coordenador):
 (1) AJUSTE ÚNICO do sentar na cadeira. Antes a altura do sentado era a soma de 4 coisas: ajuste congelado dos pés (PesNoChaoNpc), elevação
     medida/provisória (elevSuave), subida conferida (no máx. 8 conferências a cada 0,5 s, presa em −10…+30 cm) e LimitarSentado (puxa pelo pé).
     Despejos final3: Mãe 2 flutuando 0,38 m, Pai 2/3 afundados ~10 cm com elevações diferentes. Agora: altura = UMA medida na malha do corpo
     real (pelve × tampo, CadeiraConferida) a cada 0,25 s, sem teto de conferências, correção inteira (−60…+60 cm); com ela (alturaPelaMalha)
     o congelado dos pés e o LimitarSentado saem. Pelve com parte fora do tampo (antes NaN, só avançava) mede pelo que está sobre o tampo.
 (2) Patch 15 (velocidade do "andar" = 0,910 × humanScale, estimada) devolvido à linha de antes das 16:00 (sem prova de que não causa deslize).
 (3) Braço dentro do tronco na pose calculada (Bento, Heitor, Mel 19–23 mm): o braço gira 4° para fora no ombro depois da pose; a mão mantém a rotação.
Uso: python -I aplicar_fix6.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10)
BRACO = NL.join([
 "            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6",
 "        }",
 "        /// <summary>25/11/2026 (P04 FIX6): na pose calculada (empinar) o braço encostava 19–23 mm DENTRO do tronco (Bento, Heitor, Mel: 6 vértices).",
 "        /// O braço gira para fora (afasta do eixo do tronco) BRACO_AFASTAR graus no ombro; a mão continua com a mesma rotação no mundo.</summary>",
 "        public static float BRACO_AFASTAR = 4f;",
 "        void AfastarBracosDoTronco()",
 "        {",
 "            var peito = anim.GetBoneTransform(HumanBodyBones.UpperChest); if (peito == null) peito = anim.GetBoneTransform(HumanBodyBones.Chest);",
 "            if (peito == null || quadril == null) return;",
 "            var eixo = (peito.position - quadril.position).normalized;",
 "            for (int k = 0; k < 2; k++)",
 "            {",
 "                var o = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);",
 "                var c = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);",
 "                var m = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); if (o == null || c == null || m == null) continue;",
 "                var lado = o.position - peito.position; lado -= Vector3.Dot(lado, eixo) * eixo; if (lado.sqrMagnitude < 1e-8f) continue;",
 "                var v = c.position - o.position; var ax = Vector3.Cross(v, lado); if (ax.sqrMagnitude < 1e-10f) continue;",
 "                var rm = m.rotation; o.rotation = Quaternion.AngleAxis(BRACO_AFASTAR, ax.normalized) * o.rotation; m.rotation = rm;",
 "            }",
 "        }"])
P = {
 "Mundo/CadeiraConferida.cs": [
  ("            if (comTampo < 0.8f * pel) { frente = PASSO_FRENTE; return true; }",
   "            if (comTampo == 0) { frente = PASSO_FRENTE; return true; }   // P04 FIX6: nada sobre o tampo -> só avança" + NL +
   "            if (comTampo < 0.8f * pel) frente = PASSO_FRENTE;   // P04 FIX6: parte fora do tampo -> avança E mede a altura pelo que está sobre ele" + NL +
   "            if (false)"),
 ],
 "Morador.cs": [
  ("            else if (conferencias < 8 && Mathf.Abs(elevSuave - alvo) < 0.002f && Time.time >= proxConferir)",
   "            else if (Time.time >= proxConferir)   // 25/11/2026 (P04 FIX6): ajuste ÚNICO pela malha, sempre (sem teto de 8)"),
  ("                proxConferir = Time.time + 0.5f;", "                proxConferir = Time.time + 0.25f;"),
  ("                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -0.10f, 0.30f);",
   "                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -0.60f, 0.60f); pes.alturaPelaMalha = true;   // P04 FIX6"),
  ("            pes.elevacao = w * (elevSuave + subidaConferida);",
   "            if (w < 0.999f || !poseSentada) pes.alturaPelaMalha = false;   // P04 FIX6" + NL +
   "            pes.elevacao = w * (elevSuave + subidaConferida);"),
 ],
 "Personagem.cs": [
  ("            if (real != null && NaturalGenies.TryGetValue(real, out var vg) && vg > 0.05f) // 25/11 P04 patch 15: o passo do clipe humanoide escala com humanScale (medido na V5d: fator 1,18–2,05 por corpo com lossyScale)" + NL +
   "            return real == \"andar\" && animator != null && animator.isHuman ? 0.9100f * animator.humanScale : vg * (animator != null ? animator.transform.lossyScale.y : 1f);",
   "            if (real != null && NaturalGenies.TryGetValue(real, out var vg) && vg > 0.05f) return vg * (animator != null ? animator.transform.lossyScale.y : 1f);   // P04 FIX6: patch 15 devolvido (linha de antes das 16:00)"),
 ],
 "Avatar/PesNoChaoNpc.cs": [
  ("            LimitarTornozelos(); Ajustar();" + NL + "        }", BRACO),
  ("        [System.NonSerialized] public bool suspenso;",
   "        [System.NonSerialized] public bool suspenso;" + NL +
   "        /// <summary>25/11/2026 (P04 FIX6): a altura do sentado vem SÓ da medida na malha (Morador/CadeiraConferida): sem congelado dos pés nem LimitarSentado.</summary>" + NL +
   "        [System.NonSerialized] public bool alturaPelaMalha;"),
  ("                if (!primeiro) quadril.position += Vector3.up * Mathf.Max(0f, ajuste);",
   "                if (!primeiro && !alturaPelaMalha) quadril.position += Vector3.up * Mathf.Max(0f, ajuste);   // P04 FIX6"),
  ("                LimitarSentado();   // t08",
   "                if (!alturaPelaMalha) LimitarSentado();   // P04 FIX6 | t08"),
 ],
}
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    for rel, trocas in P.items():
        alvo = os.path.join(copia or RAIZ, rel); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 FIX6" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            if t.count(a) != 1: print(f"FALHA {rel}: trecho {t.count(a)}x: {a[:70]!r}"); return 1
            t = t.replace(a, b)
        os.makedirs(os.path.dirname(alvo), exist_ok=True)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", rel)
    return 0
if __name__ == "__main__": sys.exit(main())

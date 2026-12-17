# -*- coding: utf-8 -*-
"""P04 FIX3 (25/11 16:40), causas achadas DEPOIS do Play final2:
 (1) SOLA DOS EMPINADORES −14…−20 mm com a SolaDoCalcado medindo certo (78–88 mm): o PoseCalculadaGenies (ordem 20000) roda DEPOIS do PesNoChaoNpc
     (10050) e reescreve a posição local de todos os ossos, inclusive o QUADRIL (PoseCalculadaGenies.cs:415/439/478), com os valores do arquivo da pose
     de empinar — o ajuste de altura (e o limite do tornozelo) se perde. O próprio PoseCalculadaGenies chama IAjusteDepoisDaPose nos componentes do
     objeto da fonte (DepoisDaPose, :321–326; o EmpinarComoJogador fica no mesmo objeto que o PesNoChaoNpc). Correção: PesNoChaoNpc implementa
     IAjusteDepoisDaPose e refaz LimitarTornozelos + Ajustar depois da pose (a pose é reescrita a cada quadro: não acumula).
 (2) CADEIRA — moradora EM PÉ atravessando a cadeira (foto 16:16): na fase "de_pe" o Morador fica a STAND = 0,42 m do ponto de sentar
     (Morador.cs:43/253); com a cadeira medida, a borda da frente fica até 0,45 m adiante do quadril -> as pernas de quem está em pé ficam dentro.
     Correção: em pé, o recuo é o maior entre STAND e (borda da frente da cadeira + 0,15 m), medido uma vez na malha da cadeira (CadeiraConferida).
Uso: python -I aplicar_fix3.py [--copia DIR | --desfazer]   (no Assets exige as travas; quem chama confere play=False)"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10)
P = {
 "Avatar/PesNoChaoNpc.cs": [
  ("    public class PesNoChaoNpc : MonoBehaviour" + NL,
   "    public class PesNoChaoNpc : MonoBehaviour, IAjusteDepoisDaPose   // 25/11/2026 (P04 FIX3): refaz a altura depois da pose calculada" + NL),
  ("        Vector3? quadrilDeixado; Quaternion rotDeixada;" + NL,
   "        Vector3? quadrilDeixado; Quaternion rotDeixada;" + NL +
   "        /// <summary>25/11/2026 (P04 FIX3): o PoseCalculadaGenies (20000) reescreve o quadril DEPOIS deste componente (10050) — na pose de empinar a" + NL +
   "        /// sola do calçado e o limite do tornozelo se perdiam (empinadores −14…−20 mm). Depois da pose: tornozelo na LEI e altura de novo.</summary>" + NL +
   "        public void AjustarDepoisDaPose(Transform quadrilPose)" + NL +
   "        {" + NL +
   "            if (anim == null || quadril == null || !anim.gameObject.activeInHierarchy) return;" + NL +
   "            LimitarTornozelos(); Ajustar();" + NL +
   "        }" + NL),
 ],
 "Morador.cs": [
  ("                seatOffset = STAND;" + NL,
   "                seatOffset = Mathf.Max(STAND, RecuoEmPe());   // 25/11/2026 (P04 FIX3): em pé, fora da cadeira (borda da frente + 0,15 m)" + NL),
  ("        void AtualizarCadeira(float dt)" + NL,
   "        float recuoEmPe = -1f;" + NL +
   "        /// <summary>25/11/2026 (P04 FIX3): distância (m) do ponto de sentar até a borda da frente da cadeira + 0,15 m, medida uma vez na malha.</summary>" + NL +
   "        float RecuoEmPe()" + NL +
   "        {" + NL +
   "            if (recuoEmPe >= 0f) return recuoEmPe;" + NL +
   "            Objetos.ObjetoPreso cad = null; foreach (var p in props) if (p.prop == \"banquinho\") { cad = p; break; }" + NL +
   "            if (cad == null || cad.pivot == null || !cad.medidaNoVisual) return STAND;" + NL +
   "            float borda = 0f; var fr = Tri.Frente(yaw);" + NL +
   "            foreach (var r in cad.pivot.GetComponentsInChildren<Renderer>()) { var b = r.bounds; for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, b.center.y, (i & 4) == 0 ? b.min.z : b.max.z); borda = Mathf.Max(borda, Vector3.Dot(c - basePos, fr)); } }" + NL +
   "            recuoEmPe = Mathf.Clamp(borda + 0.15f, STAND, 1.0f); return recuoEmPe;" + NL +
   "        }" + NL + NL +
   "        void AtualizarCadeira(float dt)" + NL),
  ("                seatOffset = STAND * Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));" + NL,
   "                seatOffset = Mathf.Max(STAND, RecuoEmPe()) * Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));   // P04 FIX3" + NL),
 ],
}
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    for rel, trocas in P.items():
        alvo = os.path.join(copia or RAIZ, rel); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        pares = [(b, a) for a, b in reversed(trocas)] if "--desfazer" in sys.argv else trocas
        if "--desfazer" not in sys.argv and "P04 FIX3" in t: print("já aplicado:", rel); continue
        for a, b in pares:
            if t.count(a) != 1: print(f"FALHA {rel}: trecho {t.count(a)}x: {a[:70]!r}"); return 1
            t = t.replace(a, b)
        os.makedirs(os.path.dirname(alvo), exist_ok=True)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", rel)
    return 0
if __name__ == "__main__": sys.exit(main())

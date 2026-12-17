# -*- coding: utf-8 -*-
"""P04 FIX8 (25/11 17:40) — altura de quem senta, pela causa achada nos despejos do final4/4b:
 (1) Sentado, o PesNoChaoNpc.Ajustar copiava o quadril do MOTOR inteiro (x, y, z); o AndarGenies (estado 3) também mantinha a altura do motor.
     Despejos: base antes da elevação ~1,09 m acima do chão (o quadril EM PÉ do motor) -> elevação −0,6 m para compensar, presa no teto.
     Agora, sentado (suspenso), o Ajustar copia só o XZ do motor e o AndarGenies usa a altura do CLIPE sentado.
 (2) Conferência da cadeira (CadeiraConferida): o topo achado 40 cm acima da pelve era o do ENCOSTO (Mãe 2 subiu até +68 cm). Agora a pelve
     sobre a cadeira mede contra a altura do TAMPO (Grade.assento), nunca o encosto; parte fora do tampo avança E mede.
 (3) Morador: conferência sempre (sem teto de 8), a cada 0,25 s, correção inteira; com a altura medida (alturaPelaMalha) sem congelado dos pés
     nem LimitarSentado (campo já existe no PesNoChaoNpc, FIX6).
Uso: python -I aplicar_fix8.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10)
P = {
 "Avatar/PesNoChaoNpc.cs": [
  ("                if (d.sqrMagnitude > 1e-6f) quadril.position += d;",
   "                if (suspenso) d.y = 0f;   // 25/11/2026 (P04 FIX8): sentado, a altura vem do clipe sentado (o motor tinha o quadril EM PÉ, ~1,09 m)" + NL +
   "                if (d.sqrMagnitude > 1e-6f) quadril.position += d;"),
 ],
 "Avatar/AndarGenies.cs": [
  ("            if (estadoAtual != 3) corpo.y = Mathf.Lerp(poseMotor.bodyPosition.y, poseAndar.bodyPosition.y, peso);   // sentado: altura do banco (motor)",
   "            corpo.y = Mathf.Lerp(poseMotor.bodyPosition.y, poseAndar.bodyPosition.y, peso);   // 25/11/2026 (P04 FIX8): sentado também na altura do CLIPE (o motor estava em pé)"),
 ],
 "Mundo/CadeiraConferida.cs": [
  ("            int pel = 0, comTampo = 0; float menor = float.PositiveInfinity;",
   "            int pel = 0, comTampo = 0; float menor = float.PositiveInfinity, menorAss = float.PositiveInfinity;   // P04 FIX8"),
  ("                    pel++;" + NL,
   "                    pel++;" + NL +
   "                    if (l.x >= g.lim.min.x && l.x <= g.lim.max.x && l.z >= g.lim.min.z && l.z <= g.lim.max.z && l.y > g.assento) menorAss = Mathf.Min(menorAss, (l.y - g.assento) * sy);   // P04 FIX8: contra o TAMPO" + NL),
  ("            if (comTampo < 0.8f * pel) { frente = PASSO_FRENTE; return true; }",
   "            // P04 FIX8: acima do tampo (o raio de +40 cm achava o ENCOSTO), mede contra a altura do tampo (Grade.assento)" + NL +
   "            if (comTampo == 0 && !float.IsInfinity(menorAss)) { pelveMm = menorAss * 1000f; if (menorAss > CONTATO_MAX) subir = -menorAss + 0.001f; return true; }" + NL +
   "            if (comTampo == 0) { frente = PASSO_FRENTE; return true; }" + NL +
   "            if (comTampo < 0.8f * pel) frente = PASSO_FRENTE;   // P04 FIX8: parte fora do tampo: avança E mede"),
 ],
 "Morador.cs": [
  ("            else if (conferencias < 8 && Mathf.Abs(elevSuave - alvo) < 0.002f && Time.time >= proxConferir)",
   "            else if (Time.time >= proxConferir)   // 25/11/2026 (P04 FIX8): conferência sempre (sem teto de 8)"),
  ("                proxConferir = Time.time + 0.5f;", "                proxConferir = Time.time + 0.25f;"),
  ("                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -0.10f, 0.30f);",
   "                    subidaConferida = Mathf.Clamp(subidaConferida + cs, -1.0f, 1.0f); pes.alturaPelaMalha = true;   // P04 FIX8"),
  ("            pes.elevacao = w * (elevSuave + subidaConferida);",
   "            if (w < 0.999f || !poseSentada) pes.alturaPelaMalha = false;   // P04 FIX8" + NL +
   "            pes.elevacao = w * (elevSuave + subidaConferida);"),
 ],
}
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    for rel, trocas in P.items():
        alvo = os.path.join(copia or RAIZ, rel); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, rel)
        raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        if "P04 FIX8" in t: print("já aplicado:", rel); continue
        for a, b in trocas:
            if t.count(a) != 1: print(f"FALHA {rel}: trecho {t.count(a)}x: {a[:70]!r}"); return 1
            t = t.replace(a, b)
        os.makedirs(os.path.dirname(alvo), exist_ok=True)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", rel)
    return 0
if __name__ == "__main__": sys.exit(main())

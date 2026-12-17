# 25/11/2026 (P04 SENTAR): referencial dos clipes de cadeira do jogador no NPC. Lido FORA do Unity nos .anim (Resources/AnimacoesJogadorGenies):
#   cadeira_sentar   RootT.z 0,772 -> 0,274 (y 0,940 -> 0,990)   | cadeira_sentado RootT.z 0,272 (y 0,982) | cadeira_levantar 0,274 -> 0,772
#   idle_peso        RootT.z -0,039 (y 0,946)                     | sentar/sentado genericos: z -0,039 -> -0,161 (sem passo)
# (KeepOriginalPositionXZ/Y = 1: valores no referencial da CADEIRA, em unidades de humanScale; a pose do jogador pose_cadeira_sentar.json leva o
# quadril de 0,620 a 0,129 m: o mesmo passo de ~0,49.) O clipe comeca em pe 0,772 a frente da origem; o idle fica a -0,039. Para o NPC nao saltar
# ao trocar idle <-> cadeira_*, o quadril recua (0,772 + 0,039) x humanScale enquanto toca um clipe cadeira_*, entrando/saindo no tempo da mistura.
# argv[1] = sentar/Morador.cs ja com aplicar_transicao.py e aplicar_clipes_cadeira.py.
import io, sys

f = sys.argv[1]
s = io.open(f, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
s = s.replace("\r\n", "\n")


def rep(a, b):
    global s
    if b in s:
        return
    assert s.count(a) == 1, (a[:80], s.count(a))
    s = s.replace(a, b)


rep("        public static bool USAR_CLIPES_CADEIRA = true;\n",
    "        public static bool USAR_CLIPES_CADEIRA = true;\n"
    "        /// <summary>P04 SENTAR: distância (em humanScale) entre onde o idle fica e onde o clipe cadeira_sentar começa em pé (RootT.z 0,772 − (−0,039), lido dos .anim).</summary>\n"
    "        public static float CADEIRA_CLIPE_FRENTE = 0.811f;\n"
    "        float pesoClipeCadeira; Vector3 clipeFrenteUlt;\n")
rep("            if (seatPhase == null) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 14f + Random.value * 10f; }\n",
    "            if (seatPhase == null) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 14f + Random.value * 10f; pesoClipeCadeira = cc ? 1f : 0f; }\n")
rep("                if (seatT >= d) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 18f + Random.value * 12f; }\n            }\n            SincronizarVisual();",
    "                if (seatT >= d) { seatPhase = \"sentado\"; seatT = 0f; seatNext = 18f + Random.value * 12f; }\n            }\n"
    "            // o recuo do referencial da cadeira entra com a mistura do clipe cadeira_sentar (0,2 s) e sai com a do idle (0,3 s)\n"
    "            bool noClipe = cc && seatPhase != \"de_pe\";\n"
    "            pesoClipeCadeira = Mathf.MoveTowards(pesoClipeCadeira, noClipe ? 1f : 0f, dt / (noClipe ? 0.2f : 0.3f));\n"
    "            SincronizarVisual();")
rep("                var ja = pes.FrenteAplicada + Vector3.up * pes.ElevacaoAplicada;",
    "                var ja = pes.FrenteAplicada - clipeFrenteUlt + Vector3.up * pes.ElevacaoAplicada;   // sem o recuo do referencial do clipe")
rep("cadeiraFixada = CadeiraConferida.FixarNoCorpo(cadeira, yaw, basePos.y, pes.FrenteAplicada);",
    "cadeiraFixada = CadeiraConferida.FixarNoCorpo(cadeira, yaw, basePos.y, pes.FrenteAplicada - clipeFrenteUlt);")
rep("            pes.elevacao = a.y; pes.frente = new Vector3(a.x, 0f, a.z);",
    "            float hs = model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;\n"
    "            clipeFrenteUlt = -Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs * pesoClipeCadeira);\n"
    "            pes.elevacao = a.y; pes.frente = new Vector3(a.x, 0f, a.z) + clipeFrenteUlt;")
io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
print("referencial do clipe aplicado")

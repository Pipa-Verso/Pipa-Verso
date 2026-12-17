# 25/11/2026 (JOGADOR-BIO, ORDEM DO DONO 23:35: "a gente já tem a animação pronta no avatar do jogador, é pra usar essas animações nos NPCs…
# é só arrumar no código"): o NPC anda pelo MESMO caminho do jogador.
#  1) Personagem.cs — NpcAndarNovo passa a LIGADO por padrão: o NPC Genies que tocaria "andar" (e os rótulos andar_*) toca "andar_jogador"; o ritmo
#     já é velocidade do corpo ÷ velocidade natural do clipe (VelocidadeNatural), a mesma conta do Jogador.cs:770–771.
#  2) Demo/PersonagemMovel.cs e EmpinarComoJogador.cs — o corpo se deslocando acima de 0,15 m/s já põe as pernas para andar (era 0,3 / 0,2),
#     e o ritmo pode descer até 0,08× (era 0,3×) para o pé acompanhar o corpo devagar.
# Jogador, clipes e PesNoChaoNpc intactos. Só com a trava do Unity e o editor FECHADO. Cópias datadas em ../antes/.
#   python -I aplicar_andar_ligado.py [--desfazer]
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.path.join(AQUI, "..", "antes")
ARQS = {"Personagem.cs": "Personagem_2026-11-25_2345_antes_andar_ligado.cs", os.path.join("Demo", "PersonagemMovel.cs"): "PersonagemMovel_2026-11-25_2345_antes_andar_ligado.cs",
        "EmpinarComoJogador.cs": "EmpinarComoJogador_2026-11-25_2345_antes_andar_ligado.cs",
        # 3) Morador.cs e Mundo/NavegacaoNpc.cs — o ritmo mínimo do andar era 0,6× e 0,5×: com o andar_jogador (≈1,66 m/s no corpo do NPC) o pé
        #    andaria a pelo menos 1,0 m/s com o corpo mais devagar. Passa ao mesmo RITMO_MIN do PersonagemMovel.
        "Morador.cs": "Morador_2026-11-25_2345_antes_andar_ligado.cs", os.path.join("Mundo", "NavegacaoNpc.cs"): "NavegacaoNpc_2026-11-25_2345_antes_andar_ligado.cs"}
if "--desfazer" in sys.argv:
    for rel, c in ARQS.items(): shutil.copyfile(os.path.join(ANTES, c), os.path.join(S, rel))
    print("desfeito"); sys.exit(0)
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)


def editar(rel, trocas):
    p = os.path.join(S, rel); raw = open(p, "rb").read(); t = raw.decode("utf-8-sig"); bom, crlf = raw.startswith(BOM), CRLF in t; s = t.replace(CRLF, LF)
    for a, b in trocas:
        assert s.count(a) == 1, (rel, s.count(a), a[:90]); s = s.replace(a, b)
    shutil.copyfile(p, os.path.join(ANTES, ARQS[rel]))
    if crlf: s = s.replace(LF, CRLF)
    return p, (BOM if bom else b"") + s.encode("utf-8")


saidas = [
    editar("Personagem.cs", [
        ("fora da lei da biomecânica (medidas/biomecanica_npcs_andar.txt). DESLIGADA por padrão: o jogo fica como está.</summary>\n        public static bool NpcAndarNovo = false;",
         "fora da lei da biomecânica (medidas/biomecanica_npcs_andar.txt). LIGADA por padrão desde 25/11 23:45 (ordem do dono: usar nos NPCs as\n"
         "        /// animações prontas do jogador). Desligar aqui devolve o \"andar\" antigo.</summary>\n        public static bool NpcAndarNovo = true;")]),
    editar(os.path.join("Demo", "PersonagemMovel.cs"), [
        ("            if (indo && speedNow <= 0.3f)\n", "            if (indo && speedNow <= VEL_ANDA)\n"),
        ("            else if (speedNow > 0.3f)\n", "            else if (speedNow > VEL_ANDA)\n"),
        ("personagem.Tocar(a, 0.3f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), 0.3f, 1.8f)", "personagem.Tocar(a, 0.3f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), RITMO_MIN, 1.8f)"),
        ("        public bool Andando => indo;\n",
         "        public bool Andando => indo;\n"
         "        /// <summary>25/11/2026 (ordem do dono: ninguém desliza): acima desta velocidade do corpo (m/s) as pernas andam; abaixo, parado. Era 0,3.</summary>\n"
         "        public static float VEL_ANDA = 0.15f;\n"
         "        /// <summary>Ritmo mínimo do clipe de andar (velocidade do corpo ÷ velocidade natural do clipe). Era 0,3: abaixo disso o pé andava mais que o corpo.</summary>\n"
         "        public static float RITMO_MIN = 0.08f;\n")]),
    editar("EmpinarComoJogador.cs", [
        ("bool pernasAndam = andando && ((movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > 0.09f) || (vReal > 0.2f && vReal < 15f));",
         "float vAnda = Demo.PersonagemMovel.VEL_ANDA;   // 25/11/2026 (ordem do dono): o mesmo limiar do PersonagemMovel (0,15 m/s; era 0,3 e 0,2)\n"
         "            bool pernasAndam = andando && ((movel.agente != null && movel.agente.enabled && movel.agente.velocity.sqrMagnitude > vAnda * vAnda) || (vReal > vAnda && vReal < 15f));")]),
    editar("Morador.cs", [
        ("m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.6f, 1.8f));", "m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.8f));   // 25/11 (ordem do dono): era 0,6")]),
    editar(os.path.join("Mundo", "NavegacaoNpc.cs"), [
        ("p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), 0.5f, 1.6f));", "p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.6f));   // 25/11 (ordem do dono): era 0,5")]),
]
for p, dados in saidas: open(p, "wb").write(dados)
print("aplicado:", ", ".join(ARQS))

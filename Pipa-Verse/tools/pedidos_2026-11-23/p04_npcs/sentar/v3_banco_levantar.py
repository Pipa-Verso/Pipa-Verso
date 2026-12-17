# 26/11/2026 (P04 SENTAR v3): sentar e levantar COM PASSO tambem no banco e na saida da noite — nas tres maquinas de estado que sentam/levantam
# NPC (AgendaNpc, GTA4/Populacao/OcupanteCenario, RecolherNoite) o deslize da raiz (Lerp chegada <-> assento, STAND) sai quando o corpo tem os
# clipes de cadeira do jogador: toca cadeira_sentar / cadeira_sentado / cadeira_levantar com a RAIZ parada no referencial do assento (o passo e
# do clipe: RootT.z 0,772 <-> 0,274) e, no fim do levantar, a raiz vai de uma vez para onde o clipe deixou o corpo, com o idle sem mistura.
# Sem os clipes de cadeira (corpo antigo) fica tudo como era.
# Uso: python -I v3_banco_levantar.py <Mundo/AssentoNpc.cs> <Mundo/AgendaNpc.cs> <GTA4/Populacao/OcupanteCenario.cs> <Mundo/RecolherNoite.cs>
import io, sys


def editar(f, pares, todas=()):
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    for a, b in pares:
        if b in s:
            continue
        assert s.count(a) == 1, (f, a[:90], s.count(a))
        s = s.replace(a, b)
    for a, b in todas:   # todas as ocorrências (já trocadas não casam de novo)
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)


AJUDA = """        // ---- 26/11/2026 (P04 SENTAR v3): sentar/levantar com os clipes de cadeira do jogador (o passo está no clipe; a raiz não desliza)
        /// <summary>Liga o sentar/levantar pelos clipes cadeira_* do jogador em quem os tem.</summary>
        public static bool USAR_CLIPES_CADEIRA = true;
        /// <summary>Lidos dos .anim (× humanScale): RootT.z do cadeira_sentado (0,272) e a distância entre o idle e o começo em pé do cadeira_sentar (0,811).</summary>
        public static float CLIPE_SENTADO_Z = 0.272f, CLIPE_FRENTE = 0.811f;
        /// <summary>O corpo tem os três clipes de cadeira do jogador.</summary>
        public static bool Clipes(Personagem p) => USAR_CLIPES_CADEIRA && p != null && p.Duracao("cadeira_sentar") > 0.1f && p.Duracao("cadeira_levantar") > 0.1f && p.Tem("cadeira_sentado");
        /// <summary>"sentar"/"sentado"/"levantar" viram "cadeira_…" em quem tem os clipes; o resto passa igual.</summary>
        public static string Nome(Personagem p, string clipe) => Clipes(p) && (clipe == "sentar" || clipe == "sentado" || clipe == "levantar") ? "cadeira_" + clipe : clipe;
        static float Hs(Personagem p) => p != null && p.Animator != null && p.Animator.isHuman ? p.Animator.humanScale : 1f;
        /// <summary>Raiz (referencial do assento) em que o clipe cadeira_sentado deixa o quadril sobre o ponto de sentar <paramref name="assento"/>.</summary>
        public static Vector3 Raiz(Vector3 assento, float chaoY, float yaw, Personagem p) { var r = assento - Tri.Frente(yaw) * (CLIPE_SENTADO_Z * Hs(p)); return new Vector3(r.x, chaoY, r.z); }
        public static Vector3 Raiz(LugaresCidade.Lugar l, Personagem p) => Raiz(l.pos, l.chegada.y, Tri.YawDe(l.olhar), p);
        /// <summary>Onde o clipe cadeira_levantar deixa o corpo em pé, a partir da raiz do assento.</summary>
        public static Vector3 EmPe(Vector3 raiz, float yaw, Personagem p) => raiz + Tri.Frente(yaw) * (CLIPE_FRENTE * Hs(p));
        /// <summary>A raiz (referencial do clipe) para o clipe cadeira_sentar começar em pé exatamente em <paramref name="emPe"/> (onde o NPC está): sem salto.</summary>
        public static Vector3 RaizDe(Vector3 emPe, float yaw, Personagem p) => emPe - Tri.Frente(yaw) * (CLIPE_FRENTE * Hs(p));
        /// <summary>Destino do caminho para sentar no banco: onde o clipe cadeira_sentar começa em pé (sem os clipes, a chegada de sempre).</summary>
        public static Vector3 Chegada(LugaresCidade.Lugar l, Personagem p)
        {
            if (!Clipes(p)) return l.chegada;
            var e = EmPe(Raiz(l, p), Tri.YawDe(l.olhar), p); e = new Vector3(e.x, l.chegada.y, e.z);
            // o ponto tem de estar no NavMesh (o banco recorta a malha): o mais perto dele até 0,4 m; sem isso, a chegada de sempre
            return UnityEngine.AI.NavMesh.SamplePosition(e, out var h, 0.4f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : l.chegada;
        }
        /// <summary>m do destino em que o NavMeshAgent para quando vai sentar no banco pelos clipes de cadeira (o normal é 0,25); "chegou" a mais 2 cm.</summary>
        public static float PARAR_NO_BANCO = 0.02f;
        /// <summary>s em que a raiz vai de onde o NPC parou até o referencial do assento, no começo do cadeira_sentar (casada com o primeiro passo do clipe).</summary>
        public static float MISTURA_RAIZ = 0.25f;

"""

editar(sys.argv[1], [
    ("        static bool CorpoVisivel(Animator an)\n", AJUDA + "        static bool CorpoVisivel(Animator an)\n"),
    ("p.Animacao.StartsWith(\"sentado\")", "p.Animacao.Contains(\"sentado\")"),
])

editar(sys.argv[2], [
    ("                    p?.Tocar(\"sentar\", 0.25f);\n",
     "                    // 26/11/2026 (P04 SENTAR v3): com os clipes de cadeira a raiz vai de uma vez para o referencial do banco e o passo é do clipe\n"
     "                    // (sem teleporte: a raiz começa onde o clipe começa em pé = onde o NPC está; o que faltar até o referencial do banco entra em MISTURA_RAIZ s)\n"
     "                    if (AssentoNpc.Clipes(p)) { raiz0 = AssentoNpc.RaizDe(transform.position, Tri.YawDe(lugar.olhar), p); m.Reposicionar(raiz0, Tri.YawDe(lugar.olhar)); p.Tocar(\"cadeira_sentar\", 0f); }\n"
     "                    else p?.Tocar(\"sentar\", 0.25f);\n"),
    ("                        var pos = Vector3.Lerp(lugar.chegada, alvo, u);\n",
     "                        var pos = AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : Vector3.Lerp(lugar.chegada, alvo, u);   // v3: sem deslize até o assento\n"),
    ("        Vector3 levDe, levPara; float levYaw;", "        Vector3 levDe, levPara, raiz0; float levYaw;"),
    ("            if (lugar != null) { lugar.ocupado++; nav.IrPara(lugar.chegada); }",
     "            if (lugar != null)\n"
     "            {\n"
     "                lugar.ocupado++;\n"
     "                // v3: para sentar no banco pelos clipes de cadeira, o caminho termina EXATAMENTE onde o clipe cadeira_sentar começa em pé (para a 2 cm)\n"
     "                if (lugar.tipo == LugaresCidade.Tipo.Banco && AssentoNpc.Clipes(p)) nav.IrParaExato(AssentoNpc.Chegada(lugar, p), AssentoNpc.PARAR_NO_BANCO);\n"
     "                else nav.IrPara(lugar.chegada);\n"
     "            }"),
    ("p?.Tocar(\"sentado\", 0.3f);", "p?.Tocar(AssentoNpc.Nome(p, \"sentado\"), 0.3f);"),
    ("            m.Reposicionar(Vector3.Lerp(levDe, levPara, kLev), levYaw);\n",
     "            m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, levPara, kLev), levYaw);   // v3: a raiz fica; o passo é do clipe\n"),
    ("            if (tFase >= d) { m.Reposicionar(levPara, levYaw); Terminar(); }\n",
     "            if (tFase >= d)\n"
     "            {\n"
     "                if (AssentoNpc.Clipes(p)) { p.Tocar(\"idle_peso\", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, levYaw, p), levYaw); }   // v3: onde o clipe deixou o corpo, sem mistura\n"
     "                else m.Reposicionar(levPara, levYaw);\n"
     "                Terminar();\n"
     "            }\n"),
], todas=[
    ("p?.Tocar(\"levantar\", 0.2f)", "p?.Tocar(AssentoNpc.Nome(p, \"levantar\"), 0.2f)"),
    ("p.Duracao(\"sentar\")", "p.Duracao(AssentoNpc.Nome(p, \"sentar\"))"),
    ("p.Duracao(\"levantar\")", "p.Duracao(AssentoNpc.Nome(p, \"levantar\"))"),
])

editar(sys.argv[3], [
    ("{ nav.Suspender(true); p?.Tocar(\"sentar\", 0.25f); }",
     "{ nav.Suspender(true); if (AssentoNpc.Clipes(p)) raiz0 = AssentoNpc.RaizDe(transform.position, yawAlvo, p); p?.Tocar(AssentoNpc.Nome(p, \"sentar\"), AssentoNpc.Clipes(p) ? 0f : 0.25f); }   // P04 SENTAR v3"),
    ("        Vector3 chegada, levDe; bool sentou;", "        Vector3 chegada, levDe, raiz0; bool sentou;"),
    ("                m.Reposicionar(Vector3.Lerp(chegada, assento, u), yawAlvo);\n",
     "                m.Reposicionar(AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : Vector3.Lerp(chegada, assento, u), yawAlvo);   // v3: sem deslize até o assento\n"),
    ("if (!sentou && tFase > ds) { sentou = true; p?.Tocar(Animacao(), 0.3f); }",
     "if (!sentou && tFase > ds) { sentou = true; p?.Tocar(AssentoNpc.Nome(p, Animacao()), 0.3f); }"),
    ("{ m.Reposicionar(Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar(",
     "{ m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar("),
    ("if (tFase >= d) { if (tipo.tarefa == TarefaCenario.Sentado) m.Reposicionar(chegada, yawAlvo); Encerrar(true); }",
     "if (tFase >= d)\n"
     "                        {\n"
     "                            if (tipo.tarefa == TarefaCenario.Sentado)\n"
     "                            {\n"
     "                                if (AssentoNpc.Clipes(p)) { p.Tocar(\"idle_peso\", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, yawAlvo, p), yawAlvo); }   // v3\n"
     "                                else m.Reposicionar(chegada, yawAlvo);\n"
     "                            }\n"
     "                            Encerrar(true);\n"
     "                        }"),
], todas=[
    ("p?.Tocar(\"levantar\", 0.2f)", "p?.Tocar(AssentoNpc.Nome(p, \"levantar\"), 0.2f)"),
    ("p.Duracao(\"sentar\")", "p.Duracao(AssentoNpc.Nome(p, \"sentar\"))"),
    ("p.Duracao(\"levantar\")", "p.Duracao(AssentoNpc.Nome(p, \"levantar\"))"),
])

editar(sys.argv[4], [
    ("m.model.Animacao.StartsWith(\"sentado\")", "m.model.Animacao.Contains(\"sentado\")"),
    ("p.dur = Mathf.Max(0.5f, m.model.Duracao(\"levantar\")); m.model.Tocar(\"levantar\", 0.2f); }",
     "p.dur = Mathf.Max(0.5f, m.model.Duracao(AssentoNpc.Nome(m.model, \"levantar\"))); m.model.Tocar(AssentoNpc.Nome(m.model, \"levantar\"), 0.2f);\n"
     "                                   if (AssentoNpc.Clipes(m.model)) m.Reposicionar(m.transform.position, p.yaw); }   // v3: a raiz do sentado passa a ser a base (não volta ao ponto antigo)"),
    ("                    m.Reposicionar(p.pos + Tri.Frente(p.yaw) * (STAND * k), p.yaw);\n"
     "                    if (p.t >= p.dur) { p.pos = m.transform.position; ComecarAndar(p); }\n",
     "                    bool cc = AssentoNpc.Clipes(m.model);\n"
     "                    if (!cc) m.Reposicionar(p.pos + Tri.Frente(p.yaw) * (STAND * k), p.yaw);   // v3: com os clipes de cadeira a raiz fica; o passo é do clipe\n"
     "                    if (p.t >= p.dur)\n"
     "                    {\n"
     "                        if (cc) { m.model.Tocar(\"idle_peso\", 0f); var e = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); m.Reposicionar(new Vector3(e.x, p.pos.y, e.z), p.yaw); }\n"
     "                        p.pos = m.transform.position; ComecarAndar(p);\n"
     "                    }\n"),
])
# NavegacaoNpc (5º arquivo): destino exato. O normal para a 0,25 m do alvo e dá "chegou" a 0,45 m; para sentar pelo clipe o NPC tem de parar no ponto.
if len(sys.argv) > 5:
    editar(sys.argv[5], [
        ("        public void IrPara(Vector3? alvoPos)\n        {\n            destino = alvoPos;\n",
         "        float folgaChegada = 0.2f;\n"
         "        /// <summary>26/11/2026 (P04 SENTAR v3): vai até <paramref name=\"alvoPos\"/> e para a <paramref name=\"parar\"/> m dele (o normal é 0,25 m, com \"chegou\" a 0,45 m):\n"
         "        /// para sentar no banco pelos clipes de cadeira o corpo tem de parar onde o clipe começa.</summary>\n"
         "        public void IrParaExato(Vector3 alvoPos, float parar)\n"
         "        {\n"
         "            IrPara(alvoPos); folgaChegada = 0.02f;\n"
         "            if (ag != null) ag.stoppingDistance = Mathf.Max(0.01f, parar);\n"
         "        }\n\n"
         "        public void IrPara(Vector3? alvoPos)\n        {\n            destino = alvoPos;\n"
         "            folgaChegada = 0.2f; if (ag != null) ag.stoppingDistance = 0.25f;   // v3: o destino comum volta à parada de sempre\n"),
        ("&& ag.remainingDistance <= ag.stoppingDistance + 0.2f;", "&& ag.remainingDistance <= ag.stoppingDistance + folgaChegada;"),
        ("                if (!ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + 0.2f)", "                if (!ag.pathPending && ag.remainingDistance <= ag.stoppingDistance + folgaChegada)"),
    ])
print("levantar com passo: AssentoNpc (ajudas), AgendaNpc, OcupanteCenario, RecolherNoite, NavegacaoNpc")

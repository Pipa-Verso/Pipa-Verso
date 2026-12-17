# Chuva etapa 4 — edições POR ÂNCORA nos arquivos que já existem no Assets (nunca cópia do arquivo inteiro: outras sessões
# — etapa 5 da chuva etc. — editam os mesmos arquivos). Cada edição: (âncora exata que tem de aparecer 1 vez, texto novo).
# Uma edição já aplicada (o texto novo já está lá) é pulada — rodar duas vezes não duplica.

MISSAO_CAMPOS_OLD = """            public Vector3? pontoPegar; public Vector3 frentePegar;
        }"""
MISSAO_CAMPOS_NEW = """            public Vector3? pontoPegar; public Vector3 frentePegar;
            /// <summary>Chuva etapa 4: 0 empinando, 1 recolhendo a pipa, 2 no abrigo (ou parado esperando sair da vista),
            /// 3 sumido (fora da vista), 4 voltando ao posto.</summary>
            public int chuva; public float chuvaEspera; public bool chuvaAbrigo;
        }"""

MISSAO_PASSO_OLD = """            var olho = jogador.Posicao;
            foreach (var e in praca_)
            {
                bool cacando"""
MISSAO_PASSO_NEW = """            var olho = jogador.Posicao;
            ChuvaEmpinadores(dt);                                    // chuva etapa 4
            foreach (var e in praca_)
            {
                bool cacando"""

MISSAO_BOT_OLD = """                if (!e.correndo)
                {
                    e.bot.aggression = cacando ? 1f : 0f;"""
MISSAO_BOT_NEW = """                if (!e.correndo && e.chuva == 0)                      // chuva etapa 4: na chuva o Rival não relança
                {
                    e.bot.aggression = cacando ? 1f : 0f;"""

MISSAO_DIGO_OLD = """            if (digoRival != null && DigoEmpina())"""
MISSAO_DIGO_NEW = """            if (digoRival != null && DigoEmpina() && digoChuva == 0)"""

MISSAO_METODOS_OLD = """        /// <summary>Toda fala do Digo fica guardada: chegando perto dele, "E falar com o Digo" repete a última instrução.</summary>"""
MISSAO_METODOS_NEW = """        // ------------------------------------------------------------ chuva (etapa 4, 19/10/2026)
        int digoChuva; Vector3 digoChuvaVolta; static readonly ControlesPipa controlesParados = new ControlesPipa();

        /// <summary>
        /// Chuva etapa 4: com chuva (fora de missão e de cena — GTA4.ChuvaPopulacao), cada empinador recolhe a pipa no seu tempo
        /// (1–21 s), vai andando para a vaga de abrigo mais perto (marquise/toldo até 60 m, AbrigosChuva) e fica lá olhando a rua;
        /// sem vaga, fica parado e some quando sai da vista. Secou: quem sumiu volta ao posto FORA DA VISTA; quem se abrigou volta
        /// andando; os dois soltam a pipa de novo (o Rival relança sozinho). O Digo fora de missão recolhe e se abriga, nunca some.
        /// </summary>
        void ChuvaEmpinadores(float dt)
        {
            bool recolher = GTA4.ChuvaPopulacao.EmpinadoresRecolhem, seco = GTA4.ChuvaPopulacao.Seco;
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                switch (e.chuva)
                {
                    case 0:
                        if (!recolher || e.correndo || e.pegandoDur > 0f) { e.chuvaEspera = 0f; break; }
                        if (e.chuvaEspera <= 0f) e.chuvaEspera = Time.time + 1f + GTA4.ChuvaPopulacao.Sorteio(e.go.GetInstanceID(), 31) * 20f;
                        if (Time.time < e.chuvaEspera) break;
                        e.chuva = 1;
                        e.bot.controls.pull = false; e.bot.controls.release = false; e.bot.controls.baixar = false; e.bot.controls.steer = 0f;
                        if (e.kite.Active) e.kite.Recolher();
                        break;
                    case 1:                                              // a linha vem enrolando (kite.Update no laço) até a pipa chegar na mão
                        if (seco) { e.chuva = 0; e.chuvaEspera = 0f; break; }   // parou antes: o Rival segue (ou relança)
                        if (e.kite.state == EstadoPipa.Perdida && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Pegar();
                        if (e.kite.Active && Time.time > e.chuvaEspera + 30f && GTA4.VistaCamera.Escondido(e.kite.position, 25f)) e.kite.Guardar();
                        if (e.kite.Active || e.kite.state == EstadoPipa.Cortada) break;
                        e.movel.travaAnim = false; e.movel.animParado = "idle_peso";
                        Vector3 ab = default, olhar = default;
                        e.chuvaAbrigo = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh
                                        && GTA4.AbrigosChuva.Reservar(e, e.go.transform.position, 60f, out ab, out olhar);
                        if (e.chuvaAbrigo)
                        {
                            var ee = e; var ol = olhar;
                            e.movel.Ir(ab, 2.6f, () => ee.movel.OlharPara(ol));
                        }
                        else e.p.Tocar("idle_peso", 0.3f);
                        e.chuva = 2;
                        break;
                    case 2:
                        if (seco)
                        {
                            GTA4.AbrigosChuva.Liberar(e);
                            if (e.chuvaAbrigo && e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh)
                            {
                                var ee = e; e.chuva = 4;
                                e.movel.Ir(e.posto, 2.2f, () => RetomarEmpinador(ee));
                            }
                            else RetomarEmpinador(e);
                        }
                        else if (!e.chuvaAbrigo && GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }
                        break;
                    case 3:
                        if (seco && GTA4.VistaCamera.Escondido(e.posto, 25f))
                        {
                            e.go.SetActive(true);
                            if (e.movel.agente != null && e.movel.agente.enabled) { e.movel.agente.Warp(e.posto); e.movel.Parar(); }
                            else e.go.transform.position = e.posto;
                            RetomarEmpinador(e);
                        }
                        break;
                    case 4:                                              // voltando ao posto (RetomarEmpinador ao chegar)
                        if (!e.movel.Andando) RetomarEmpinador(e);
                        break;
                }
            }
            // o Digo (só na exploração livre; nas fases da missão a chuva nem cai)
            if (digoKite == null || digoRival == null || digo == null || fase != Fase.Livre) { digoChuva = 0; return; }
            bool agenteOk = digo.agente != null && digo.agente.enabled && digo.agente.isOnNavMesh;
            switch (digoChuva)
            {
                case 0:
                    if (!recolher) break;
                    if (digoKite.Active) digoKite.Recolher();
                    digoChuva = 1; break;
                case 1:
                    if (digoKite.Active) { digoKite.Update(dt, digoRival.hand, controlesParados); break; }
                    if (seco) { digoChuva = 0; digoRival.AoCortar(false); break; }
                    digoChuvaVolta = digo.transform.position; digo.travaAnim = false;
                    if (agenteOk && GTA4.AbrigosChuva.Reservar(digo, digo.transform.position, 60f, out var abD, out var olD)) digo.Ir(abD, 2.6f, () => digo.OlharPara(olD));
                    else if (digoP != null) digoP.Tocar("idle_peso", 0.3f);
                    digoChuva = 2; break;
                case 2:
                    if (!seco) break;
                    GTA4.AbrigosChuva.Liberar(digo);
                    if (agenteOk && (digo.transform.position - digoChuvaVolta).sqrMagnitude > 1f) { digoChuva = 3; digo.Ir(digoChuvaVolta, 2f, () => { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }); }
                    else { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }
                    break;
                case 3:
                    if (!digo.Andando) { digo.travaAnim = true; digoChuva = 0; digoRival.AoCortar(false); }
                    break;
            }
        }

        void RetomarEmpinador(Empinador e)
        {
            e.movel.animParado = "pipa_parado"; e.movel.travaAnim = true;
            e.chuva = 0; e.chuvaEspera = 0f; e.chuvaAbrigo = false;
            e.bot.AoCortar(false);                                       // relança na hora (o Rival vê a pipa guardada)
        }

        /// <summary>Toda fala do Digo fica guardada: chegando perto dele, "E falar com o Digo" repete a última instrução.</summary>"""

EDICOES = {
    "Scripts/Trafego/TrafegoCidade.cs": [
        ("        public static TrafegoCidade Instancia;\n",
         "        public static TrafegoCidade Instancia;\n"
         "        /// <summary>Chuva etapa 4 (ChuvaTransito): limite de velocidade dos trechos × isto (1 seco, ~0,82 na tempestade) e folga ao\n"
         "        /// carro da frente (3 m + 1,2 s × v) × isto (1 seco, ~1,6 na tempestade).</summary>\n"
         "        public static float FatorVelocidadeClima = 1f, FatorDistanciaClima = 1f;\n"),
        ("float VmaxDe(TrafegoCidade.Trecho t) => t.conexao ? t.vmax * fCurva : t.vmax;",
         "float VmaxDe(TrafegoCidade.Trecho t) => (t.conexao ? t.vmax * fCurva : t.vmax) * TrafegoCidade.FatorVelocidadeClima;   // chuva etapa 4"),
        ("- (3f + 1.2f * v) - (o.Travado ? 4f : 0f);",
         "- (3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima - (o.Travado ? 4f : 0f);"),
        ("- (mesmoSentido ? 3f + 1.2f * v : 2f) -",
         "- (mesmoSentido ? (3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima : 2f) -"),
    ],
    "Scripts/GTA4/Populacao/DiretorPopulacao.cs": [
        ("fPed[i] = Mathf.Clamp01(l.pedestres / pp);",
         "fPed[i] = Mathf.Clamp01(l.pedestres / pp) * ChuvaPopulacao.FatorRua;   // chuva etapa 4: menos gente na rua (recolhida fora da vista)"),
    ],
    "Scripts/Demo/Missao.cs": [
        (MISSAO_CAMPOS_OLD, MISSAO_CAMPOS_NEW),
        (MISSAO_PASSO_OLD, MISSAO_PASSO_NEW),
        (MISSAO_BOT_OLD, MISSAO_BOT_NEW),
        (MISSAO_DIGO_OLD, MISSAO_DIGO_NEW),
        (MISSAO_METODOS_OLD, MISSAO_METODOS_NEW),
    ],
}


def aplicar(texto, edicoes, nome):
    """Devolve (texto novo, relatório). Erro se uma âncora não existe ou aparece mais de uma vez."""
    rel = []
    for velho, novo in edicoes:
        if novo in texto and velho not in texto.replace(novo, ""):
            rel.append("já aplicada: " + velho.strip().splitlines()[0][:70]); continue
        n = texto.count(velho)
        if n != 1:
            raise RuntimeError(f"{nome}: âncora encontrada {n}× (precisa 1): {velho.strip().splitlines()[0][:90]}")
        texto = texto.replace(velho, novo); rel.append("aplicada: " + velho.strip().splitlines()[0][:70])
    return texto, rel

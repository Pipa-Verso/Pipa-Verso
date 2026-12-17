# -*- coding: utf-8 -*-
# T14 bloco 4 — Missao.cs (empinadores) e RecolherNoite.cs. A máquina de estados dos empinadores era da chuva e passou a servir
# também à noite (t15). Sem chuva: recolher = noite e seco = !noite. Conta dos ramos:
#   caso 1: só passa do "if (seco) volta" com noite = true  => o ramo do abrigo da chuva (AbrigosChuva.Reservar) nunca roda: sai;
#           o ramo "noite && !recolherChuva" vira o único caminho (vai para a porta de casa).
#   caso 2: else-if "(!chuvaAbrigo || noite) && escondido": no else, seco = false => noite = true => a condição vira só "escondido".
#   AbrigosChuva.Liberar sai (não há mais reserva).
# Os campos chuva/chuvaEspera/chuvaAbrigo viram etapaCasa/esperaCasa/indoPraCasa (RENOMEAR conta as ocorrências exatas).
# ChuvaPopulacao.Sorteio (hash estável por objeto, sem Random) passa para RecolherNoite.Sorteio — mesma conta, mesmos números.

MI = S + "Demo/Missao.cs"
T(MI, """    /// soltos pelas ruas), cortes entre ela, quem corre atrás da pipa cortada, chuva, e a pergunta do Digo no fim do Prólogo.""",
"""    /// soltos pelas ruas), cortes entre ela, quem corre atrás da pipa cortada, a volta para casa à noite, e a pergunta do Digo no fim do Prólogo.""")
T(MI, """            /// <summary>Chuva etapa 4: 0 empinando, 1 recolhendo a pipa, 2 no abrigo (ou parado esperando sair da vista),
            /// 3 sumido (fora da vista), 4 voltando ao posto.</summary>
            public int chuva; public float chuvaEspera; public bool chuvaAbrigo;""",
"""            /// <summary>Volta para casa à noite (RecolherNoite): 0 empinando, 1 recolhendo a pipa, 2 indo para a porta de casa (ou parado
            /// esperando sair da vista), 3 sumido (fora da vista), 4 voltando ao posto. indoPraCasa = andando até a porta.</summary>
            public int etapaCasa; public float esperaCasa; public bool indoPraCasa;""")
T(MI, """            ChuvaEmpinadores(dt);                                    // chuva etapa 4""",
"""            RecolherEmpinadores(dt);                                 // t15: à noite a molecada vai para casa""")
T(MI, """                    if (!e.correndo && e.chuva == 0)                      // chuva etapa 4: na chuva o Rival não relança""",
"""                    if (!e.correndo && e.chuva == 0)                      // indo para casa o Rival não relança""")
T(MI, """                    // 20/10/2026: sem o Rival neste passo (recolhendo na chuva), a linha continua presa ao punho/manivela de agora,""",
"""                    // 20/10/2026: sem o Rival neste passo (recolhendo para ir para casa), a linha continua presa ao punho/manivela de agora,""")
T(MI, """        // ------------------------------------------------------------ chuva (etapa 4, 19/10/2026)
        // (19/10/2026: o Digo não empina mais fora de missão — o trecho dele na chuva saiu com a missão da demo)

        /// <summary>
        /// Chuva etapa 4: com chuva (fora de missão e de cena — GTA4.ChuvaPopulacao), cada empinador recolhe a pipa no seu tempo
        /// (1–21 s), vai andando para a vaga de abrigo mais perto (marquise/toldo até 60 m, AbrigosChuva) e fica lá olhando a rua;
        /// sem vaga, fica parado e some quando sai da vista. Secou: quem sumiu volta ao posto FORA DA VISTA; quem se abrigou volta
        /// andando; os dois soltam a pipa de novo (o Rival relança sozinho).
        /// </summary>
        void ChuvaEmpinadores(float dt)
        {
            bool recolherChuva = GTA4.ChuvaPopulacao.EmpinadoresRecolhem, secoChuva = GTA4.ChuvaPopulacao.Seco;
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                // 12/11/2026 (t15, Eduardo: "ficou de noite, essa galera tem que ir pra casa, ficar um ou dois só"): à noite a mesma
                // saída da chuva, mas para casa — RecolherNoite diz quem vai (1–2 ficam por lugar) pela hora do jogo
                bool noite = RecolherNoite.VaiParaCasa(e.go, e.posto, e.grupo);
                bool recolher = recolherChuva || noite, seco = secoChuva && !noite;
                switch (e.chuva)
                {
                    case 0:
                        if (!recolher || e.correndo || e.pegandoDur > 0f) { e.chuvaEspera = 0f; break; }
                        if (e.chuvaEspera <= 0f) e.chuvaEspera = Time.time + 1f + GTA4.ChuvaPopulacao.Sorteio(e.go.GetInstanceID(), 31) * 20f;""",
"""        // ------------------------------------------------------------ volta para casa à noite (t15, 12/11/2026)
        // (26/11/2026, T14: a chuva saiu do jogo — esta máquina era da chuva e ficou só a saída da noite)

        /// <summary>
        /// 12/11/2026 (t15, Eduardo: "ficou de noite, essa galera tem que ir pra casa, ficar um ou dois só"): RecolherNoite diz
        /// quem vai (1–2 ficam por lugar) pela hora do jogo. Quem vai recolhe a pipa no seu tempo (1–21 s), anda até a porta de
        /// casa e entra; sem caminho, fica parado e some quando sai da vista. De manhã: quem sumiu volta ao posto FORA DA VISTA;
        /// quem ainda andava volta andando; os dois soltam a pipa de novo (o Rival relança sozinho).
        /// </summary>
        void RecolherEmpinadores(float dt)
        {
            foreach (var e in praca_)
            {
                if (e.go == null) continue;
                bool noite = RecolherNoite.VaiParaCasa(e.go, e.posto, e.grupo);
                bool recolher = noite, seco = !noite;
                switch (e.chuva)
                {
                    case 0:
                        if (!recolher || e.correndo || e.pegandoDur > 0f) { e.chuvaEspera = 0f; break; }
                        if (e.chuvaEspera <= 0f) e.chuvaEspera = Time.time + 1f + RecolherNoite.Sorteio(e.go.GetInstanceID(), 31) * 20f;""")
T(MI, """                        e.movel.travaAnim = false; e.movel.animParado = "idle_peso";
                        Vector3 ab = default, olhar = default;
                        if (noite && !recolherChuva)                     // t15: vai andando até a porta de casa e entra
                        {
                            e.chuvaAbrigo = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh && RecolherNoite.Porta(e.go.transform.position, out ab);
                            if (e.chuvaAbrigo) { var ec = e; e.movel.Ir(ab, RecolherNoite.VelocidadeAndar, () => { ec.go.SetActive(false); ec.chuva = 3; }); }
                            else e.p.Tocar("idle_peso", 0.3f);
                            e.chuva = 2;
                            break;
                        }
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
                            if (e.chuvaAbrigo""",
"""                        e.movel.travaAnim = false; e.movel.animParado = "idle_peso";
                        Vector3 porta = default;                         // t15: vai andando até a porta de casa e entra
                        e.chuvaAbrigo = e.movel.agente != null && e.movel.agente.enabled && e.movel.agente.isOnNavMesh && RecolherNoite.Porta(e.go.transform.position, out porta);
                        if (e.chuvaAbrigo) { var ec = e; e.movel.Ir(porta, RecolherNoite.VelocidadeAndar, () => { ec.go.SetActive(false); ec.chuva = 3; }); }
                        else e.p.Tocar("idle_peso", 0.3f);
                        e.chuva = 2;
                        break;
                    case 2:
                        if (seco)
                        {
                            if (e.chuvaAbrigo""")
T(MI, """                        else if ((!e.chuvaAbrigo || noite) && GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }""",
"""                        else if (GTA4.VistaCamera.Escondido(e.go.transform.position, 25f)) { e.go.SetActive(false); e.chuva = 3; }""")
T(MI, """        /// Quem caça, é a vítima, corre atrás de pipa, está na chuva ou pegando a pipa não passeia.""",
"""        /// Quem caça, é a vítima, corre atrás de pipa, está indo para casa ou pegando a pipa não passeia.""")
T(MI, """                    // parou de poder (corte, pipa caiu...): para; quem assume (CorrerAtras, chuva) dá o próximo Ir""",
"""                    // parou de poder (corte, pipa caiu...): para; quem assume (CorrerAtras, ida para casa) dá o próximo Ir""")
RENOMEAR += [
    # contagens DEPOIS das trocas acima (13/7/7 no original; o ramo do abrigo que saiu levava 1 .chuva, 0 .chuvaEspera, 3 .chuvaAbrigo)
    (MI, r"\.chuva\b", ".etapaCasa", 12),
    (MI, r"\.chuvaEspera\b", ".esperaCasa", 7),
    (MI, r"\.chuvaAbrigo\b", ".indoPraCasa", 4),
]

RN = S + "Mundo/RecolherNoite.cs"
T(RN, """    ///  • a molecada recolhe a pipa e vai andando até uma porta de casa (Missao.ChuvaEmpinadores chama <see cref="VaiParaCasa"/>);""",
"""    ///  • a molecada recolhe a pipa e vai andando até uma porta de casa (Missao.RecolherEmpinadores chama <see cref="VaiParaCasa"/>);""")
T(RN, """        // 12/11/2026 rodada 2 (t15, Fase B: fração 0,00 das 23h às 5h): era GTA4.ChuvaPopulacao.Bloqueado, que inclui""",
"""        // 12/11/2026 rodada 2 (t15, Fase B: fração 0,00 das 23h às 5h): era o Bloqueado da chuva (saiu em 26/11, T14), que inclui""")
T(RN, """        /// <summary>Missao.ChuvaEmpinadores, a cada passo: esta criança deve recolher a pipa e ir para casa agora?</summary>""",
"""        /// <summary>Número estável 0–1 por objeto (quem sai primeiro, quanto espera…) — sem Random, sem piscar.
        /// (Era ChuvaPopulacao.Sorteio; 26/11/2026, T14: a chuva saiu e a conta veio para cá, igual.)</summary>
        public static float Sorteio(int id, int sal)
        {
            unchecked
            {
                uint h = (uint)id * 2654435761u ^ (uint)sal * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>Missao.RecolherEmpinadores, a cada passo: esta criança deve recolher a pipa e ir para casa agora?</summary>""")
T(RN, """                p = new Pessoa { go = go, casa = posto, grupo = grupo, sorteio = GTA4.ChuvaPopulacao.Sorteio(go.GetInstanceID(), 1511) };""",
"""                p = new Pessoa { go = go, casa = posto, grupo = grupo, sorteio = Sorteio(go.GetInstanceID(), 1511) };""")
T(RN, """                var p = new Pessoa { go = m.gameObject, m = m, casa = m.BasePos, yawCasa = m.Guinada, sorteio = GTA4.ChuvaPopulacao.Sorteio(m.GetInstanceID(), 1511) };""",
"""                var p = new Pessoa { go = m.gameObject, m = m, casa = m.BasePos, yawCasa = m.Guinada, sorteio = Sorteio(m.GetInstanceID(), 1511) };""")

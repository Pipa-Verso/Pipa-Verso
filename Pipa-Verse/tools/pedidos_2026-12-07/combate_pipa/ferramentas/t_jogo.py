TROCAS = [
# fixed step: hand the pulls to the kite
("""            controles.steer = Mathf.Clamp(a.steer + maoLinha, -1f, 1f);
""","""            controles.steer = Mathf.Clamp(a.steer + maoLinha, -1f, 1f);
            // 07/12/2026 (combate de pipa, item 3.2): puxões do Espaço contados no Update vão para o passo da pipa
            controles.puxoes += puxoesEspaco; puxoesEspaco = 0;
            controles.maosNaLinha = espacoPipa != null && espacoPipa.CarretelNoChao;
            pipa.frequenciaPuxoes = espacoPipa != null ? espacoPipa.Frequencia : 0f;
"""),
# F no longer reels; Space does
("""                else if (pipa.Active) { pipa.Recolher(); recolhendoPeloF = true; }
            }
            // 30/10/2026 (Eduardo: "quando apertarmos F a linha só deve ser recolhida se ficar apertado F, se soltar a linha para até
            // onde ela foi recolhida"): soltou o F, a pipa para de vir e volta a voar com a linha do tamanho em que parou
            if (recolhendoPeloF && pipa.state == EstadoPipa.Recolhendo && !a.kiteHeld && !(RecolherSegurandoTeste ?? false)) pipa.PararRecolher();
            if (pipa.state != EstadoPipa.Recolhendo) recolhendoPeloF = false;
""","""                // 07/12/2026 (reformulação do combate, item 3.1): recolher saiu do F e foi para o Espaço segurado (EspacoDaPipa)
            }
            EspacoDaPipa(a, fBike);
"""),
("""        bool recolhendoPeloF;
        /// <summary>Gancho de teste: true = o F está "segurado" (o teste não aperta tecla); nulo = vale o teclado.</summary>
        public static bool? RecolherSegurandoTeste;""","""        bool recolhendoPeloEspaco;
        /// <summary>Gancho de teste: true = o Espaço está "segurado" (o teste não aperta tecla); nulo = vale o teclado.
        /// 07/12/2026: era o F segurado; o recolher passou para o Espaço.</summary>
        public static bool? RecolherSegurandoTeste;
        /// <summary>Gancho de teste: true = um toque de Espaço neste quadro (descida). O teste liga; o jogo zera depois de ler.</summary>
        public static bool ToqueEspacoTeste;
        /// <summary>07/12/2026: máquina do Espaço com a pipa no ar (segurar = recolher; toques = puxada de combate).</summary>
        ControleEspacoPipa espacoPipa;
        int puxoesEspaco;
        /// <summary>Estado do Espaço da pipa (sondas de teste e HUD de depuração).</summary>
        public ControleEspacoPipa EspacoPipa => espacoPipa;

        /// <summary>
        /// 07/12/2026 (reformulação do combate, itens 3.1–3.4): o Espaço com a pipa no ar. Segurado = recolhe (enrola primeiro a linha
        /// solta do chão, depois a pipa vem) e soltou = para onde chegou; toques rápidos = puxada de combate (carretel no chão, as duas
        /// mãos puxando, cada toque um puxão). Fora do voo, na bike ou no skate o Espaço continua com as funções de sempre (o
        /// Entrada só preenche estas teclas com a pipa no ar). A pipa entrou em outro estado (cortada, enroscada, guardada): reinicia.
        /// </summary>
        void EspacoDaPipa(Entrada.Acoes a, bool fBike)
        {
            var aj = AjustesCorteLinha.Atual;
            if (espacoPipa == null) espacoPipa = new ControleEspacoPipa(aj != null ? aj.ParametrosEspaco() : ControleEspacoPipa.Parametros.Padrao);
            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));
            bool desceu = a.espacoDesceu || ToqueEspacoTeste; ToqueEspacoTeste = false;
            bool segurado = RecolherSegurandoTeste ?? a.espacoSegurado;
            if (!noAr)
            {
                if (espacoPipa.Estado != ControleEspacoPipa.Modo.Livre) espacoPipa.Reiniciar();
                if (recolhendoPeloEspaco && pipa.state == EstadoPipa.Recolhendo) pipa.PararRecolher();
                recolhendoPeloEspaco = false; puxoesEspaco = 0;
                if (carretelJogador != null) carretelJogador.noChao = false;
                return;
            }
            espacoPipa.Atualizar(Time.deltaTime, desceu, segurado);
            if (espacoPipa.PuxaoAgora) puxoesEspaco++;
            if (espacoPipa.Recolher && pipa.state == EstadoPipa.Voando) { pipa.Recolher(); recolhendoPeloEspaco = true; }
            else if (!espacoPipa.Recolher && recolhendoPeloEspaco && pipa.state == EstadoPipa.Recolhendo) { pipa.PararRecolher(); recolhendoPeloEspaco = false; }
            if (pipa.state != EstadoPipa.Recolhendo) recolhendoPeloEspaco = false;
            if (carretelJogador != null) carretelJogador.noChao = espacoPipa.CarretelNoChao;
        }"""),
# pose: combat pull hands and pick-up
("""            // 06/12 (item 2b): recolhendo = a pose de girar aprovada (era pose_i14_recolher, mão sobre mão com o carretel a 3°)
            if (clipe == null && noChao && est == EstadoPipa.Recolhendo) clipe = CarretelNaMao.ClipeGirar;""","""            // 07/12/2026 (combate de pipa): puxada = as duas mãos na linha (pose_reu_puxar aprovada, meio laço por puxão); pegar o
            // carretel do chão = trecho final da emenda aprovada (quadros 88→120, o carretel sobe do chão para a mão)
            bool posePuxada = false;
            if (clipe == null && noChao && espacoPipa != null && est == EstadoPipa.Voando && empinando)
            {
                var m = espacoPipa.Estado;
                if ((m == ControleEspacoPipa.Modo.Puxada || m == ControleEspacoPipa.Modo.SegurandoLinha) && PoseCalculadaGenies.Quadros(CLIPE_PUXAR) > 1)
                {
                    if (poseAnt != CLIPE_PUXAR) { fasePuxar = 0f; alvoPuxar = 0f; }
                    if (espacoPipa.PuxaoAgora) alvoPuxar += 0.5f;
                    var ajc = AjustesCorteLinha.Atual;
                    float vel = (ajc != null ? ajc.puxaoPoseVelMax : 2.5f) * QPS_PUXAR / Mathf.Max(1f, PoseCalculadaGenies.Quadros(CLIPE_PUXAR) - 1);
                    fasePuxar = Mathf.MoveTowards(fasePuxar, alvoPuxar, vel * dt);
                    clipe = CLIPE_PUXAR; q = Mathf.Repeat(fasePuxar, 1f) * (PoseCalculadaGenies.Quadros(CLIPE_PUXAR) - 1); posePuxada = true;
                }
                else if (m == ControleEspacoPipa.Modo.PegandoCarretel && PoseCalculadaGenies.Quadros(CarretelNaMao.ClipeEmenda) > 120)
                {
                    float tp = Mathf.Max(0.05f, espacoPipa.P.tPegarCarretel);
                    clipe = CarretelNaMao.ClipeEmenda; q = Mathf.Lerp(PEGAR_Q0, PEGAR_Q1, Mathf.Clamp01(espacoPipa.TempoNoEstado / tp)); posePuxada = true;
                }
            }
            // 06/12 (item 2b): recolhendo = a pose de girar aprovada (era pose_i14_recolher, mão sobre mão com o carretel a 3°)
            if (clipe == null && noChao && est == EstadoPipa.Recolhendo) clipe = CarretelNaMao.ClipeGirar;"""),
("""            if (clipe != null && clipe != maoUnica)
            {
                if (PoseCalculadaGenies.Quadros(clipe) < 2) clipe = null;""","""            if (clipe != null && clipe != maoUnica && !posePuxada)
            {
                if (PoseCalculadaGenies.Quadros(clipe) < 2) clipe = null;"""),
("""        string trocaDe; float trocaDeQ, entradaT;
""","""        string trocaDe; float trocaDeQ, entradaT;
        // 07/12/2026 (combate de pipa): pose das duas mãos puxando (aprovada no réu: 30 quadros a 30 q/s = 2 puxadas) e o trecho de pegar
        // o carretel do chão da emenda aprovada (24 q/s, carretel a 8 cm no q88, na mão no q120)
        const string CLIPE_PUXAR = "pose_reu_puxar"; const float QPS_PUXAR = 30f, PEGAR_Q0 = 88f, PEGAR_Q1 = 120f;
        float fasePuxar, alvoPuxar;
"""),
]

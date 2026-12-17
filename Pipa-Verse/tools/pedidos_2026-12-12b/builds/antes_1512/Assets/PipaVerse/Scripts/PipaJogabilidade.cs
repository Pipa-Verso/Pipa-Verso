using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04, jogabilidade nova da pipa do jogador — PDF "PipaVerse-Analise-e-Prompt-Jogabilidade"): o que muda no voo e no
    /// desenho da pipa quando <see cref="voo"/> está preenchido (só a pipa do jogador; as dos NPCs ficam exatamente como eram).
    /// <list type="bullet">
    /// <item>Curva com entrada, meio e recuperação: o giro do bico não salta para o pedido, cresce em <c>entradaCurva</c> s e morre em
    /// <c>recuperacaoCurva</c> s (inércia de giro).</item>
    /// <item>Puxada (clique esquerdo) com entrada e tranco: a força cresce em <c>entradaPuxada</c> s passando um pouco do normal no meio
    /// (a "dibicada") e assenta.</item>
    /// <item>A pipa inclina de lado nas curvas (giro do bico medido) e empina na puxada — só no desenho; a física é a mesma.</item>
    /// <item>Linha: barriga pela conta da linha de verdade — folga (comprimento a mais que a corda: h = √(3·s·folga/8), parábola de
    /// mesmo comprimento) e peso sob tensão (h = w·s²/8T) —, perpendicular à corda, empurrada pelo vento, suavizada (sem tremer).
    /// É a MESMA lista de pontos que o corte usa (<see cref="PontoNaLinha"/>/<see cref="PontosLinha"/>): desenhada = colisão.</item>
    /// </list>
    /// </summary>
    public partial class Pipa
    {
        /// <summary>Ajustes da jogabilidade nova (nulo = pipa de NPC, comportamento antigo).</summary>
        public AjustesPipaJogador voo;

        float giroBicoSuave, puxadaRampa, inclinacaoVista, empinoVista, headingVisAnt = float.NaN;
        float barrigaVista = -1f;
        Vector3 barrigaDirVista;

        /// <summary>Giro do bico agora (rad/s) com a inércia da curva (sem <see cref="voo"/> = o pedido, como sempre).</summary>
        float GiroComInercia(float pedido, float dt)
        {
            if (voo == null) return pedido;
            // crescendo ou invertendo = entrada; voltando para zero = recuperação
            bool entra = Mathf.Abs(pedido) >= Mathf.Abs(giroBicoSuave) || pedido * giroBicoSuave < 0f;
            float tau = Mathf.Max(0.01f, entra ? voo.entradaCurva : voo.recuperacaoCurva);
            giroBicoSuave += (pedido - giroBicoSuave) * (1f - Mathf.Exp(-dt / tau));
            return giroBicoSuave;
        }

        /// <summary>
        /// Linha frouxa responde menos (sem tensão a mão não conduz o bico): 1 esticada … <c>respostaFrouxa</c> frouxa. Sem
        /// <see cref="voo"/> = 1 (NPC como sempre).
        /// </summary>
        float RespostaPelaTensao(float tautAgora) => voo == null ? 1f : Mathf.Lerp(Mathf.Clamp01(voo.respostaFrouxa), 1f, Mathf.Clamp01(tautAgora));

        /// <summary>Fator (0..~1,2) da força da puxada: cresce em <c>entradaPuxada</c> s com o tranco no meio (sem <see cref="voo"/> = 1).</summary>
        float FatorPuxada(bool baixando, float dt)
        {
            if (voo == null) return 1f;
            float tau = Mathf.Max(0.01f, baixando ? voo.entradaPuxada : voo.entradaPuxada * 0.6f);
            puxadaRampa += ((baixando ? 1f : 0f) - puxadaRampa) * (1f - Mathf.Exp(-dt / tau));
            return puxadaRampa + voo.trancoPuxada * 4f * puxadaRampa * (1f - puxadaRampa) * (baixando ? 1f : 0f);
        }

        /// <summary>Inclinação de lado (giro do bico) e empino (puxada) por cima da rotação do corpo da pipa. Só desenho.</summary>
        Quaternion InclinarVisual(Quaternion rot, float dt)
        {
            if (voo == null || dt <= 0f) return rot;
            float giro = float.IsNaN(headingVisAnt) ? 0f : Tri.Wrap(heading - headingVisAnt) / dt;
            headingVisAnt = heading;
            if (state != EstadoPipa.Voando) giro = 0f;
            float k = 1f - Mathf.Exp(-Mathf.Max(0.1f, voo.respostaInclinacao) * dt);
            float alvo = Mathf.Clamp(giro * voo.inclinacaoPorGiro, -voo.inclinacaoMax, voo.inclinacaoMax);
            inclinacaoVista += (alvo - inclinacaoVista) * k;
            empinoVista += (puxadaRampa * voo.empinarNaPuxada - empinoVista) * k;
            var lado = rot * Vector3.right;
            return Quaternion.AngleAxis(inclinacaoVista, nose) * Quaternion.AngleAxis(-empinoVista, lado) * rot;
        }

        /// <summary>
        /// Linha da mão até a pipa pela conta (só com <see cref="voo"/>): barriga h perpendicular à corda (gravidade + vento), curva mais
        /// perto da pipa quando há folga, h suavizado. Preenche <see cref="linePts"/> (a mesma que o corte usa).
        /// </summary>
        void LinhaCalculada(float dt)
        {
            if (voo.linhaSimulada) { LinhaSimulada(dt); return; }
            LinhaParabola(dt);
        }

        // ------------------------------------------------ 03/12/2026: linha simulada (corda); 04/12/2026: corda pela conta
        // 04/12/2026 (Eduardo: "a linha não tá maleável, parece uma vareta"; conferência da corda de 03/12 por análise e por uma porta
        // fiel do passo em Python, fora do Unity): a corda de 03/12 tinha quatro erros de conta, corrigidos aqui.
        //  1) Elástica: 18 voltas de Gauss-Seidel numa corrente de 32 trechos tiram por volta só ~1% do erro do modo mais baixo (raio
        //     espectral cos²(π/33) ≈ 0,991; 0,991¹⁸ ≈ 0,85): a linha esticava 0,8–1,6% sob o próprio peso e a barriga saía 2–2,7× a
        //     pedida (s = 30 m, folga 0,26%: 2,51 m em vez de 0,94 m). Agora a restrição é resolvida EXATA por Newton com o sistema
        //     tridiagonal A·λ = −C (A = J·M⁻¹·Jᵀ, algoritmo de Thomas, O(32)): 3 voltas por passo, comprimento = alvo a 0,1 mm.
        //  2) A folga não via a tensão (fração fixa da distância). Agora vem da catenária da linha com a tensão da pipa: flecha
        //     h = q·s²/(8T), comprimento a mais = 8h²/(3s) = q²·s³/(24·T²), q = carga perpendicular por metro (peso + arrasto do vento
        //     na linha, 0,5·ρ·Cd·d·v⊥²), ou a linha solta (lineLength − s) se for maior [3ª revisão 04/12: só a catenária, teto lineLength − s — ver C abaixo]; folgaMin/folgaMax são os limites.
        //  3) Forças inventadas (gravidade 4,5 m/s², arrasto linear 2,2/s): agora gravidade 9,81 e o arrasto quadrático do fio de
        //     verdade: a = 0,5·ρ·Cd·d·|v⊥|·v⊥/μ, μ = peso/g (0,8 mm, Cd 1,2, 7 mN/m: vento 7 m/s ⇒ 40 m/s² contra 9,81 de peso — a
        //     linha se curva para o lado do vento, como a de verdade).
        //  4) Explosões: nada recomeçava a corda quando outro desenho (engate, sobra, chão da caída) escrevia linePts, e o limite de
        //     "teleporte" (10 m / 20 m num passo) deixava a ponta pular 9 m = 540 m/s. Agora: ponto mexido por fora = aceito sem
        //     velocidade (encostou); mexido > 0,5 m, ou mão > 1,5 m / pipa > 3 m num passo = recomeça parada na forma de equilíbrio.
        //  E a linha a mais não "infla": o comprimento da corda só cresce até onde a linha já caiu pelo peso/vento (dar linha = a linha
        //  CAI na velocidade da conta); diminui em suavizarBarriga (1/s).
        // [04/12/2026, ep. 6: folgaMinLinha 0,6% → 0,3%, ver AjustesPipaJogador] Contas com folgaMinLinha = 0,6% (o valor do AjustesPipaJogador; porta fiel, vento 7 m/s, pipa a 45°, q⊥ = 19,4 mN/m,
        // a⊥ = 27 m/s²): parada, h = √(3·s·0,006·s/8) = 4,74% de s ⇒ s = 30 m: 1,42 m (simulado 1,43); s = 80 m: 3,79 m (3,80);
        // folga 18%: 8,0 m e 21,4 m (catenária, pouco acima da parábola 7,8/20,8). Com 0,6% a folga pela tensão (q²s³/24T²) só passa
        // do mínimo com a tensão baixa: T < q·s/√(24·0,006) = q·s/0,379 ⇒ 1,5 N em 30 m, 4,1 N em 80 m (a pipa do jogo puxa 10–20 N:
        // no voo esticado vale o mínimo; dando linha / frouxa vale a conta). Onda: a corda tem a tensão que a barriga dá,
        // T = q·s²/(8h) = 1,5 N (30 m) e 4,1 N (80 m) ⇒ c = √(T/μ) = 46 e 76 m/s, f₁ = c/2s = 0,77 e 0,47 Hz. Pipa 1 m de lado em
        // 0,1 s: o meio sai 0,5 m e volta balançando. Rajada lateral ±20%: o plano da barriga gira ±12° (meio ±0,3 m em 30 m, ±0,8 m em
        // 80 m). Dar linha (0,6% → 18% em 80 m): h 3,8 → 5,7 → 9,2 → 16,4 → 21,8 m em 0,5/1/2/4 s (cai, não salta); esticar de novo
        // assenta em ~1 s. ESTABILIDADE (revisão 04/12): arrasto explícito estável com k·h ≤ 1 (k = 0,82/m·|v⊥| ≈ 5,8/s a 7 m/s), e
        // o passo também respeita |vento|·h ≤ 0,25·trecho (um ponto não anda mais que 1/4 do trecho por subpasso; com 1/60 s e
        // trecho ~1 m a corda tremia): h = mín(1/120, 0,25·trecho/vRef), vRef = máx(1, |vento|, |v|) ⇒ 2 a 8 subpassos por passo
        // de 1/60 s. Custo: 31 amostras de vento + 3 sistemas 32×32 tridiagonais por subpasso, só a pipa do jogador.
        //
        // 04/12/2026 (3ª revisão — vídeo em 1ª pessoa: "raio" de segmentos retos ao girar a câmera, "Z", linha caindo reta e dobrando
        // em ângulo reto com um "U" abaixo da mão). Porta fiel em Python, mesma cena (pipa a 33 m, vento 7 m/s, câmera girando 7–14
        // rad/s, 24 fps), três causas medidas e corrigidas:
        //  A) A mão só anda UMA vez por quadro (a pinça vem do LateUpdate do CarretelNaMao), mas a corda roda em passos fixos de 1/60 s:
        //     a 24 fps o ponto 0 andava tudo no 1º passo do quadro (2,5× a velocidade real) e parava nos outros 1–2. Cada quadro soltava
        //     um par de quinas que corre pela linha a c = √(T/μ) ≈ 48 m/s; espaçadas c/24 ≈ 2 m = 2 trechos (o modo de Nyquist da
        //     corrente de 33 pontos) = o serrilhado. Agora o ponto 0 da corda percorre o pulo da mão em linha reta ao longo do quadro
        //     (Time.deltaTime, 1/60…0,1 s): velocidade constante, sem arranca-para.
        //  B) Nada amortecia o modo de grade (quina de 1 trecho) que o arranque da mão/pipa cria: a corrente de 1 m por trecho não
        //     tem a rigidez de flexão nem o atrito interno do fio, que na linha de verdade espalham a quina em centímetros. Agora a
        //     velocidade passa por um filtro biarmônico explícito (2 passadas por subpasso): v_i −= (v_(i−2) − 4v_(i−1) + 6v_i −
        //     4v_(i+1) + v_(i+2))/16. Para o modo k o fator é 1 − sen⁴(k·Δ/2) ∈ [0, 1] (nunca amplifica): quina de 2 trechos (Nyquist) = 0
        //     (some no subpasso), onda de 4 trechos 0,75, de 8 trechos 0,98; a barriga (k = π/32) 1 − 5,8e-6 por passada — a barriga e o
        //     balanço da linha ficam IGUAIS (medido: flecha 1,570 → 1,571 m; desvio dos modos 1, 2 e 4 após 0,25/0,5/1/3 s idêntico ao
        //     de antes ±0,005 m). Translação, giro rígido e curvatura uniforme têm 4ª diferença zero: não são tocados.
        //  C) A folga era máx(linha solta = lineLength − s, catenária): com o piloto/assistência trazendo a pipa para perto da mão (s
        //     até 4–5 m abaixo de lineLength) a corda ganhava 4–5 m de folga com a pipa ainda puxando 15 N — vento 3 m/s: ponto mais
        //     baixo 0,30 m ABAIXO da mão, linha saindo da mão a −10° (o "U" e a linha "reta caindo e dobrando"). Linha com tensão T só
        //     pode ter a folga da catenária q²·s³/(24T²) (15 N: 0,17 m, sai da mão a +44°); a linha solta aparece quando a tensão cai
        //     (T → 0,3 N em ~0,5 s após afrouxar: folga até o teto lineLength − s + mínimo, como antes).
        //  Resultado (24 fps, 6 s, câmera girando): ângulo entre trechos vizinhos perto da mão máx 13,9° → 2,3° (p99 10,3 → 1,8°);
        //  meio 5,1 → 2,5°; quinas alternadas (zigue-zague) > 2° 3 → 0; ponta da pipa 11,0 → 7,2° (ali a quina é a da pipa mudando de
        //  lado, longe da câmera). Restrição continua exata (trechos iguais a 0,1 mm).
        Vector3[] cordaAnt, cordaUlt, cordaVento, cordaDir, cordaChaoP, cordaVel, cordaVelF;
        float[] cordaC, cordaB, cordaE, cordaCp, cordaDp, cordaLam, cordaChao;
        float folgaVista = -1f, passoCordaAnt, cordaChaoT;
        Vector3 cordaAncAnt, cordaPipaAnt;
        bool cordaPronta;
        /// <summary>04/12/2026 (3ª revisão): pulo da mão espalhado no quadro — de onde o ponto 0 saiu, a mão vista e o tempo andado/total.</summary>
        Vector3 cordaMaoIni, cordaMaoAlvo;
        float cordaMaoT = 1f, cordaMaoDur = 1f;
        int cordaMaoQuadro = -1;   // 04/12/2026 (4ª revisão): quadro da última mudança espalhada
        /// <summary>04/12/2026 (3ª revisão): passadas do filtro biarmônico da velocidade por subpasso (quina de grade some, barriga intacta).</summary>
        const int FILTRO_PASSADAS = 2;
        /// <summary>04/12/2026 (3ª revisão): maior tempo (s) em que o pulo da mão de um quadro é espalhado (quadro travado não arrasta a ponta).</summary>
        const float MAO_QUADRO_MAX = 0.1f;
        /// <summary>Subpasso máximo da corda (s) e fração do trecho que um ponto pode andar por subpasso.</summary>
        const float PASSO_MAX_CORDA = 1f / 120f, FRACAO_TRECHO_PASSO = 0.25f;
        /// <summary>Pulo da mão (m num quadro) acima do qual a corda é levada junto (peso 1 − i/32) em vez de chicotear.</summary>
        const float PULO_MAO = 0.6f;   // 04/12/2026 (4ª revisão, m2): por QUADRO (giro rápido a 24 fps anda ~0,35 m/quadro)
        /// <summary>Caída: o chão (LinhaNoChao) mexe mais nos pontos; só recomeça acima disto (m).</summary>
        const float SALTO_PONTO_CAIDA = 3f;
        /// <summary>Ponto a menos disto (m) do chão: refaz o raio se andou mais que CHAO_ANDOU (m) de lado, e confere o trecho.</summary>
        const float CHAO_PERTO = 1.5f, CHAO_ANDOU = 0.05f;
        /// <summary>Arrasto ao longo do fio (fração do de lado): atrito de pele de um cilindro liso ≈ 2%.</summary>
        const float ARRASTO_TANGENTE = 0.02f;
        /// <summary>Teto de velocidade de um ponto da linha (m/s): vento ≤ 15, pipa ≤ 30; acima disso é erro numérico.</summary>
        const float VEL_MAX_CORDA = 60f;
        /// <summary>Saltos (m num passo) que recomeçam a corda parada: mão, pipa e ponto mexido por outro desenho.</summary>
        const float SALTO_MAO = 1.5f, SALTO_PIPA = 3f, SALTO_PONTO = 0.5f;
        /// <summary>Tensão mínima (N) na conta da folga (a mesma da barriga calculada).</summary>
        const float TENSAO_MIN_LINHA = 0.3f;
        /// <summary>Folga mínima absoluta (fração): com a linha 100% reta o sistema da restrição fica singular (T → ∞).</summary>
        const float FOLGA_MIN_NUMERICA = 0.0002f;

        // ------------------------------------------------ 04/12/2026 (ep. 6, linha frouxa v2 + avaliador C1/I1/I2/I3)
        // Medido no corte43: esticada ≤ 0,3°; frouxa até 26,7° (q707, pipa virando com taut 0) e 78° (q954, quina numérica que só
        // recomeçava um quadro depois). A linha DESENHADA e usada no corte passa a ser a física suavizada quando algum ângulo entre trechos
        // vizinhos passa de 2,5°: (I + α·Δ⁴)x = x̃, pontas exatas, parábola intacta. Prova (porta exata em Python, scratchpad i3c.py):
        // bruto 70,2° → 2,50°, pontas exatas, esticada não entra; pulo a mais entre quadros 0,52 m (sem memória de α) → 0,47 m (I3).
        /// <summary>04/12/2026: ângulo (graus) entre trechos vizinhos que LIGA a suavização (critério 3°; margem para o ColarNaMao, ≤ 0,17°).</summary>
        const float ANG_DESENHO_MAX = 2.5f;
        /// <summary>04/12/2026 (I3): histerese — desliga só quando a linha SEM suavização daria menos que isto (graus); aí α cai devagar.</summary>
        const float ANG_DESENHO_DESLIGA = 2.0f;
        /// <summary>04/12/2026 (I3): degraus ×4 de α e bissecções de refino entre o α que falhou e o que passou.</summary>
        const int VOLTAS_DESENHO = 12, BISSECCOES_DESENHO = 5;
        /// <summary>04/12/2026 (I3): queda de α por quadro de 24 fps (×0,7) em vez de desligar de uma vez.</summary>
        const float DECAI_ALFA_DESENHO = 0.7f;
        /// <summary>04/12/2026: α mínimo (abaixo = desligado) e teto (precisão do double: parábola de 4 m intacta a 1e6, 0,0000 mm).</summary>
        const double ALFA_DESENHO_MIN = 1e-3, ALFA_DESENHO_MAX = 1e6;
        /// <summary>04/12/2026 (C1): quina na física acima disto (graus) = erro numérico (maior pico físico medido 28°): a corda recomeça já.</summary>
        const float ANG_RECOMECO = 45f;
        readonly double[] flxD = new double[31], flxA = new double[31], flxB = new double[31], flxC = new double[31], flxE = new double[31],
            flxX = new double[31], flxY = new double[31], flxZ = new double[31];
        readonly Vector3[] linhaSuave = new Vector3[33], suaveTmp = new Vector3[33], linhaComFolgaCorpo = new Vector3[33];
        Vector3? jogadorPes, jogadorMao;
        bool linhaComFolgaAtiva;
        double alfaSuave; bool suaveLigada, suaveAtiva;
        /// <summary>04/12/2026 (I2, desenhada = colisão): a linha desenhada E usada no corte — a suavizada quando ativa, senão a física.</summary>
        Vector3[] LinhaDesenho => linhaComFolgaAtiva ? linhaComFolgaCorpo : suaveAtiva ? linhaSuave : linePts;

        void AplicarFolgaDoCorpo()
        {
            var origem = suaveAtiva ? linhaSuave : linePts;
            AplicarFolgaDoCorpo(origem, linhaComFolgaCorpo);
        }

        void AplicarFolgaDoCorpo(Vector3[] origem, Vector3[] destino)
        {
            linhaComFolgaAtiva = false;
            System.Array.Copy(origem, destino, 33);
            if (!jogadorPes.HasValue || state == EstadoPipa.Cortada || state == EstadoPipa.Perdida) return;
            var pes = jogadorPes.Value;
            const float raioCorpo = 0.62f, folga = 2.2f, altura = 1.75f;
            var lado = jogadorMao.HasValue ? jogadorMao.Value - pes : position - pes;
            if (lado.sqrMagnitude < 1e-6f) lado = Vector3.right;
            lado.Normalize();
            float desdeMao = 0f;
            for (int i = 1; i < 32; i++)
            {
                desdeMao += Vector3.Distance(destino[i - 1], destino[i]);
                float raioLocal = folga * Mathf.SmoothStep(0.25f, 1f, desdeMao);
                if (raioLocal < 0.05f) continue;
                var p = destino[i];
                var maisPerto = new Vector3(pes.x, Mathf.Clamp(p.y, pes.y + raioCorpo, pes.y + altura - raioCorpo), pes.z);
                var radial = p - maisPerto;
                float d = radial.magnitude;
                if (d >= raioLocal) continue;
                if (d < 1e-4f) radial = lado;
                else radial /= d;
                destino[i] = maisPerto + radial * raioLocal;
            }
            linhaComFolgaAtiva = true;
        }
        /// <summary>
        /// 03/12/2026 + 04/12/2026 (Eduardo: "a linha parece uma vareta, não tá maleável"): a linha da mão até a pipa é uma CORDA de
        /// 33 pontos, inextensível (restrição exata por Newton), com o peso e o arrasto do vento (com as rajadas miúdas) do fio de
        /// verdade, e o comprimento = distância + folga da catenária pela tensão da pipa (até a linha solta que existe). As pontas são a mão e a
        /// pipa: quando a pipa dá um tranco ou cai de lado, a onda corre pela linha e assenta. Não entra no chão (raios a cada 0,1 s).
        /// Preenche <see cref="linePts"/>, a mesma lista que o corte usa (desenhada = colisão).
        /// </summary>
        void LinhaSimulada(float dt)
        {
            var corda = position - anchor;
            float s = corda.magnitude;
            if (s < 1e-3f) { for (int i = 0; i <= 32; i++) linePts[i] = anchor; cordaPronta = false; return; }
            if (cordaAnt == null)
            {
                cordaAnt = new Vector3[33]; cordaUlt = new Vector3[33]; cordaVento = new Vector3[33]; cordaDir = new Vector3[34];
                cordaC = new float[34]; cordaB = new float[34]; cordaE = new float[34]; cordaCp = new float[34]; cordaDp = new float[34];
                cordaLam = new float[34]; cordaChao = new float[33]; cordaChaoP = new Vector3[33];
                cordaVel = new Vector3[33]; cordaVelF = new Vector3[33];
            }
            var c = corda / s;
            // carga perpendicular à corda por metro: a = g + 0,5·ρ·Cd·d·|v⊥|·v⊥/μ (v⊥ = vento de lado da linha)
            float mu = Mathf.Max(1e-5f, voo.pesoLinha) / GRAVIDADE;
            float kAr = 0.5f * DENSIDADE_AR * Mathf.Max(0f, voo.cdLinha) * Mathf.Max(0f, voo.diametroLinha) / mu;
            var wMeio = windField.Amostra(anchor + corda * 0.5f);
            var wN = wMeio - c * Vector3.Dot(wMeio, c);
            var aN = wN * (kAr * wN.magnitude); aN.y -= GRAVIDADE;
            aN -= c * Vector3.Dot(aN, c);
            float q = mu * aN.magnitude;
            // folga = catenária pela tensão (q²·s³/24T²), entre os limites. 04/12/2026 (3ª revisão, causa C): a linha solta
            // (lineLength − s) não entra mais como mínimo — com a pipa puxando ela não pode estar frouxa; quando a tensão cai, a
            // catenária cresce sozinha até o teto abaixo (a linha que existe)
            float T = Mathf.Max(tension, TENSAO_MIN_LINHA);
            float folgaCat = q * q * s * s * s / (24f * T * T);
            float fMin = Mathf.Max(voo.folgaMinLinha, FOLGA_MIN_NUMERICA);
            // 04/12/2026 (revisão): a folga desenhada nunca passa da linha que existe (lineLength − s, mais o mínimo): desenhada = física
            // = o que o corte testa
            // 04/12/2026 (4ª revisão, avaliador I2): linha solta de verdade (taut → 0: frouxa ou pipa caída, Pipa.cs) volta a pôr a folga
            // que existe (lineLength − s); esticada (taut = 1) vale só a catenária (sem "U" abaixo da mão com a pipa puxando)
            float folgaLivre = Mathf.Max(lineLength - s, 0f) * (1f - Mathf.Clamp01(taut));
            // 04/12/2026 (avaliador da linha, C1): com a linha esticada (s = lineLength) o teto era s·fMin e a barriga ficava SEMPRE no piso,
            // qualquer que fosse a tensão; agora a catenária pela tensão vale até folgaCatTetoLinha (pipa puxando pouco = barriga física)
            float folgaCatEsticada = Mathf.Min(folgaCat, s * Mathf.Max(voo.folgaCatTetoLinha, fMin));
            float folgaAlvo = Mathf.Clamp(Mathf.Max(folgaCat, folgaLivre), s * fMin,
                Mathf.Min(s * Mathf.Max(voo.folgaMaxLinha, fMin), Mathf.Max(lineLength - s, 0f) + Mathf.Max(s * fMin, folgaCatEsticada)));
            // começo, teleporte ou outro desenho mexeu muito na linha: recomeça parada na forma de equilíbrio
            float desvio2 = 0f;
            if (cordaPronta) for (int i = 1; i < 32; i++) desvio2 = Mathf.Max(desvio2, (linePts[i] - cordaUlt[i]).sqrMagnitude);
            float saltoPonto = state == EstadoPipa.Caida ? SALTO_PONTO_CAIDA : SALTO_PONTO;
            if (!cordaPronta || desvio2 > saltoPonto * saltoPonto || (anchor - cordaAncAnt).sqrMagnitude > SALTO_MAO * SALTO_MAO
                || (position - cordaPipaAnt).sqrMagnitude > SALTO_PIPA * SALTO_PIPA)
            {
                IniciarCorda(c, s, folgaAlvo, aN);
                return;
            }
            // ponto empurrado por fora (chão da caída): fica onde foi posto, sem velocidade (encostou)
            if (desvio2 > 1e-10f)
                for (int i = 1; i < 32; i++) if ((linePts[i] - cordaUlt[i]).sqrMagnitude > 1e-10f) cordaAnt[i] = linePts[i];
            // 04/12/2026 (revisão): a mão pulou (subiu degrau, montou na bike): a corda vai junto, inteira na mão e nada na pipa
            // (peso 1 − i/32, nas posições e nas de antes = sem velocidade nova), em vez de a ponta arrastar a linha num chicote
            // 04/12/2026 (3ª revisão, causa A): a mão chega aos saltos de um quadro (a pinça é lida no LateUpdate) — o ponto 0 da corda
            // percorre o salto em linha reta ao longo do quadro (Time.deltaTime entre 1 passo e MAO_QUADRO_MAX), em vez de andar tudo no
            // 1º passo e parar nos outros (cada arranca-para soltava um par de quinas a ~2 m uma da outra = o serrilhado)
            if ((anchor - cordaMaoAlvo).sqrMagnitude > 1e-12f)
            {
                var pulo = anchor - cordaAncAnt;
                if ((anchor - cordaMaoAlvo).sqrMagnitude > PULO_MAO * PULO_MAO)
                {
                    for (int i = 0; i <= 32; i++)
                    {
                        float u = 1f - i / 32f;
                        linePts[i] += pulo * u; cordaAnt[i] += pulo * u; cordaUlt[i] = linePts[i];
                    }
                    cordaAncAnt = anchor; cordaMaoIni = anchor; cordaMaoT = cordaMaoDur = 1f;
                }
                // 04/12/2026 (4ª revisão, avaliador I3): só a 1ª mudança do quadro é espalhada no quadro; mão lida de transform viva (muda a
                // cada passo fixo) segue o passo, sem atraso fixo de v·(Δt_quadro − dt)
                else if (Time.frameCount != cordaMaoQuadro)
                { cordaMaoIni = cordaAncAnt; cordaMaoT = 0f; cordaMaoDur = Mathf.Clamp(Time.deltaTime, dt, Mathf.Max(dt, MAO_QUADRO_MAX)); cordaMaoQuadro = Time.frameCount; }
                else { cordaMaoIni = cordaAncAnt; cordaMaoT = 0f; cordaMaoDur = dt; }
                cordaMaoAlvo = anchor;
            }
            cordaMaoT += dt;
            var maoCorda = Vector3.Lerp(cordaMaoIni, anchor, cordaMaoT / Mathf.Max(1e-4f, cordaMaoDur));
            float kF = 1f - Mathf.Exp(-Mathf.Max(0.1f, voo.suavizarBarriga) * dt);
            folgaVista = folgaVista < 0f || folgaAlvo > folgaVista ? folgaAlvo : folgaVista + (folgaAlvo - folgaVista) * kF;
            for (int i = 1; i < 32; i++) { var pv = linePts[i]; var w = windField.Amostra(pv); cordaVento[i] = w + windField.Turbulencia(pv, w); }
            AmostrarChaoCorda(dt);
            // 04/12/2026 (revisão, tremor): subpassos pela conta — nenhum ponto anda mais que 1/4 do trecho por subpasso:
            // h = mín(1/120, 0,25·trecho/vRef), vRef = máx(1, |vento|, |v|) dos 31 pontos
            float hAnt = passoCordaAnt > 0f ? passoCordaAnt : Mathf.Min(dt, PASSO_MAX_CORDA);
            float vRef = 1f;
            for (int i = 1; i < 32; i++)
                vRef = Mathf.Max(vRef, Mathf.Max(cordaVento[i].magnitude, (linePts[i] - cordaAnt[i]).magnitude / hAnt));
            float trecho = (s + folgaVista) / 32f;
            float hMax = Mathf.Min(PASSO_MAX_CORDA, FRACAO_TRECHO_PASSO * trecho / vRef);
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / hMax - 1e-3f), 1, 8);
            float h = Mathf.Max(1e-4f, dt / passos);
            float kLim = 1f / h, vMax2 = VEL_MAX_CORDA * VEL_MAX_CORDA;
            var anc0 = cordaAncAnt; var pip0 = cordaPipaAnt;
            for (int sp = 1; sp <= passos; sp++)
            {
                float f = sp / (float)passos;
                var a0 = Vector3.Lerp(anc0, maoCorda, f); var p0 = Vector3.Lerp(pip0, position, f);
                // 04/12/2026 (3ª revisão): 1º as velocidades de todos (com as posições de antes do passo), depois o filtro, depois anda
                for (int i = 1; i < 32; i++)
                {
                    var p = linePts[i];
                    var v = (p - cordaAnt[i]) / hAnt;
                    var t = linePts[i + 1] - linePts[i - 1]; float tm = t.magnitude; t = tm > 1e-6f ? t / tm : c;
                    var rel = cordaVento[i] - v;
                    float rt = Vector3.Dot(rel, t); var rn = rel - t * rt;
                    // arrasto de lado e ao longo (independência), explícito estável com k·h ≤ 1
                    float kn = Mathf.Min(kAr * rn.magnitude, kLim), kt = Mathf.Min(kAr * ARRASTO_TANGENTE * Mathf.Abs(rt), kLim);
                    var acc = rn * kn + t * (rt * kt); acc.y -= GRAVIDADE;
                    v += acc * h;
                    if (v.sqrMagnitude > vMax2) v *= VEL_MAX_CORDA / v.magnitude;
                    cordaVel[i] = v;
                }
                // pontas: a velocidade da mão e da pipa neste subpasso (entram no filtro como vizinhas; elas mesmas não mudam)
                cordaVel[0] = (a0 - linePts[0]) / h; cordaVel[32] = (p0 - linePts[32]) / h;
                // 04/12/2026 (3ª revisão, causa B): filtro biarmônico, fator 1 − sen⁴(kΔ/2) por passada (fantasmas lineares nas pontas)
                for (int ps = 0; ps < FILTRO_PASSADAS; ps++)
                {
                    for (int i = 1; i < 32; i++)
                    {
                        var vm2 = i >= 2 ? cordaVel[i - 2] : 2f * cordaVel[0] - cordaVel[1];
                        var vp2 = i <= 30 ? cordaVel[i + 2] : 2f * cordaVel[32] - cordaVel[31];
                        cordaVelF[i] = cordaVel[i] - (vm2 - 4f * cordaVel[i - 1] + 6f * cordaVel[i] - 4f * cordaVel[i + 1] + vp2) * (1f / 16f);
                    }
                    for (int i = 1; i < 32; i++) cordaVel[i] = cordaVelF[i];
                }
                for (int i = 1; i < 32; i++) { var p = linePts[i]; cordaAnt[i] = p; linePts[i] = p + cordaVel[i] * h; }
                linePts[0] = a0; cordaAnt[0] = a0; linePts[32] = p0; cordaAnt[32] = p0;
                // comprimento da corda: o alvo, mas crescendo só até onde a linha já caiu (linha a mais não empurra a corda para fora)
                float lPre = 0f; for (int j = 1; j <= 32; j++) lPre += (linePts[j] - linePts[j - 1]).magnitude;
                float dist = Vector3.Distance(a0, p0);
                float lCorda = Mathf.Min(dist + folgaVista, Mathf.Max(lPre, dist * (1f + FOLGA_MIN_NUMERICA)));
                RestringirCorda(lCorda / 32f, Mathf.Max(1, voo.iteracoesLinha));
                linePts[0] = a0; linePts[32] = p0;
                for (int i = 1; i < 32; i++) if (linePts[i].y < cordaChao[i]) { linePts[i].y = cordaChao[i]; cordaAnt[i] = linePts[i]; }
                hAnt = h;
            }
            // 04/12/2026 (revisão): trecho baixo não corta quina (mureta, meio-fio, beira de laje): o ponto sobe por cima do que está
            // naquela coluna, como em LinhaNoChao (PipaParede.cs), e fica sem velocidade (encostou)
            for (int i = 1; i < 32; i++)
            {
                if (linePts[i].y - cordaChao[i] >= CHAO_PERTO) continue;
                if (!Physics.Linecast(linePts[i - 1], linePts[i], out var hl, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, Mathf.Max(cx.y, hl.point.y) + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && ht.point.y + 0.02f > cx.y)
                {
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z); cordaAnt[i] = linePts[i];
                    cordaChao[i] = ht.point.y + 0.02f; cordaChaoP[i] = linePts[i];
                }
            }
            // 04/12/2026 (ep. 6, q953–954 do corte43: 51,7° e 78° num quadro, 1,9° no seguinte = a corda só recomeçava um quadro depois;
            // avaliador C1: só longe do chão e fora da caída, onde a quina pode ser o contato de verdade): quina numérica recomeça já
            bool pertoChao = false;
            for (int i = 1; i < 32 && !pertoChao; i++) pertoChao = linePts[i].y - cordaChao[i] < CHAO_PERTO;
            if (state != EstadoPipa.Caida && !pertoChao && AnguloMaxVizinhos(linePts) > ANG_RECOMECO) { IniciarCorda(c, s, folgaAlvo, aN); return; }
            for (int i = 0; i <= 32; i++) cordaUlt[i] = linePts[i];
            passoCordaAnt = h; cordaAncAnt = maoCorda; cordaPipaAnt = position;
        }

        /// <summary>
        /// 04/12/2026: restrição EXATA dos 32 trechos (comprimento <paramref name="seg"/>) por Newton: A·λ = −C, A = J·M⁻¹·Jᵀ
        /// tridiagonal (A_jj = w_(j−1) + w_j; A_j,j+1 = −w_j·(n_j·n_(j+1)); mão e pipa w = 0, meio w = 1), resolvida por Thomas; Δx_j =
        /// +w_j·λ_j·n_j, Δx_(j−1) = −w_(j−1)·λ_j·n_j. Converge quadrático (3 voltas: erro &lt; 0,1 mm).
        /// </summary>
        void RestringirCorda(float seg, int voltas)
        {
            for (int it = 0; it < voltas; it++)
            {
                float maxC = 0f;
                for (int j = 1; j <= 32; j++)
                {
                    var dv = linePts[j] - linePts[j - 1]; float len = dv.magnitude;
                    cordaDir[j] = len > 1e-6f ? dv / len : Vector3.zero;
                    cordaC[j] = len - seg;
                    maxC = Mathf.Max(maxC, Mathf.Abs(cordaC[j]));
                }
                if (maxC < 1e-6f) return;   // 04/12 (2ª revisão): o modo mole da corda (pivô ≈ 4e-3) faz 0,1 mm de resíduo virar cm — com 1e-4 a linha piscava; longe da origem sempre faz as 3 voltas
                for (int j = 1; j <= 32; j++)
                {
                    cordaB[j] = (j == 1 || j == 32 ? 1f : 2f) + 1e-6f;
                    cordaE[j] = j < 32 ? -Vector3.Dot(cordaDir[j], cordaDir[j + 1]) : 0f;
                }
                cordaCp[1] = cordaE[1] / cordaB[1]; cordaDp[1] = -cordaC[1] / cordaB[1];
                for (int j = 2; j <= 32; j++)
                {
                    float den = cordaB[j] - cordaE[j - 1] * cordaCp[j - 1];
                    if (Mathf.Abs(den) < 1e-9f) den = 1e-9f;
                    cordaCp[j] = cordaE[j] / den;
                    cordaDp[j] = (-cordaC[j] - cordaE[j - 1] * cordaDp[j - 1]) / den;
                }
                cordaLam[32] = cordaDp[32];
                for (int j = 31; j >= 1; j--) cordaLam[j] = cordaDp[j] - cordaCp[j] * cordaLam[j + 1];
                for (int j = 1; j <= 32; j++)
                {
                    var dx = cordaDir[j] * Mathf.Clamp(cordaLam[j], -seg, seg);
                    if (j < 32) linePts[j] += dx;
                    if (j > 1) linePts[j - 1] -= dx;
                }
            }
        }

        /// <summary>04/12/2026 (ep. 6, frouxa v2): maior ângulo (graus) entre trechos vizinhos de uma linha de 33 pontos.</summary>
        static float AnguloMaxVizinhos(Vector3[] p)
        {
            float m = 0f;
            for (int k = 1; k < 32; k++) m = Mathf.Max(m, Vector3.Angle(p[k] - p[k - 1], p[k + 1] - p[k]));
            return m;
        }

        /// <summary>
        /// 04/12/2026 (ep. 6, frouxa v2 + avaliador I1/I3): preenche <see cref="linhaSuave"/> (a linha desenhada e do corte) a cada passo.
        /// Liga com algum ângulo &gt; ANG_DESENHO_MAX e desliga só quando a física daria &lt; ANG_DESENHO_DESLIGA (histerese); α guardado do
        /// passo anterior cai ×0,7 por quadro de 24 fps; se não basta, degraus ×4 até passar e 5 bissecções entre o que falhou e o que
        /// passou (sem pulo entre quadros); no teto de α aproxima da corda reta por bissecção (λ = 0 é reta, 0°): fecha sempre, pontas
        /// exatas. I1 (LEI: nada entra em objeto): não roda com a pipa caída, engatada, nem com ponto a menos de CHAO_PERTO do chão.
        /// </summary>
        void AtualizarLinhaSuave(float dt)
        {
            bool pode = voo != null && voo.linhaSimulada && state == EstadoPipa.Voando && EngateEm == null && cordaChao != null && cordaPronta;
            for (int i = 1; i < 32 && pode; i++) pode = linePts[i].y - cordaChao[i] >= CHAO_PERTO;
            if (!pode) { suaveAtiva = suaveLigada = false; alfaSuave = 0.0; return; }
            float bruto = AnguloMaxVizinhos(linePts);
            if (!suaveLigada && bruto > ANG_DESENHO_MAX) suaveLigada = true;
            else if (suaveLigada && bruto < ANG_DESENHO_DESLIGA) suaveLigada = false;
            double baixo = alfaSuave * System.Math.Pow(DECAI_ALFA_DESENHO, dt * 24.0);
            if (!suaveLigada)
            {
                if (baixo < ALFA_DESENHO_MIN) { suaveAtiva = false; alfaSuave = 0.0; return; }
                alfaSuave = baixo; PassoFlexao(linePts, linhaSuave, alfaSuave); suaveAtiva = true; return;
            }
            double a = System.Math.Min(System.Math.Max(baixo, ALFA_DESENHO_MIN), ALFA_DESENHO_MAX);
            PassoFlexao(linePts, linhaSuave, a);
            if (AnguloMaxVizinhos(linhaSuave) > ANG_DESENHO_MAX)
            {
                double lo = a, hi = System.Math.Min(System.Math.Max(1.0, a * 4.0), ALFA_DESENHO_MAX);
                for (int v = 0; v < VOLTAS_DESENHO; v++)
                {
                    if (hi >= ALFA_DESENHO_MAX) break;
                    PassoFlexao(linePts, suaveTmp, hi);
                    if (AnguloMaxVizinhos(suaveTmp) <= ANG_DESENHO_MAX) break;
                    lo = hi; hi = System.Math.Min(hi * 4.0, ALFA_DESENHO_MAX);
                }
                for (int k = 0; k < BISSECCOES_DESENHO; k++)
                {
                    double meio = System.Math.Sqrt(lo * hi);
                    PassoFlexao(linePts, suaveTmp, meio);
                    if (AnguloMaxVizinhos(suaveTmp) <= ANG_DESENHO_MAX) hi = meio; else lo = meio;
                }
                a = hi; PassoFlexao(linePts, linhaSuave, a);
                if (AnguloMaxVizinhos(linhaSuave) > ANG_DESENHO_MAX)
                {
                    float l0 = 0f, l1 = 1f;
                    for (int k = 0; k < 10; k++)
                    {
                        float m = 0.5f * (l0 + l1);
                        for (int i = 0; i <= 32; i++) { var r = Vector3.Lerp(linePts[0], linePts[32], i / 32f); suaveTmp[i] = r + (linhaSuave[i] - r) * m; }
                        if (AnguloMaxVizinhos(suaveTmp) <= ANG_DESENHO_MAX) l0 = m; else l1 = m;
                    }
                    for (int i = 0; i <= 32; i++) { var r = Vector3.Lerp(linePts[0], linePts[32], i / 32f); linhaSuave[i] = r + (linhaSuave[i] - r) * l0; }
                }
            }
            alfaSuave = a; suaveAtiva = true;
        }

        /// <summary>
        /// 04/12/2026 (ep. 6): (I + α·K)·x = x̃ nos pontos 1..31 com as pontas 0 e 32 fixas, K = Δ⁴ ([1 −4 6 −4 1]); ponto fantasma
        /// quadrático nas pontas (x₋₁ = 3x₀ − 3x₁ + x₂) ⇒ parábola no núcleo; autovalores de K reais em [0; 16] ⇒ estável para qualquer α.
        /// Eliminação em banda (pentadiagonal) em double, referencial na ponta 0. Conferido contra a solução densa com as pontas fora do
        /// zero: 3e-13 / 4e-11 / 4e-10 m (α = 0,5 / 130 / 2755).
        /// </summary>
        void PassoFlexao(Vector3[] src, Vector3[] dst, double alfa)
        {
            const int n = 31;
            var o = src[0];
            for (int m = 0; m < n; m++)
            {
                flxD[m] = 1.0 + 6.0 * alfa; flxA[m] = -4.0 * alfa; flxB[m] = alfa; flxC[m] = -4.0 * alfa; flxE[m] = alfa;
                var p = src[m + 1] - o; flxX[m] = p.x; flxY[m] = p.y; flxZ[m] = p.z;
            }
            flxD[0] = flxD[n - 1] = 1.0 + 3.0 * alfa; flxA[0] = -3.0 * alfa; flxC[n - 1] = -3.0 * alfa;
            var pf = src[32] - o;   // a ponta 0 é a origem (termos dela = 0); a ponta 32 entra no lado direito
            flxX[n - 1] += alfa * pf.x; flxY[n - 1] += alfa * pf.y; flxZ[n - 1] += alfa * pf.z;
            flxX[n - 2] -= alfa * pf.x; flxY[n - 2] -= alfa * pf.y; flxZ[n - 2] -= alfa * pf.z;
            for (int m = 0; m < n; m++)
            {
                if (m + 1 < n)
                {
                    double f = flxC[m + 1] / flxD[m];
                    flxD[m + 1] -= f * flxA[m]; flxA[m + 1] -= f * flxB[m];
                    flxX[m + 1] -= f * flxX[m]; flxY[m + 1] -= f * flxY[m]; flxZ[m + 1] -= f * flxZ[m];
                }
                if (m + 2 < n)
                {
                    double g = flxE[m + 2] / flxD[m];
                    flxC[m + 2] -= g * flxA[m]; flxD[m + 2] -= g * flxB[m];
                    flxX[m + 2] -= g * flxX[m]; flxY[m + 2] -= g * flxY[m]; flxZ[m + 2] -= g * flxZ[m];
                }
            }
            flxX[n - 1] /= flxD[n - 1]; flxY[n - 1] /= flxD[n - 1]; flxZ[n - 1] /= flxD[n - 1];
            flxX[n - 2] = (flxX[n - 2] - flxA[n - 2] * flxX[n - 1]) / flxD[n - 2];
            flxY[n - 2] = (flxY[n - 2] - flxA[n - 2] * flxY[n - 1]) / flxD[n - 2];
            flxZ[n - 2] = (flxZ[n - 2] - flxA[n - 2] * flxZ[n - 1]) / flxD[n - 2];
            for (int m = n - 3; m >= 0; m--)
            {
                flxX[m] = (flxX[m] - flxA[m] * flxX[m + 1] - flxB[m] * flxX[m + 2]) / flxD[m];
                flxY[m] = (flxY[m] - flxA[m] * flxY[m + 1] - flxB[m] * flxY[m + 2]) / flxD[m];
                flxZ[m] = (flxZ[m] - flxA[m] * flxZ[m + 1] - flxB[m] * flxZ[m + 2]) / flxD[m];
            }
            dst[0] = src[0]; dst[32] = src[32];
            for (int m = 0; m < n; m++) dst[m + 1] = o + new Vector3((float)flxX[m], (float)flxY[m], (float)flxZ[m]);
        }

        /// <summary>04/12/2026: a corda parada na forma de equilíbrio (parábola de comprimento exato na direção da carga + restrição).</summary>
        void IniciarCorda(Vector3 c, float s, float folga, Vector3 aN)
        {
            var dir = aN.sqrMagnitude > 1e-8f ? aN : Vector3.Cross(c, Vector3.right);
            if (dir.sqrMagnitude < 1e-8f) dir = Vector3.Cross(c, Vector3.forward);
            dir.Normalize();
            float L = s + folga, lo = 0f, hi = 0.5f * L;
            for (int k = 0; k < 20; k++)
            {
                float hm = 0.5f * (lo + hi);
                if (ComprimentoParabola(c, s, dir, hm) < L) lo = hm; else hi = hm;
            }
            ComprimentoParabola(c, s, dir, 0.5f * (lo + hi));
            cordaChaoT = 0f; AmostrarChaoCorda(0f);
            // 04/12/2026 (revisão): 4 rodadas de restrição + chão (a corda assenta por cima do chão com os trechos certos); a folga
            // passa a ser a que sobrou de verdade (senão o 1º passo encurtava/esticava a corda num tranco)
            for (int r = 0; r < 4; r++)
            {
                RestringirCorda(L / 32f, 6);
                for (int i = 1; i < 32; i++) if (linePts[i].y < cordaChao[i]) linePts[i].y = cordaChao[i];
            }
            linePts[0] = anchor; linePts[32] = position;
            float lReal = 0f;
            for (int j = 1; j <= 32; j++) lReal += (linePts[j] - linePts[j - 1]).magnitude;
            folga = Mathf.Max(lReal - s, s * FOLGA_MIN_NUMERICA);
            for (int i = 0; i <= 32; i++) { cordaAnt[i] = linePts[i]; cordaUlt[i] = linePts[i]; }
            folgaVista = folga; passoCordaAnt = 0f; cordaPronta = true; cordaAncAnt = anchor; cordaPipaAnt = position;
            cordaMaoIni = anchor; cordaMaoAlvo = anchor; cordaMaoT = cordaMaoDur = 1f;   // 04/12/2026 (3ª revisão)
        }

        /// <summary>Põe a parábola de flecha <paramref name="hm"/> em <see cref="linePts"/> e devolve o comprimento da poligonal.</summary>
        float ComprimentoParabola(Vector3 c, float s, Vector3 dir, float hm)
        {
            float L = 0f;
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                linePts[i] = anchor + c * (s * t) + dir * (hm * 4f * t * (1f - t));
                if (i > 0) L += (linePts[i] - linePts[i - 1]).magnitude;
            }
            return L;
        }

        /// <summary>
        /// 04/12/2026: altura do chão sob cada ponto — raio de 0,3 m acima do ponto para baixo (revisão: de cima da reta mão → pipa
        /// pegava telhado/marquise acima da linha), todos a cada 0,1 s e, no meio, o ponto a menos de CHAO_PERTO do chão que andou
        /// mais de CHAO_ANDOU de lado (beira de laje, meio-fio: o chão de 0,1 s atrás não é o daqui).
        /// </summary>
        void AmostrarChaoCorda(float dt)
        {
            cordaChaoT -= dt;
            bool todos = cordaChaoT <= 0f;
            if (todos) cordaChaoT = 0.1f;
            for (int i = 1; i < 32; i++)
            {
                var p = linePts[i];
                if (!todos)
                {
                    if (p.y - cordaChao[i] >= CHAO_PERTO) continue;
                    float ax = p.x - cordaChaoP[i].x, az = p.z - cordaChaoP[i].z;
                    if (ax * ax + az * az <= CHAO_ANDOU * CHAO_ANDOU) continue;
                }
                cordaChaoP[i] = p;
                // 04/12 (2ª revisão): ponto abaixo da reta mão→pipa sai da reta (o ponto enterrado volta ao chão); acima, de p.y+0,3 (marquise acima não pega)
                float y0 = Mathf.Max(p.y, Mathf.Lerp(anchor.y, position.y, i / 32f)) + 0.3f;
                cordaChao[i] = Physics.Raycast(new Vector3(p.x, y0, p.z), Vector3.down, out var hit, y0 - p.y + 8f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    ? hit.point.y + 0.02f : float.NegativeInfinity;
            }
        }

        /// <summary>A barriga calculada (parábola) de antes — começo da corda e modo com <c>linhaSimulada</c> desligada.</summary>
        void LinhaParabola(float dt)
        {
            var corda = position - anchor;
            float s = corda.magnitude;
            if (s < 1e-3f) { for (int i = 0; i <= 32; i++) linePts[i] = anchor; return; }
            var c = corda / s;
            float folga = Mathf.Max(0f, lineLength - s);
            // parábola de comprimento lineLength sobre a corda s: L ≈ s + 8h²/(3s)  ⇒  h = √(3·s·folga/8)
            float hFolga = Mathf.Sqrt(3f * s * folga / 8f);
            // linha esticada ainda faz barriga pelo próprio peso: h = w·s²/(8·T)
            float T = Mathf.Max(tension, 0.3f);
            float hPeso = Mathf.Max(0f, voo.pesoLinha) * s * s / (8f * T);
            float h = Mathf.Min(Mathf.Sqrt(hFolga * hFolga + hPeso * hPeso), s * 0.35f);
            float k = barrigaVista < 0f ? 1f : 1f - Mathf.Exp(-Mathf.Max(0.1f, voo.suavizarBarriga) * dt);
            barrigaVista = barrigaVista < 0f ? h : barrigaVista + (h - barrigaVista) * k;
            // direção da barriga: a gravidade perpendicular à corda + o vento perpendicular à corda (a linha vai para o lado do vento)
            var baixo = Vector3.down - c * Vector3.Dot(Vector3.down, c);
            var w = windField.Amostra(Vector3.Lerp(anchor, position, 0.5f));
            var wp = w - c * Vector3.Dot(w, c);
            float wm = w.magnitude;
            var dirAlvo = baixo + (wm > 0.1f ? wp / Mathf.Max(1f, wm) : Vector3.zero) * voo.ventoNaLinha;
            if (dirAlvo.sqrMagnitude < 1e-6f) dirAlvo = Vector3.Cross(c, Vector3.right);
            dirAlvo.Normalize();
            barrigaDirVista = barrigaDirVista.sqrMagnitude < 1e-6f ? dirAlvo : Vector3.Slerp(barrigaDirVista, dirAlvo, k).normalized;
            // tira o que ficou na direção da corda (a direção suavizada pode atrasar um pouco em relação à corda nova)
            var dir = barrigaDirVista - c * Vector3.Dot(barrigaDirVista, c);
            if (dir.sqrMagnitude < 1e-6f) dir = dirAlvo;
            dir.Normalize();
            float assim = voo.curvaPertoDaPipa * Mathf.Clamp01(folga / Mathf.Max(0.5f, 0.1f * s));
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                float f = 4f * t * (1f - t) * (1f + assim * (2f * t - 1f));
                linePts[i] = anchor + corda * t + dir * (barrigaVista * f);
            }
        }

        readonly Vector3[] coladaPts = new Vector3[33];

        /// <summary>
        /// Desenho da linha preso na pinça da mão NESTE quadro (a mão anda no LateUpdate, depois do passo fixo): o começo da linha
        /// desenhada vai até <paramref name="mao"/> e o deslocamento some ao longo da linha (cúbico: na pipa é zero). Só desenho; o
        /// deslocamento é de milímetros a poucos centímetros perto da mão, longe de qualquer outra linha.
        /// </summary>
        public void ColarNaMao(Vector3 mao)
        {
            if (voo == null || !vistaOk || EngateEm != null || (state != EstadoPipa.Voando && state != EstadoPipa.Caida)) return;
            var delta = mao - vistaPts[0];
            float d2 = delta.sqrMagnitude;
            // 04/12/2026 (3ª revisão): o limite era 0,5 m. O ponto 0 vem da pinça do quadro ANTERIOR (lida no LateUpdate) e a vista ainda
            // fica até 1 passo atrás: com a câmera girando 14 rad/s e a pinça a ~0,6 m do eixo (8,4 m/s), a 24 fps a diferença é
            // 8,4·(1/24 + 1/60) = 0,49 m e passava de 0,5 m — aí a linha desenhada começava solta no ar, longe da mão, e o trecho
            // carretel → pinça aparecia como uma 2ª linha. Agora cola até SALTO_MAO (1,5 m; acima disso a corda recomeça na mão de
            // qualquer jeito). O deslocamento some em u³ ao longo da linha: 0,5 m de diferença mudam o ângulo entre trechos vizinhos
            // no máximo 6·0,5/32² rad = 0,17° (2ª derivada de u³ sobre 32 trechos), sem quina.
            if (d2 < 1e-10f || d2 > SALTO_MAO * SALTO_MAO) return;
            for (int i = 0; i < 33; i++)
            {
                float u = 1f - i / 32f;
                coladaPts[i] = vistaPts[i] + delta * (u * u * u);
            }
            // ColarNaMao roda depois da interpola��o da vista; reaplique o afastamento do corpo.
            AplicarFolgaDoCorpo(coladaPts, linhaComFolgaCorpo);
            lineObj.SetPositions(LinhaDesenho);
        }

        /// <summary>
        /// 04/12/2026 (ep. 6, trecho carretel → pinça): direção da carga por metro da linha em <paramref name="p"/> com a corda na direção
        /// <paramref name="dir"/>: peso (g) + arrasto do vento de lado com as rajadas, a = 0,5·ρ·Cd·d·|v⊥|·v⊥/μ — a mesma conta da corda.
        /// Sem <see cref="voo"/> = para baixo.
        /// </summary>
        public Vector3 DirecaoCargaLinha(Vector3 p, Vector3 dir)
        {
            if (voo == null) return Vector3.down;
            float mu = Mathf.Max(1e-5f, voo.pesoLinha) / GRAVIDADE;
            float kAr = 0.5f * DENSIDADE_AR * Mathf.Max(0f, voo.cdLinha) * Mathf.Max(0f, voo.diametroLinha) / mu;
            var c = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector3.up;
            var w = windField.Amostra(p); w += windField.Turbulencia(p, w);
            var wN = w - c * Vector3.Dot(w, c);
            var acc = wN * (kAr * wN.magnitude); acc.y -= GRAVIDADE;
            return acc.sqrMagnitude > 1e-8f ? acc.normalized : Vector3.down;
        }

        /// <summary>Rabiola desenhada com a malha de fitas do Blender (só a pipa do jogador; nulo = fica com as fitas que já tem — 04/12/2026: laço nenhum).</summary>
        public void UsarFitasRabiola(Mesh malha, Material material, AjustesPipaJogador aj) => rabiola.UsarFitas(malha, material, aj);
    }
}

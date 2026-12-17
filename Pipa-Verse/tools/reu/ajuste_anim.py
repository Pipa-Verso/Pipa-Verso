# 11/11/2026 (2A): ajusta ReuFisica.cs (cópia em tools/reu/unity) à animação aprovada do 2B
p = 'D:/Pipa Verse/Pipa-Verse/tools/reu/unity/Scripts/ReuFisica.cs'
raw = open(p, 'rb').read().decode('utf-8'); crlf = '\r\n' in raw; s = raw.replace('\r\n', '\n')

def rep(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a)); s = s.replace(a, b)

rep("""        /// <summary>Voltas por segundo no começo do giro (acelera até a velocidade do arremesso).</summary>
        public float voltasIniciais = 1.1f;""", """        /// <summary>Voltas por segundo do giro (animação aprovada reu_girar: 2 voltas em 0,8 s = 2,5 voltas/s).</summary>
        public float voltasGiro = 2.5f;
        /// <summary>Quantos laços do reu_girar antes de arremessar (cada um = tempoGiro, 2 voltas: a pedra volta ao mesmo ponto).</summary>
        public int lacosGiro = 2;
        /// <summary>Onde a pedra sai, em graus a partir do ponto mais baixo do círculo, subindo pela frente (reu_arremessar: 78°).</summary>
        public float anguloSoltarAnim = 78f;""")
rep("""        [Header("Tempos das fases (s) — trocar pelos do clipe aprovado do 2B")]
        public float tempoPegar = 0.6f;
        public float tempoGiro = 1.4f;
        /// <summary>Tempo mínimo da fase Arremessar antes de soltar (solta na primeira passagem pelo ângulo certo depois disso).</summary>
        public float tempoArremesso = 0.15f;""", """        [Header("Tempos das fases (s) — animação aprovada do 2B (11/11/2026, 30 q/s)")]
        /// <summary>reu_pegar: 60 q.</summary>
        public float tempoPegar = 2.0f;
        /// <summary>reu_pegar: a mão esquerda tira a meada do bolso esquerdo até aqui (q20); depois a direita segura a linha.</summary>
        public float pegarMaoDireita = 0.667f;
        /// <summary>reu_pegar: até pegarSoltaLinha (q44) a pedra pende 5 cm abaixo da pinça; até pegarArranque (q50) a direita solta a linha até o raio do giro.</summary>
        public float pegarSoltaLinha = 1.467f, pegarArranque = 1.667f;
        /// <summary>Linha entre a pinça e a pedra logo que a direita pega (m).</summary>
        public float linhaCurta = 0.05f;
        /// <summary>reu_girar: um laço = 24 q (2 voltas).</summary>
        public float tempoGiro = 0.8f;
        /// <summary>reu_arremessar: 54 q (o clipe inteiro; o voo continua pela física).</summary>
        public float tempoArremesso = 1.8f;
        /// <summary>reu_arremessar: a pedra sai da mão no q7.</summary>
        public float soltarNoTempo = 0.233f;
        /// <summary>reu_arremessar: a meada cai da mão esquerda no chão no q45.</summary>
        public float meadaCaiNoTempo = 1.5f;
        /// <summary>Raio da meada (m): Ø 6,8 cm.</summary>
        public float raioMeada = 0.034f;""")
rep("""        public string ossoMao = "RightHand";""", """        public string ossoMao = "RightHand";
        /// <summary>Pontos da linha no ESPAÇO DO OSSO (Blender, m), do 2B. Usados só se o avatar não tiver os ossos dos dedos: o jogo usa
        /// o meio entre a ponta do polegar e a do indicador (pinça) e o ponto entre a mão e a base do dedo médio (canal da mão fechada).</summary>
        public Vector3 pincaDireitaLocal = new Vector3(0.0368f, 0.1121f, 0.0517f);
        public Vector3 canalDireitaLocal = new Vector3(0.0098f, 0.0833f, 0.0197f);
        public Vector3 canalEsquerdaLocal = new Vector3(-0.0098f, 0.0833f, 0.0198f);
        public Vector3 meadaEsquerdaLocal = new Vector3(-0.0098f, 0.0869f, 0.0198f);""")
rep("float raioGiro, angulo, omega, omegaFinal, anguloSoltar, acumulado,", "float raioGiro, angulo, omega, anguloSoltar, anguloInicioLaco, acumulado,")
rep("""            raioGiro = RaioGiro(mao, pes);
            // o ponto de soltar depende do ângulo: duas voltas de conta bastam
            var centro = mao + direita * cfg.afastamentoGiro;
            var de = centro - Vector3.up * raioGiro;
            Vector3 v = Vector3.zero; bool ok = false;
            for (int k = 0; k < 3; k++)
            {
                ok = Balistica(de, alvo, out v);
                if (!ok) break;
                float alfa = Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude);
                float th = alfa - Mathf.PI * 0.5f;
                de = centro + raioGiro * (Mathf.Cos(th) * frente + Mathf.Sin(th) * Vector3.up);
            }
            if (!ok) { motivo = "Longe demais para o réu."; return false; }
            Lancamento = v; soltaEm = de;
            float a = Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude);
            anguloSoltar = a - Mathf.PI * 0.5f;
            omegaFinal = v.magnitude / raioGiro;
            return true;""", """            raioGiro = RaioGiro(mao, pes);
            // a pedra sai onde a animação solta: anguloSoltarAnim a partir do ponto mais baixo (à frente, um pouco abaixo da pinça)
            anguloSoltar = (cfg.anguloSoltarAnim - 90f) * Mathf.Deg2Rad;
            omega = 2f * Mathf.PI * cfg.voltasGiro;
            anguloInicioLaco = anguloSoltar - omega * cfg.soltarNoTempo;   // onde a pedra está no começo de cada laço do reu_girar
            var centro = mao + direita * cfg.afastamentoGiro;
            var de = centro + raioGiro * (Mathf.Cos(anguloSoltar) * frente + Mathf.Sin(anguloSoltar) * Vector3.up);
            if (!Balistica(de, alvo, out var v)) { motivo = "Longe demais para o réu."; return false; }
            Lancamento = v; soltaEm = de;
            return true;""")
rep("""            angulo = -Mathf.PI * 0.5f; omega = 2f * Mathf.PI * cfg.voltasIniciais;""",
    """            angulo = -Mathf.PI * 0.5f; omega = 2f * Mathf.PI * cfg.voltasGiro;""")
rep("""        /// <summary>Bolso direito da bermuda, por fora da cápsula do corpo (raioCorpo + pedra + 1 cm).</summary>
        Vector3 Bolso() => pesAgora + Vector3.up * 0.95f + direita * (cfg.raioCorpo + cfg.raioPedra + 0.01f) + frente * 0.03f;""",
    """        /// <summary>Mão esquerda (onde fica a meada): quem chama atualiza todo quadro (zero = ainda no bolso).</summary>
        public Vector3 MaoEsquerda { get; set; }
        /// <summary>Bolso esquerdo da bermuda, por fora da cápsula do corpo (de onde a mão esquerda tira a meada).</summary>
        public Vector3 Bolso() => pesAgora + Vector3.up * 0.95f - direita * (cfg.raioCorpo + cfg.raioPedra + 0.01f) + frente * 0.03f;
        /// <summary>A linha já aparece (antes do q20 do reu_pegar ela está toda enrolada na meada).</summary>
        public bool LinhaVisivel => !(Fase == FaseReu.Pegar && TempoNaFase < cfg.pegarMaoDireita);
        /// <summary>A meada ainda está na mão esquerda (cai no q45 do reu_arremessar, que continua tocando no voo).</summary>
        public bool MeadaNaMao => Fase == FaseReu.Pegar || Fase == FaseReu.Girar || (Fase == FaseReu.Arremessar && TempoNaFase < cfg.meadaCaiNoTempo)
                                  || (Fase == FaseReu.Voo && cfg.soltarNoTempo + tempoDesdeArremesso < cfg.meadaCaiNoTempo);""")
i = s.index("        void SubPegar()"); j = s.index("        static bool Passou(")
s = s[:i] + '''        void SubPegar()
        {
            float t = TempoNaFase;
            raioGiro = RaioGiro(maoAgora, pesAgora);
            var centro = maoAgora + direita * cfg.afastamentoGiro;
            Vector3 pedra;
            if (t < cfg.pegarMaoDireita)
            {
                // q0–20: a mão esquerda tira a meada (com a pedra) do bolso esquerdo; a linha está enrolada nela
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (cfg.pegarMaoDireita * 0.85f)));
                var meada = MaoEsquerda == Vector3.zero ? Bolso() : MaoEsquerda;
                pedra = Vector3.Lerp(Bolso(), meada - Vector3.up * (cfg.raioMeada + cfg.raioPedra), u);
            }
            else if (t < cfg.pegarSoltaLinha) pedra = maoAgora - Vector3.up * (cfg.linhaCurta + cfg.raioPedra);   // q20–44: pende 5 cm abaixo da pinça
            else if (t < cfg.pegarArranque)
            {
                // q44–50: a direita solta a linha até o raio do giro (a pedra desce para baixo do centro do círculo)
                float u = Mathf.SmoothStep(0f, 1f, (t - cfg.pegarSoltaLinha) / Mathf.Max(0.01f, cfg.pegarArranque - cfg.pegarSoltaLinha));
                pedra = Vector3.Lerp(maoAgora - Vector3.up * (cfg.linhaCurta + cfg.raioPedra), centro - Vector3.up * raioGiro, u);
            }
            else
            {
                // q50–60: arranque — sobe pela frente até o ponto do começo do laço, chegando com a velocidade do giro
                // (posição cúbica no ângulo: começa parada, termina em omega)
                float dur = Mathf.Max(0.05f, cfg.tempoPegar - cfg.pegarArranque);
                float u = Mathf.Clamp01((t - cfg.pegarArranque) / dur);
                float a0 = -Mathf.PI * 0.5f, L = AnguloInicioLacoAcima(a0) - a0, w1 = omega * dur;
                angulo = a0 + (3f * L - w1) * u * u + (w1 - 2f * L) * u * u * u;
                pedra = centro + raioGiro * (Mathf.Cos(angulo) * frente + Mathf.Sin(angulo) * Vector3.up);
            }
            Reta(maoAgora, pedra, Vector3.zero, 0f);
            Comprimento = Vector3.Distance(maoAgora, pedra);
            MedirCorpo(pedra, false);
            if (t >= cfg.tempoPegar) { angulo = AnguloInicioLacoAcima(-Mathf.PI * 0.5f); MudarFase(FaseReu.Girar); }
        }

        /// <summary>O ângulo do começo do laço logo acima de <paramref name="a"/> (mesma posição, volta seguinte).</summary>
        float AnguloInicioLacoAcima(float a)
        {
            float tau = 2f * Mathf.PI, x = anguloInicioLaco;
            while (x <= a) x += tau;
            while (x - tau > a) x -= tau;
            return x;
        }

        void SubGirar(float h)
        {
            raioGiro = RaioGiro(maoAgora, pesAgora);
            angulo += omega * h;   // ritmo fixo da animação (2,5 voltas/s)
            var centro = maoAgora + direita * cfg.afastamentoGiro;
            var pedra = centro + raioGiro * (Mathf.Cos(angulo) * frente + Mathf.Sin(angulo) * Vector3.up);
            var vel = omega * raioGiro * (-Mathf.Sin(angulo) * frente + Mathf.Cos(angulo) * Vector3.up);
            Reta(maoAgora, pedra, vel, h);
            Comprimento = Vector3.Distance(maoAgora, pedra);
            MedirCorpo(pedra, true);
            if (Fase == FaseReu.Girar && TempoNaFase >= cfg.tempoGiro * Mathf.Max(1, cfg.lacosGiro) - 1e-4f) { MudarFase(FaseReu.Arremessar); return; }
            if (Fase == FaseReu.Arremessar && TempoNaFase >= cfg.soltarNoTempo - 1e-4f)
            {
                // q7 do reu_arremessar: a pedra sai no ponto da animação com a velocidade do arremesso; a linha vem junto
                var c = centro + raioGiro * (Mathf.Cos(anguloSoltar) * frente + Mathf.Sin(anguloSoltar) * Vector3.up);
                Reta(maoAgora, c, Lancamento, h);
                Comprimento = Vector3.Distance(maoAgora, c);
                soltou = true; tempoDesdeArremesso = 0f;
                MudarFase(FaseReu.Voo);
            }
        }

''' + s[j:]
rep("        bool linhaCorrendo;", "        bool linhaCorrendo;\n        float tempoDesdeArremesso;")
rep("""        void Sub(float h)
        {
            TempoNaFase += h;""", """        void Sub(float h)
        {
            TempoNaFase += h;
            if (soltou) tempoDesdeArremesso += h;""")
for a, b in [("public float raioLinha = 0.0006f;", "public float raioLinha = 0.0005f;"),
             ("public float raioPedra = 0.03f;", "public float raioPedra = 0.015f;"),
             ("public float massaPedra = 0.12f;", "public float massaPedra = 0.04f;"),
             ("public float raioGiro = 0.75f;", "public float raioGiro = 0.40f;"),
             ("public float afastamentoGiro = 0.12f;", "public float afastamentoGiro = 0.035f;")]:
    rep(a, b)
open(p, 'wb').write((s.replace('\n', '\r\n') if crlf else s).encode('utf-8'))
print("ok")

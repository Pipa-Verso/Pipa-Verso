TROCAS = [
("""                if (state == EstadoPipa.Voando) { puxaoRestante += controls.puxoes * ajP.puxaoMetros; puxoesCombate += controls.puxoes; puxaoT = 0f; }""",
"""                // 08/12/2026: ritmo de agora = 1 / intervalo desde o puxão anterior (a média de 1,5 s do Espaço demora a subir)
                if (state == EstadoPipa.Voando) ritmoInst = puxaoT < 1f ? 1f / Mathf.Max(0.1f, puxaoT) : 1.5f;
                if (state == EstadoPipa.Voando) { puxaoRestante += controls.puxoes * ajP.puxaoMetros; puxoesCombate += controls.puxoes; puxaoT = 0f; }"""),
("""        public bool ritmoAutomatico;""",
"""        public bool ritmoAutomatico;
        /// <summary>08/12/2026: toques/s medidos pelo intervalo entre os dois últimos puxões do jogador.</summary>
        float ritmoInst;"""),
("""            if (puxando) rate = Mathf.Min(rate, -ajP.puxaoMetros / Mathf.Max(0.02f, ajP.puxaoDuracao));""",
"""            if (puxando) rate = Mathf.Min(rate, -ajP.puxaoMetros / Mathf.Max(0.02f, ajP.puxaoDuracao));
            // 08/12/2026: toques seguidos do jogador = a linha corre pela mão o tempo todo, como no desbicar (a pipa vem, sem o vento segurar)
            bool ritmoPuxando = !ritmoAutomatico && !leve && state == EstadoPipa.Voando && Mathf.Max(frequenciaPuxoes, ritmoInst) > 0f && puxaoT < ajP.puxaoRitmoJanela;
            if (ritmoPuxando) rate = Mathf.Min(rate, -pullSpeed);"""),
("""            if (puxando) force += nose * (mass * ajP.puxaoAcel * (0.4f + 0.6f * tautNow0));""",
"""            if (puxando) force += nose * (mass * ajP.puxaoAcel * (0.4f + 0.6f * tautNow0));
            // 08/12/2026 (Eduardo, vídeo 09.55.06: "ela tinha que vir disparada, rapidão, como se ela estivesse desbicando ... quanto mais
            // rápido apertar, mais rápido ela acelera"): toques seguidos do JOGADOR no Espaço (último há menos de puxaoRitmoJanela s) =
            // a pipa dispara para onde o bico aponta, com a força do desbicar a 2 toques/s e mais forte quanto mais rápido o ritmo
            // (puxaoRitmoAcel × toques/s, até puxaoRitmoAcelMax); o mouse continua virando o bico (sem efeito pronto). Criança fica como era.
            // 09/12/2026 (Play: a 2 toques/s a força pelo bico levava a pipa para cima da cabeça, 45°→57°, e ela não vinha): a força dos
            // toques vai pela linha, na direção da mão (é a linha que puxa); o mouse continua mandando para o lado (velocidade lateral abaixo)
            var paraMao = ancora - position; paraMao = paraMao.sqrMagnitude > 1e-4f ? paraMao.normalized : nose;
            if (ritmoPuxando) force += paraMao * (mass * Mathf.Min(ajP.puxaoRitmoAcelMax, ajP.puxaoRitmoAcel * Mathf.Max(frequenciaPuxoes, ritmoInst)) * (0.4f + 0.6f * tautNow0));"""),
("""            if ((baixando || emCorte || puxando) && state == EstadoPipa.Voando)""",
"""            if ((baixando || emCorte || puxando || ritmoPuxando) && state == EstadoPipa.Voando)"""),
]

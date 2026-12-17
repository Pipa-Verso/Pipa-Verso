TROCAS = [
("""            puxaoT += dt;
            if (state == EstadoPipa.Recolhendo)
            {
                // 07/12/2026 (item 3.4): primeiro enrola a linha solta do chão; depois a esticada (a pipa vem)
                if (linhaSolta > 0f) linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt);""",
"""            puxaoT += dt;
            float soltaAntesEnrolar = linhaSolta, enrolouSolta = 0f;   // 07/12/2026 (Play): linha solta que foi para o carretel neste passo
            if (state == EstadoPipa.Recolhendo)
            {
                // 07/12/2026 (item 3.4): primeiro enrola a linha solta do chão; depois a esticada (a pipa vem)
                if (linhaSolta > 0f) { linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt); enrolouSolta = soltaAntesEnrolar - linhaSolta; }"""),
("""            if (!controls.maosNaLinha && linhaSolta > 0f && state != EstadoPipa.Recolhendo) linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt);""",
"""            if (!controls.maosNaLinha && linhaSolta > 0f && state != EstadoPipa.Recolhendo) { float s0 = linhaSolta; linhaSolta = Mathf.Max(0f, linhaSolta - VelRecolher * dt); enrolouSolta += s0 - linhaSolta; }"""),
("""            float rate = (lineLength - before) / dt;""",
"""            float rate = (lineLength - before) / dt;
            RitmoEnrolarSolta = dt > 1e-5f ? enrolouSolta / dt : 0f;"""),
("""        public float linhaSolta;""",
"""        public float linhaSolta;
        /// <summary>07/12/2026 (Play): m/s de linha solta do chão indo para o carretel agora (o carretel gira: som e pose de girar).</summary>
        public float RitmoEnrolarSolta { get; private set; }"""),
]

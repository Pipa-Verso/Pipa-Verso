TROCAS = [
("""            float w = Mathf.Abs(pipa.lineRate) / (2f * Mathf.PI * Mathf.Max(0.005f, r));""",
"""            // 07/12/2026 (Play): enrolando a linha solta do chão o carretel também gira (a esticada não muda)
            float w = (Mathf.Abs(pipa.lineRate) + pipa.RitmoEnrolarSolta) / (2f * Mathf.PI * Mathf.Max(0.005f, r));"""),
("""            PipaVerse.Audio.SomCarretel.Giro(empinando && (pipa.state == EstadoPipa.Recolhendo || controles.pull) ? VoltasPorSegundoLinha() : 0f, jogador.PosicaoMao());""",
"""            PipaVerse.Audio.SomCarretel.Giro(empinando && (pipa.state == EstadoPipa.Recolhendo || controles.pull || pipa.RitmoEnrolarSolta > 0.01f) ? VoltasPorSegundoLinha() : 0f, jogador.PosicaoMao());"""),
("""            if (clipe == null && noChao && est == EstadoPipa.Recolhendo) clipe = CarretelNaMao.ClipeGirar;""",
"""            if (clipe == null && noChao && (est == EstadoPipa.Recolhendo || (pipa.RitmoEnrolarSolta > 0.01f && empinando))) clipe = CarretelNaMao.ClipeGirar;   // 07/12 (Play): enrolando a solta do chão = mão girando"""),
]

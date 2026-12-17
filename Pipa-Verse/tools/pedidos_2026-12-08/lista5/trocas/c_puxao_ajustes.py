TROCAS = [
("""        public float velRecolherJogador = 3f;""",
"""        public float velRecolherJogador = 12f;   // 08/12/2026 (Eduardo: "tá muito devagar, ela tinha que vir disparada"; era 3)"""),
("""        public float puxaoAcel = 16f;""",
"""        public float puxaoAcel = 16f;
        /// <summary>08/12/2026 (Eduardo: "tinha que vir disparada, como se estivesse desbicando ... quanto mais rápido apertar, mais
        /// rápido ela acelera"): com toques seguidos a pipa do jogador é empurrada para onde o bico aponta com isto × toques/s (m/s²);
        /// 8 × 2 toques/s = 16 m/s² (o desbicar é 12, BAIXAR_ACEL).</summary>
        public float puxaoRitmoAcel = 8f;
        /// <summary>Teto (m/s²) do empurrão do ritmo (7,5 toques/s).</summary>
        public float puxaoRitmoAcelMax = 60f;
        /// <summary>O empurrão do ritmo vale enquanto o último toque foi há menos disto (s); parou de tocar, para.</summary>
        public float puxaoRitmoJanela = 0.6f;"""),
("""        public float espacoMaxPuxoes = 5f;""",
"""        public float espacoMaxPuxoes = 10f;   // 08/12/2026: era 5 — tocar mais rápido que 5/s não contava (ele quer: mais rápido = mais forte)"""),
]

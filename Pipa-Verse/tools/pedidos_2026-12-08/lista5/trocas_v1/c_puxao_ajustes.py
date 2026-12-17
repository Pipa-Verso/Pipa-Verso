TROCAS = [
("""        public float velRecolherJogador = 3f;""",
"""        public float velRecolherJogador = 12f;   // 08/12/2026 (Eduardo: "tá muito devagar, ela tinha que vir disparada"; era 3)"""),
("""        public float puxaoAcel = 16f;""",
"""        public float puxaoAcel = 16f;
        /// <summary>08/12/2026 (Eduardo: "quanto mais rápido apertar, mais rápido ela acelera"): o empurrão do puxão é
        /// puxaoAcel × (1 + isto × (toques/s − 1)) — 1 toque/s = puxaoAcel; mais rápido, mais forte.</summary>
        public float puxaoGanhoRitmo = 0.5f;"""),
]

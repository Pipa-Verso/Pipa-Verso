TROCAS = [
("""        public float tauVertCortada = 0.6f, tauHorizCortada = 0.8f;
""","""        public float tauVertCortada = 0.6f, tauHorizCortada = 0.8f;
        /// <summary>07/12/2026 (reformulação do combate, item 11): a cortada anda no máximo isto (m) na horizontal desde o ponto do corte.</summary>
        public float derivaMaxCortada = 50f;
        /// <summary>07/12/2026 (item 11): velocidade de lado (m/s) da cortada planando; acima disto cai suave (≈0,3 s), sem disparar.</summary>
        public float velMaxHorizCortada = 3f;
"""),
]

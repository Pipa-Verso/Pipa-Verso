TROCAS = [
("""        /// <summary>P1/P2: desgaste único de 10% sobre a metragem restante ao final (derrota, empate ou abandono).</summary>
        public static void DesgastarLinhaFimBatalha(EstadoEquipamento e)
        {
            var l = LinhaNoCarretel(e, CarretelEquipado(e));
            if (l == null) return;
            l.metros = (float)Math.Round(l.metros * 0.9f, 1);
        }""","""        /// <summary>
        /// 07/12/2026 (reformulação do combate, item 8; substitui o desgaste fixo de 10%): a linha instalada perde
        /// <paramref name="metros"/> (60% do trecho do ponto do corte até a pipa, medido na linha curva — Pipa.PerdaCorte). Nunca
        /// negativo nem NaN; a metragem não fica abaixo de 0. Devolve quanto saiu de fato.
        /// </summary>
        public static float PerderLinha(EstadoEquipamento e, float metros)
        {
            var l = LinhaNoCarretel(e, CarretelEquipado(e));
            if (l == null || float.IsNaN(metros) || metros <= 0f) return 0f;
            float antes = l.metros;
            l.metros = (float)Math.Round(Math.Max(0f, l.metros - metros), 1);
            return antes - l.metros;
        }"""),
]

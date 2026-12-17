TROCAS = [
("""            if (!Active) return;
            SoltarEngate();
            // 03/11/2026: o pedaço de linha que fica com a pipa, a partir da linha desenhada agora (da pipa para a ponta arrebentada)
            int n = linePts.Length;""","""            if (!Active) return;
            SoltarEngate();
            // 07/12/2026 (reformulação do combate, item 8): perde-se 60% do trecho do ponto do corte até a pipa, medido NA LINHA CURVA
            // desenhada (não em reta), cobrado uma vez por corte (corteId) pelo dono da pipa (JogoEquipamento.CobrarPerdaDoCorte)
            float curva = 0f;
            for (int i = 1; i < linePts.Length; i++) curva += Vector3.Distance(linePts[i - 1], linePts[i]);
            if (!Finito(curva) || curva < lineLength * 0.98f) curva = lineLength;   // linha ainda não desenhada: no mínimo a esticada
            TrechoCortado = (1f - Mathf.Clamp01(fracao)) * curva;
            PerdaCorte = CorteLinhaCalculo.Perda(TrechoCortado, AjC.combate ?? new CorteLinhaCalculo.Parametros());
            corteId++;
            // 03/11/2026: o pedaço de linha que fica com a pipa, a partir da linha desenhada agora (da pipa para a ponta arrebentada)
            int n = linePts.Length;"""),
("""        // ------------------------------------------------------------ 06/12/2026 (item 4): prova da queda ([Avoada])""","""        /// <summary>07/12/2026 (item 8): número do último corte desta pipa (o dono cobra a perda uma vez por número).</summary>
        public int corteId { get; private set; }
        /// <summary>07/12/2026: trecho (m, na linha curva) do ponto do corte até a pipa no último corte.</summary>
        public float TrechoCortado { get; private set; }
        /// <summary>07/12/2026: linha perdida no último corte (m) = <see cref="CorteLinhaCalculo.Perda"/>(<see cref="TrechoCortado"/>).</summary>
        public float PerdaCorte { get; private set; }

        // ------------------------------------------------------------ 06/12/2026 (item 4): prova da queda ([Avoada])"""),
]

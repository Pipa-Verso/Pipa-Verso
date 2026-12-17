TROCAS = [
("""            if (apararNoAr) ApararAvoadas(kites);
            PM_Aparar.End();""","""            if (apararNoAr) ApararAvoadas(kites);
            if ((passo & 1) == 0) CortarRabiolas(kites);   // 07/12/2026 (item 12): passo sim, passo não
            PM_Aparar.End();"""),
("""        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>""","""        // ------------------------------------------------ 07/12/2026 (reformulação do combate, item 12): linha corta rabiola
        /// <summary>Distância (m) da linha até a rabiola que conta como encostar (a fita tem ~3 cm; a linha, mm).</summary>
        public float raioRabiola = 0.12f;
        /// <summary>Linha mais frouxa que isto (taut) não corta a rabiola (só encosta).</summary>
        public float tautCortaRabiola = 0.3f;
        readonly Vector3[] rabBuf = new Vector3[32];
        /// <summary>Rabiolas cortadas por esta instância (diagnóstico/teste).</summary>
        public int RabiolasCortadas { get; private set; }
        /// <summary>
        /// A linha esticada de uma pipa no ar que encosta na rabiola de outra (no ar ou cortada caindo) corta a rabiola no ponto do
        /// contato (<see cref="Pipa.CortarRabiola"/>). Caixa em volta da rabiola antes da conta fina (segmento × segmento).
        /// </summary>
        void CortarRabiolas(Pipa[] kites)
        {
            for (int i = 0; i < kites.Length; i++)
            {
                var k = kites[i];
                if (k == null) continue;
                int nr = k.PontosRabiola(rabBuf);
                if (nr < 3) continue;
                var cx = new Bounds(rabBuf[0], Vector3.zero);
                for (int p = 1; p < nr; p++) cx.Encapsulate(rabBuf[p]);
                cx.Expand(raioRabiola * 2f);
                for (int j = 0; j < kites.Length; j++)
                {
                    var l = kites[j];
                    if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;
                    if (MinDistancia(finos[j], nFino[j], rabBuf, nr, out _, out float fr, out _, out var pr) > raioRabiola) continue;
                    int idx = Mathf.RoundToInt(fr * (nr - 1));
                    if (k.CortarRabiola(idx)) { RabiolasCortadas++; Debug.Log($"[Rabiola] linha de {l.owner} cortou a rabiola de {k.owner} no laço {idx} (sobrou {k.FracaoRabiola:P0})"); }
                    break;
                }
            }
        }

        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>"""),
]

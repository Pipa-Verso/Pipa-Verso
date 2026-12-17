TROCAS = [
("""            /// <summary>01/12/2026 (bug 12): comprimento da cadeia (espaço da pipa) e fase própria do tremor (cada fita bate no seu tempo).</summary>
            public float total, fase;
        }""","""            /// <summary>01/12/2026 (bug 12): comprimento da cadeia (espaço da pipa) e fase própria do tremor (cada fita bate no seu tempo).</summary>
            public float total, fase;
            /// <summary>07/12/2026 (item 12): a cadeia foi cortada no osso <c>corte</c> (dele até a ponta saiu; −1 = inteira).</summary>
            public int corte = -1;
            /// <summary>07/12/2026: escala original de cada osso (por LOD), para devolver a cauda inteira no relançamento.</summary>
            public Vector3[][] escala0;
        }

        // ------------------------------------------------------------ 07/12/2026 (reformulação do combate, item 12): cauda cortada
        // Uma linha esticada encostando na cauda de uma pipa-modelo corta a cadeia no osso do contato: o pedaço de lá até a ponta sai
        // caindo com física (PedacoRabiola, com a forma e a velocidade de agora) e os ossos cortados encolhem a quase zero no ponto do
        // corte (a malha com pele some dali para a ponta, sem alterar a malha). As cadeias-filhas presas no pedaço saem junto. A física
        // passa a mover só o que sobrou. Pipa nova no ar (Pipa.Lancar) = cauda inteira de novo (RestaurarCauda).
        const float ESC_CORTADO = 1e-4f;
        /// <summary>Quantas cadeias foram cortadas nesta cauda (diagnóstico/teste).</summary>
        public int Cortes { get; private set; }
        int N(Cadeia ch) => ch.corte > 0 ? ch.corte : ch.p.Length;

        /// <summary>Fração (0..1) do comprimento das cadeias presas na pipa que sobrou (a estabilidade acompanha).</summary>
        public float FracaoRestante
        {
            get
            {
                Preparar(); float tot = 0f, resta = 0f;
                foreach (var ch in cadeias)
                {
                    if (ch.pai >= 0) continue;
                    for (int k = 1; k < ch.L.Length; k++) { tot += ch.L[k]; if (ch.corte < 0 || k < ch.corte) resta += ch.L[k]; }
                }
                return tot > 1e-5f ? resta / tot : 1f;
            }
        }

        /// <summary>
        /// A linha <paramref name="linha"/> (<paramref name="nl"/> pontos, mundo) encostou a menos de <paramref name="raio"/> m de alguma
        /// cadeia? Corta a primeira encostada no osso mais perto do contato. Devolve se cortou (e onde, em <paramref name="ponto"/>).
        /// </summary>
        public bool CortarSeEncostar(Vector3[] linha, int nl, float raio, out Vector3 ponto)
        {
            ponto = default;
            Preparar();
            if (!iniciado || cadeias.Count == 0 || nl < 2) return false;
            for (int c = 0; c < cadeias.Count; c++)
            {
                var ch = cadeias[c];
                int n = N(ch);
                if (n < 3) continue;
                // caixa da cadeia antes da conta fina
                var cx = new Bounds(ch.p[0], Vector3.zero);
                for (int k = 1; k < n; k++) cx.Encapsulate(ch.p[k]);
                cx.Expand(raio * 2f + Mathf.Max(0f, ch.meia));
                bool perto = false;
                for (int i = 0; i < nl && !perto; i++) perto = cx.Contains(linha[i]);
                if (!perto)
                {
                    var lx = new Bounds(linha[0], Vector3.zero); for (int i = 1; i < nl; i++) lx.Encapsulate(linha[i]);
                    if (!lx.Intersects(cx)) continue;
                }
                float melhor = raio + Mathf.Max(0f, ch.meia); int idx = -1;
                for (int i = 0; i + 1 < nl; i++)
                    for (int k = 1; k < n; k++)
                    {
                        ObstaculosPipa.PontosMaisPerto(linha[i], linha[i + 1], ch.p[k - 1], ch.p[k], out var a, out var b, out _);
                        float d = Vector3.Distance(a, b);
                        if (d < melhor) { melhor = d; idx = k; ponto = b; }
                    }
                if (idx < 0) continue;
                if (CortarCadeia(c, Mathf.Max(1, idx))) return true;
            }
            return false;
        }

        bool CortarCadeia(int c, int idx)
        {
            var ch = cadeias[c];
            int n = N(ch);
            if (idx >= n - 1 && n > 2) idx = n - 2;   // sempre sai um pedaço de pelo menos 2 pontos
            if (idx < 1 || n - idx < 2) return false;
            float largura = Mathf.Clamp(2f * ch.meia, 0.008f, 0.08f);
            var cor = corFitas ?? new Color(0.85f, 0.85f, 0.82f);
            PedacoRabiola.Criar(ch.p, ch.prev, idx, n, hAnt > 0f ? hAnt : PASSO, Pipa.MaterialLit(cor), largura, cor, cor, vento);
            GuardarEscalas(ch);
            ch.corte = idx;
            // filhas presas no pedaço que saiu: saem inteiras
            for (int f = 0; f < cadeias.Count; f++)
            {
                var fi = cadeias[f];
                if (fi.pai == c && fi.osPai >= idx && fi.corte != 0) { GuardarEscalas(fi); if (fi.p.Length >= 2) PedacoRabiola.Criar(fi.p, fi.prev, 0, N(fi), hAnt > 0f ? hAnt : PASSO, Pipa.MaterialLit(cor), largura, cor, cor, vento); fi.corte = 0; }
            }
            if (presa == ch && presaIdx >= idx) Soltar();
            Cortes++;
            return true;
        }

        static void GuardarEscalas(Cadeia ch)
        {
            if (ch.escala0 != null) return;
            ch.escala0 = new Vector3[ch.conjuntos.Count][];
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                var o = ch.conjuntos[s]; ch.escala0[s] = new Vector3[o.Length];
                for (int k = 0; k < o.Length; k++) ch.escala0[s][k] = o[k].localScale;
            }
        }

        /// <summary>Cauda inteira de novo (pipa nova no ar).</summary>
        public void RestaurarCauda()
        {
            foreach (var ch in cadeias)
            {
                if (ch.corte < 0) continue;
                ch.corte = -1;
                if (ch.escala0 != null)
                    for (int s = 0; s < ch.conjuntos.Count && s < ch.escala0.Length; s++)
                        for (int k = 0; k < ch.conjuntos[s].Length; k++) ch.conjuntos[s][k].localScale = ch.escala0[s][k];
            }
            if (iniciado) Reiniciar();
        }

        /// <summary>Ossos cortados: encolhem a quase zero no ponto do corte (pai encolhido leva os filhos junto; sem pai na cadeia, cada um).</summary>
        void AplicarCortados(Cadeia ch, Transform[] ossos, int s)
        {
            int n = ossos.Length, c0 = ch.corte;
            var ondeCorte = c0 > 0 ? ch.p[c0 - 1] : ch.p[0];
            for (int k = c0; k < n; k++)
            {
                var o = ossos[k];
                bool filhoDoAnterior = k > c0 && o.parent == ossos[k - 1];
                if (filhoDoAnterior) continue;   // já encolheu com o pai
                if (k > 0 && o.parent == ossos[k - 1] && k == c0) { o.localScale = Vector3.one * ESC_CORTADO; o.position = ondeCorte; continue; }
                o.localScale = Vector3.one * ESC_CORTADO; o.position = ondeCorte;
            }
        }"""),
# Passo: só o que sobrou
("""        void Passo(Cadeia ch, float h, float esc)
        {
            int n = ch.p.Length;""","""        void Passo(Cadeia ch, float h, float esc)
        {
            int n = N(ch);   // 07/12/2026: cadeia cortada = só os pontos que sobraram
            if (n < 2) return;"""),
# Aplicar: só o que sobrou + encolher cortados
("""        void Aplicar(Cadeia ch)
        {
            int n = ch.p.Length; var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != n) ch.rw = new Quaternion[n];""","""        void Aplicar(Cadeia ch)
        {
            int nTot = ch.p.Length, n = N(ch); var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != nTot) ch.rw = new Quaternion[nTot];
            if (n < 2)
            {
                for (int s = 0; s < ch.conjuntos.Count; s++) if (s >= desenhado.Length || desenhado[s]) AplicarCortados(ch, ch.conjuntos[s], s);
                return;
            }"""),
("""                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);""","""                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);
                if (ch.corte >= 0) AplicarCortados(ch, ossos, s);   // 07/12/2026"""),
# fitas: só até o corte
("""            var p = cadeiaFitas.p;
            fitas.Desenhar(p, vento != null && !pousada ? AmostraVento(p[0]) : Vector3.zero);""","""            var p = cadeiaFitas.p;
            int nf = N(cadeiaFitas);
            if (nf < p.Length)
            {
                // 07/12/2026 (item 12): rabiola do modelo cortada — fitas só até o corte
                if (nf < 2) { fitas.Visivel(false); fitasDesenhou = true; return; }
                if (fitasCorte == null || fitasCorte.Length != nf) fitasCorte = new Vector3[nf];
                System.Array.Copy(p, fitasCorte, nf); p = fitasCorte;
            }
            fitas.Desenhar(p, vento != null && !pousada ? AmostraVento(p[0]) : Vector3.zero);"""),
("""        Cadeia cadeiaFitas;""","""        Cadeia cadeiaFitas;
        Vector3[] fitasCorte;"""),
]

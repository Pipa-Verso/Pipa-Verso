TROCAS = [
# Rabiola: points API + cut
("""        public int Lacos => n - 1;
""","""        public int Lacos => n - 1;

        // ---- 07/12/2026 (reformulação do combate, item 12): rabiola cortada no ponto em que uma linha encosta
        /// <summary>Pontos da rabiola em uso (0 = a pipa, n−1 = a ponta); 0 se escondida ou longe (não calculada).</summary>
        public int Pontos(Vector3[] dst)
        {
            if (!visivel || longe || dst == null) return 0;
            int m = Mathf.Min(n, dst.Length);
            System.Array.Copy(points, dst, m);
            return m;
        }
        /// <summary>
        /// Corta a rabiola no ponto <paramref name="idx"/> (1 = logo abaixo da pipa): ficam os pontos 0..idx (no mínimo 3), e o pedaço
        /// de idx até a ponta cai sozinho (<see cref="PedacoRabiola"/>, com as velocidades de agora). Devolve se cortou.
        /// </summary>
        public bool CortarEm(int idx)
        {
            idx = Mathf.Clamp(idx, 2, n - 1);
            if (idx >= n - 1) return false;
            PedacoRabiola.Criar(points, prev, idx, n, hAnterior > 0f ? hAnterior : PASSO_R, obj.sharedMaterial, obj.widthMultiplier, corA, corB, wind);
            n = idx + 1;
            obj.positionCount = n;
            if (presoIdx >= n) presoIdx = -1;
            return true;
        }
"""),
# Pipa: tail control
("""        /// <summary>Comprimento da rabiola em laços (curta 14, média 22, longa 30).</summary>
        public void ComprimentoRabiola(int lacos) => rabiola.Comprimento(lacos);""","""        /// <summary>Comprimento da rabiola em laços (curta 14, média 22, longa 30).</summary>
        public void ComprimentoRabiola(int lacos) { rabiola.Comprimento(lacos); lacosInteiros = rabiola.Lacos; }
        int lacosInteiros = -1;
        /// <summary>07/12/2026 (item 12): fração da rabiola que sobrou (1 = inteira). A estabilidade acompanha (<see cref="EstabilidadeEf"/>).</summary>
        public float FracaoRabiola => lacosInteiros > 0 ? Mathf.Clamp01(rabiola.Lacos / (float)lacosInteiros) : 1f;
        /// <summary>07/12/2026 (item 12): estabilidade com a rabiola que sobrou: sem rabiola fica 35% (a pipa roda mais).</summary>
        float EstabilidadeEf => tail ? stability * Mathf.Lerp(0.35f, 1f, FracaoRabiola) : stability;
        /// <summary>07/12/2026 (item 12): pontos da rabiola de laços (0 = sem rabiola visível; a cauda dos modelos é a CaudaFisica).</summary>
        public int PontosRabiola(Vector3[] dst) => tail && (Active || state == EstadoPipa.Cortada) ? rabiola.Pontos(dst) : 0;
        /// <summary>07/12/2026 (item 12): uma linha encostou na rabiola no ponto <paramref name="idx"/>: corta ali. Devolve se cortou.</summary>
        public bool CortarRabiola(int idx)
        {
            if (lacosInteiros < 0) lacosInteiros = rabiola.Lacos;
            bool ok = rabiola.CortarEm(idx);
            if (ok) RabiolaCortes++;
            return ok;
        }
        /// <summary>07/12/2026: quantas vezes a rabiola desta pipa foi cortada (diagnóstico/teste).</summary>
        public int RabiolaCortes { get; private set; }"""),
("""                heading -= Tri.Wrap(heading) * stability * (0.3f + 0.7f * tautNow) * (1f - giroSoltar) * dt;""","""                heading -= Tri.Wrap(heading) * EstabilidadeEf * (0.3f + 0.7f * tautNow) * (1f - giroSoltar) * dt;"""),
# relançar = rabiola inteira de novo
("""        public void Lancar(Vector3 hand)
        {
            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)""","""        public void Lancar(Vector3 hand)
        {
            if (lacosInteiros > 0 && rabiola.Lacos < lacosInteiros) rabiola.Comprimento(lacosInteiros);   // 07/12/2026: pipa nova no ar, rabiola inteira
            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)"""),
]

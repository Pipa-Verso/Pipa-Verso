TROCAS = [
("""        float EstabilidadeEf => tail ? stability * Mathf.Lerp(0.35f, 1f, FracaoRabiola) : stability;""","""        float EstabilidadeEf
        {
            get
            {
                if (tail) return stability * Mathf.Lerp(0.35f, 1f, FracaoRabiola);
                var cf = CaudaModelo;   // 07/12/2026: cauda com física da pipa-modelo cortada também tira estabilidade
                return cf != null && cf.Cortes > 0 ? stability * Mathf.Lerp(0.35f, 1f, cf.FracaoRestante) : stability;
            }
        }
        CaudaFisica caudaCache; GameObject caudaDe;
        /// <summary>07/12/2026 (item 12): a cauda com física da pipa-modelo (nula sem modelo/corpo ainda não montado). Guardada por corpo.</summary>
        public CaudaFisica CaudaModelo
        {
            get
            {
                var go = kiteMesh != null ? kiteMesh.gameObject : null;
                if (go != caudaDe) { caudaDe = go; caudaCache = go != null ? PipasModelos.Fisica(go) : null; }
                return caudaCache;
            }
        }
        /// <summary>07/12/2026 (item 12): a linha <paramref name="linha"/> encostou na cauda do modelo? Corta ali (CaudaFisica).</summary>
        public bool CortarCaudaModelo(Vector3[] linha, int nl, float raio)
        {
            if (tail) return false;
            var cf = CaudaModelo;
            if (cf == null || !cf.isActiveAndEnabled || !cf.CortarSeEncostar(linha, nl, raio, out _)) return false;
            RabiolaCortes++;
            return true;
        }"""),
("""            if (lacosInteiros > 0 && rabiola.Lacos < lacosInteiros) rabiola.Comprimento(lacosInteiros);   // 07/12/2026: pipa nova no ar, rabiola inteira""","""            if (lacosInteiros > 0 && rabiola.Lacos < lacosInteiros) rabiola.Comprimento(lacosInteiros);   // 07/12/2026: pipa nova no ar, rabiola inteira
            { var cfl = CaudaModelo; if (cfl != null && cfl.Cortes > 0) cfl.RestaurarCauda(); }"""),
]

TROCAS = [
("""                if (trecho != null) trecho.enabled = visivel;
                TrechoDaLinha();
                if (pipaJogador != null) pipaJogador.ColarNaMao(pontaPunho);
                return;""","""                TrechoPuxada();
                if (pipaJogador != null) pipaJogador.ColarNaMao(pontaPunho);
                return;"""),
("""        void TrechoDaLinha()
        {""","""        /// <summary>
        /// 07/12/2026 (combate de pipa, itens 10 e 16): na puxada a linha sai do carretel no chão, faz o monte de linha solta (a que as
        /// mãos puxaram, <see cref="Pipa.linhaSolta"/>: voltas de ~0,15 m no chão entre o carretel e os pés, uma por 0,9 m de linha), sobe
        /// à mão esquerda e chega à pinça da direita, onde a linha da pipa começa (<see cref="Pipa.ColarNaMao"/>). Nada some: cada metro
        /// puxado aparece no monte; ao enrolar, o monte diminui.
        /// </summary>
        void TrechoPuxada()
        {
            var an = AnimPose;
            if (an == null) return;
            var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var me = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var mEsq = an.GetBoneTransform(HumanBodyBones.LeftHand);
            if (pd == null || pi == null || ind == null) return;
            var pontaPolegar = pd.position + (pd.position - pi.position) * 0.8f;
            pontaPunho = (pontaPolegar + ind.position) * 0.5f;
            if (trecho == null)
            {
                var go = new GameObject("linha_carretel_punho");
                trecho = go.AddComponent<LineRenderer>();
                trecho.useWorldSpace = true;
                trecho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (linhaPipa != null)
            {
                trecho.sharedMaterial = linhaPipa.sharedMaterial; trecho.widthMultiplier = linhaPipa.widthMultiplier;
                trecho.startColor = linhaPipa.startColor; trecho.endColor = linhaPipa.endColor;
            }
            trecho.enabled = visivel;
            var inicio = temSaida ? saidaTambor : chaoPos + Vector3.up * (RaioTambor * Esc);
            float solta = pipaJogador != null ? Mathf.Max(0f, pipaJogador.linhaSolta) : 0f;
            const float RAIO_VOLTA = 0.15f, POR_VOLTA = 0.9f; const int PTS_VOLTA = 10, MAX_VOLTAS = 14;
            int voltas = Mathf.Min(MAX_VOLTAS, Mathf.CeilToInt(solta / POR_VOLTA));
            float ultima = voltas > 0 ? (solta - (voltas - 1) * POR_VOLTA) / POR_VOLTA : 0f;   // fração da volta de cima
            var pes = jogador.transform.position;
            var centro = Vector3.Lerp(chaoPos, pes, 0.45f); centro.y = chaoPos.y - Mathf.Max(0.02f, meiaObj) + 0.004f;
            int max = 1 + MAX_VOLTAS * PTS_VOLTA + 2;
            if (pontosPuxada == null || pontosPuxada.Length != max) pontosPuxada = new Vector3[max];
            int k = 0;
            pontosPuxada[k++] = inicio;
            float giro = Mathf.Atan2(chaoPos.z - centro.z, chaoPos.x - centro.x);
            for (int v = 0; v < voltas; v++)
            {
                float frac = v == voltas - 1 ? Mathf.Clamp01(ultima) : 1f;
                float rv = RAIO_VOLTA * (0.85f + 0.3f * Mathf.Repeat(v * 0.618f, 1f));   // voltas desencontradas (laços soltos)
                for (int i = 1; i <= PTS_VOLTA; i++)
                {
                    float a = giro + 2f * Mathf.PI * frac * i / PTS_VOLTA + v * 0.9f;
                    pontosPuxada[k++] = centro + new Vector3(Mathf.Cos(a) * rv, 0.003f * v, Mathf.Sin(a) * rv);
                }
            }
            pontosPuxada[k++] = me != null ? me.position : (mEsq != null ? mEsq.position : pontaPunho);
            pontosPuxada[k++] = pontaPunho;
            if (trecho.positionCount != k) trecho.positionCount = k;
            for (int i = 0; i < k; i++) trecho.SetPosition(i, pontosPuxada[i]);
        }
        Vector3[] pontosPuxada;

        void TrechoDaLinha()
        {"""),
]

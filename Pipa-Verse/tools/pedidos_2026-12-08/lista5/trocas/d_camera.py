TROCAS = [
("""        Vector2 PipaNaTela3P(float p, Vector3 pivot, Vector3 pipa, bool comPipa)
        {""",
"""        Vector2 PipaNaTela3P(float p, Vector3 pivot, Vector3 pipa, bool comPipa, float distUsar = -1f)
        {"""),
("""            var C = pivot + dir * Mathf.Max(0.05f, distAtual);""",
"""            var C = pivot + dir * Mathf.Max(0.05f, distUsar > 0f ? distUsar : distAtual);"""),
("""        void FaixaPitchPipa(Vector3 feet, Vector3 pipa, float margem, out float pCima, out float pBaixo)
        {""",
"""        void FaixaPitchPipa(Vector3 feet, Vector3 pipa, float margem, out float pCima, out float pBaixo, float distUsar = -1f)
        {"""),
("""            if (PipaNaTela3P(lo, pivot, pipa, true).y <= m) pCima = lo;
            else if (PipaNaTela3P(hi, pivot, pipa, true).y > m) pCima = hi;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true).y <= m) b = c; else a = c; }
                pCima = b;
            }
            // pBaixo: y(p) ≥ −m
            if (PipaNaTela3P(hi, pivot, pipa, true).y >= -m) pBaixo = hi;
            else if (PipaNaTela3P(lo, pivot, pipa, true).y < -m) pBaixo = lo;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true).y >= -m) a = c; else b = c; }
                pBaixo = a;
            }""",
"""            float du = distUsar;
            if (PipaNaTela3P(lo, pivot, pipa, true, du).y <= m) pCima = lo;
            else if (PipaNaTela3P(hi, pivot, pipa, true, du).y > m) pCima = hi;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true, du).y <= m) b = c; else a = c; }
                pCima = b;
            }
            // pBaixo: y(p) ≥ −m
            if (PipaNaTela3P(hi, pivot, pipa, true, du).y >= -m) pBaixo = hi;
            else if (PipaNaTela3P(lo, pivot, pipa, true, du).y < -m) pBaixo = lo;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true, du).y >= -m) a = c; else b = c; }
                pBaixo = a;
            }"""),
("""                FaixaPitchPipa(feet, focus.Value, margemDuraPipa3P, out float pCimaD, out float pBaixoD);
                pitch = Mathf.Clamp(pitch, pCimaD, Mathf.Max(pCimaD, pBaixoD));
                LimitarPitch();""",
"""                FaixaPitchPipa(feet, focus.Value, margemDuraPipa3P, out float pCimaD, out float pBaixoD);
                pitch = Mathf.Clamp(pitch, pCimaD, Mathf.Max(pCimaD, pBaixoD));
                LimitarPitch();
                // 08/12/2026 (Eduardo, vídeo 09.52.06: "estou na câmera de terceira pessoa, não está mostrando o meu personagem"): com a pipa
                // alta a faixa acima levava o olhar para cima e o personagem saía por baixo. Agora o personagem (pés) fica SEMPRE no quadro
                // (pitch ≤ PitchMaxJogador3P); quando pipa e personagem não cabem juntos, a câmera recua (até distMaxPipa3P) até caberem.
                float alvoDist = distancia;
                for (float dd = distancia; dd <= distMaxPipa3P + 0.01f; dd += 1f)
                {
                    alvoDist = dd;
                    FaixaPitchPipa(feet, focus.Value, margemDuraPipa3P, out float pcT, out _, dd);
                    if (pcT <= PitchMaxJogador3P(feet, dd)) break;
                }
                float d0p = distPipa3P < distancia ? distancia : distPipa3P;
                distPipa3P = Mathf.MoveTowards(d0p, alvoDist, dt * (alvoDist > d0p ? 30f : 6f));   // recua rápido (recolher traz a pipa para cima da cabeça), volta devagar
                float pJog = PitchMaxJogador3P(feet, Mathf.Max(distAtual, 0.05f));
                if (pitch > pJog) pitch = pJog;
                PitchJogador3P = pJog;"""),
("""            float dist = distancia;
            float back = Mathf.Cos(elev) * dist;""",
"""            if (!focus.HasValue || primeiraPessoa) distPipa3P = distancia;   // 08/12/2026: sem pipa no ar volta à distância de sempre
            float dist = Mathf.Max(distancia, distPipa3P);
            float back = Mathf.Cos(elev) * dist;"""),
("""        float ombroUltimo = 0.55f;
""",
"""        float ombroUltimo = 0.55f;
        /// <summary>08/12/2026 (item 3a): fração do meio-campo vertical até onde os pés do personagem podem descer na tela (abaixo disso
        /// a câmera não sobe mais o olhar).</summary>
        public float margemJogador3P = 0.85f;
        /// <summary>08/12/2026 (item 3a): distância máxima (m) que a câmera recua para a pipa alta e o personagem caberem juntos.</summary>
        public float distMaxPipa3P = 26f;
        float distPipa3P;
        /// <summary>08/12/2026 (item 3a): maior pitch com os pés do personagem dentro do quadro neste quadro (diagnóstico).</summary>
        public float PitchJogador3P { get; private set; }
        /// <summary>Distância que a câmera está usando com a pipa no ar (diagnóstico).</summary>
        public float DistPipa3P => Mathf.Max(distancia, distPipa3P);

        /// <summary>
        /// 08/12/2026 (item 3a): maior pitch da 3ª pessoa com os pés do personagem a no mínimo −<see cref="margemJogador3P"/> do
        /// meio-campo (dentro do quadro), com a câmera a <paramref name="distUsar"/> m. Subir o olhar desce o personagem na tela
        /// (bissecção, 16 passos, como a faixa da pipa).
        /// </summary>
        float PitchMaxJogador3P(Vector3 feet, float distUsar)
        {
            var pivot = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z) + Direita() * ombroUltimo;
            var pes = feet + Vector3.up * 0.1f;
            float m = Mathf.Clamp(margemJogador3P, 0.1f, 0.98f);
            float lo = -0.75f, hi = Mathf.Clamp(pitchMaxPipa3P, lo, 1.2f);
            if (PipaNaTela3P(hi, pivot, pes, true, distUsar).y >= -m) return hi;
            if (PipaNaTela3P(lo, pivot, pes, true, distUsar).y < -m) return lo;
            float a = lo, b = hi;
            for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pes, true, distUsar).y >= -m) a = c; else b = c; }
            return a;
        }
"""),
]

# -*- coding: utf-8 -*-
# T26 b19 (24/11/2026): trechos do LAÇO da rabiola, copiados SEM ALTERAÇÃO do b18/aplicar.py (3 de Pipa.cs + as funções novas do
# ParedeCauda em PipaParede.cs). Foi a parte do b18 que deu 0/0 mm nos casos C. Nenhum trecho da fita (CaudaFisica) vem daqui.
# Gerado por cópia de texto (b18/aplicar.py, do 1º E.append(("Pipa" até o bloco da CaudaFisica, e o E.append(("Parede").
E = []

E.append(("Pipa",
"""            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, Mathf.Max(FOLGA_PAREDE, espLaco + 0.01f), 0.3f);   // 23/11: raio = meia-espessura do laço + 1 cm""",
"""            bool pertoR = ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, Mathf.Max(FOLGA_PAREDE, espLaco + 0.01f), 0.3f);   // 23/11: raio = meia-espessura do laço + 1 cm"""))
E.append(("Pipa",
"""                var axisZ = Tri.Cruz(axisX, axisY);
                bows[i - 1].position = points[i];
                // o plástico tremula no vento
                float trem = (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;
                bows[i - 1].rotation = Quaternion.AngleAxis(trem, axisY) * Quaternion.LookRotation(axisZ, axisY);""",
"""                var axisZ = Tri.Cruz(axisX, axisY);
                // 23/11/2026 (T26 b18): laço com cenário ao alcance da malha dele: não tremula e é conferido vértice a vértice
                bool junto = pertoR && (presoIdx <= 0 || i <= fim) && Physics.CheckSphere(points[i], RaioLaco(bows[i - 1]), Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                // o plástico tremula no vento
                float trem = junto ? 0f : (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;
                var rotL = Quaternion.AngleAxis(trem, axisY) * Quaternion.LookRotation(axisZ, axisY);
                // o laço inteiro (vértices extremos da malha, na rotação final) fica fora do cenário: o ponto sai pela normal; se não
                // há para onde sair (fresta, quina fechada), o laço gira em volta da linha até caber
                var posL = points[i];
                if (!junto) limpoT[i] = 0f;
                else if (limpoT[i] > 0f && tempo - limpoT[i] < 0.5f && (points[i] - limpoP[i]).sqrMagnitude < 2.5e-7f && Quaternion.Angle(rotL, limpoR[i]) < 0.3f)
                { posL = limpoP[i]; rotL = limpoR[i]; }   // parado (menos de 0,5 mm e 0,3°) no lugar conferido há menos de 0,5 s: fica nele
                else
                {
                    var am = AmostrasLaco(bows[i - 1]); var escL = bows[i - 1].lossyScale;
                    var c0 = points[i]; var c1 = ParedeCauda.AmostrasFora(c0, rotL, escL, am, points[i - 1], 0.0015f, out float resto);
                    for (int g = 1; g <= 6 && resto > 0f; g++)
                        for (int sg = -1; sg <= 1 && resto > 0f; sg += 2)
                        {
                            var rot2 = Quaternion.AngleAxis(sg * g * 15f, axisY) * rotL;
                            var c2 = ParedeCauda.AmostrasFora(c0, rot2, escL, am, points[i - 1], 0.0015f, out float r2);
                            if (r2 < resto) { resto = r2; c1 = c2; rotL = rot2; }
                        }
                    if (c1 != c0) { prev[i] = Vector3.Lerp(prev[i] + (c1 - c0), c1, 0.8f); points[i] = c1; okR[i] = c1; obj.SetPosition(i, c1); }   // atrito: não acumula queda
                    posL = points[i]; limpoP[i] = posL; limpoR[i] = rotL; limpoT[i] = resto <= 0f ? tempo : 0f;
                }
                bows[i - 1].position = posL;
                bows[i - 1].rotation = rotL;"""))
E.append(("Pipa",
"""        void MedirLaco()
        {""",
"""        /// <summary>23/11/2026 (T26 b18): lugar e rotação em que o laço i foi conferido inteiro fora do cenário, e quando (0 = não conferido).</summary>
        readonly Vector3[] limpoP = new Vector3[N]; readonly Quaternion[] limpoR = new Quaternion[N]; readonly float[] limpoT = new float[N];
        static Vector3[] amostrasLaco; static float raioLaco;
        /// <summary>23/11/2026 (T26 b18): os vértices da malha do laço (espaço local; todos, sem repetir), 1 vez para todas as rabiolas.</summary>
        static Vector3[] AmostrasLaco(Transform bow)
        {
            if (amostrasLaco != null) return amostrasLaco;
            var mf = bow != null ? bow.GetComponent<MeshFilter>() : null;
            amostrasLaco = ParedeCauda.Amostras(mf != null ? mf.sharedMesh : null);
            raioLaco = 0f; foreach (var a in amostrasLaco) raioLaco = Mathf.Max(raioLaco, a.magnitude);
            return amostrasLaco;
        }
        /// <summary>23/11/2026 (T26 b18): alcance (m, no mundo) do vértice mais distante do laço + 5 mm.</summary>
        static float RaioLaco(Transform bow)
        {
            AmostrasLaco(bow); var e = bow.lossyScale;
            return raioLaco * Mathf.Max(Mathf.Abs(e.x), Mathf.Max(Mathf.Abs(e.y), Mathf.Abs(e.z))) + 0.005f;
        }

        void MedirLaco()
        {"""))

E.append(("Parede",
"""        static readonly Vector3[] DIRS = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };""",
"""        static readonly Vector3[] DIRS = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        static Vector3[] dirs26;
        /// <summary>23/11/2026 (T26 b18): as 26 direções do cubo (6 faces, 12 arestas, 8 cantos), normalizadas.</summary>
        public static Vector3[] Dirs26
        {
            get
            {
                if (dirs26 != null) return dirs26;
                var l = new System.Collections.Generic.List<Vector3>();
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized);
                return dirs26 = l.ToArray();
            }
        }

        static readonly System.Collections.Generic.Dictionary<int, Vector3[]> dirsCache = new System.Collections.Generic.Dictionary<int, Vector3[]>();
        /// <summary>23/11/2026 (T26 b18): <paramref name="n"/> direções espalhadas na esfera (espiral de Fibonacci) + as 26 do cubo. Com 1200,
        /// o vértice extremo em qualquer direção fica a menos de 0,3 mm do extremo de uma destas num laço de 14 cm de alcance.</summary>
        public static Vector3[] Dirs(int n)
        {
            if (dirsCache.TryGetValue(n, out var l)) return l;
            l = new Vector3[n + 26]; float ga = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++) { float y = 1f - 2f * (i + 0.5f) / n; float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); float a = ga * i; l[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            var D = Dirs26; for (int i = 0; i < 26; i++) l[n + i] = D[i];
            dirsCache[n] = l; return l;
        }
        public static Vector3[] DirsN => Dirs(1200);

        /// <summary>23/11/2026 (T26 b18): vértices extremos de <paramref name="m"/> em ~1200 direções (sem malha legível: 8 cantos da caixa).</summary>
        public static Vector3[] Extremos(Mesh m)
        {
            if (m == null) return new Vector3[0];
            var b = m.bounds; var l = new System.Collections.Generic.List<Vector3>();
            if (!m.isReadable)
            {
                for (int q = 0; q < 8; q++) l.Add(new Vector3((q & 1) == 0 ? b.min.x : b.max.x, (q & 2) == 0 ? b.min.y : b.max.y, (q & 4) == 0 ? b.min.z : b.max.z));
                return l.ToArray();
            }
            var v = m.vertices; var D = DirsN; var ja = new System.Collections.Generic.HashSet<int>();
            for (int d = 0; d < D.Length; d++)
            {
                float mx = float.MinValue; int bi = -1;
                for (int i = 0; i < v.Length; i++) { float s = Vector3.Dot(v[i] - b.center, D[d]); if (s > mx) { mx = s; bi = i; } }
                if (bi >= 0 && ja.Add(bi)) l.Add(v[bi]);
            }
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): o que conferir numa peça rígida pequena (laço): TODOS os vértices, sem repetir (os extremos
        /// sozinhos não veem a quina que entra pelo meio da asa); malha grande (> 400 vértices) ou ilegível: só os extremos.</summary>
        public static Vector3[] Amostras(Mesh m)
        {
            if (m == null) return new Vector3[0];
            if (!m.isReadable || m.vertexCount > 400) return Extremos(m);
            var ja = new System.Collections.Generic.HashSet<Vector3>(); var l = new System.Collections.Generic.List<Vector3>();
            foreach (var v in m.vertices) if (ja.Add(v)) l.Add(v);
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): a amostra que mais entrou no cenário (m; 0 = nenhuma) e a normal por onde sair. Mesma conta
        /// da prova: raio do centro ao vértice; profundidade = (ponto batido − vértice)·normal.</summary>
        static float PiorAmostra(Vector3 p, Quaternion R, Vector3 esc, Vector3[] am, int mask, out Vector3 nP)
        {
            float pior = 0f; nP = Vector3.zero;
            for (int s = 0; s < am.Length; s++)
            {
                var w = p + R * Vector3.Scale(esc, am[s]);
                if (!Physics.Linecast(p, w, out var h, mask, QueryTriggerInteraction.Ignore)) continue;
                float prof = Vector3.Dot(h.point - w, h.normal);
                if (prof > pior) { pior = prof; nP = h.normal; }
            }
            return pior;
        }

        /// <summary>
        /// 23/11/2026 (T26 b18): centro <paramref name="c"/> de uma peça sólida (laço/fita) com rotação <paramref name="R"/> e escala
        /// <paramref name="esc"/>: cada amostra (vértice extremo, espaço local) ligada ao centro por Linecast; a que cruza o cenário empurra
        /// o centro pela normal o que passou + <paramref name="margem"/> (até 8 voltas: quina = 2 superfícies). Só anda para um lugar se o
        /// trecho de <paramref name="cima"/> até ele não cruza nada e ele está livre. Devolve o centro (igual a <paramref name="c"/> se
        /// nada entrou ou não deu para melhorar) e, em <paramref name="resto"/>, o quanto a pior amostra AINDA entra no lugar devolvido
        /// (0 = a peça inteira está fora).
        /// </summary>
        public static Vector3 AmostrasFora(Vector3 c, Quaternion R, Vector3 esc, Vector3[] am, Vector3 cima, float margem, out float resto)
        {
            resto = 0f;
            if (am == null || am.Length == 0) return c;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float pior0 = PiorAmostra(c, R, esc, am, mask, out var nP);
            if (pior0 <= 0f) return c;
            var p = c; float pior = pior0;
            for (int it = 0; it < 8 && pior > 0f; it++)
            {
                var q = p + nP * (pior + margem);
                if (Physics.Linecast(cima, q, mask, QT) || Physics.CheckSphere(q, 0.003f, mask, QT)) break;   // não há para onde sair por aqui
                p = q; pior = PiorAmostra(p, R, esc, am, mask, out nP);
            }
            if (pior >= pior0) { resto = pior0; return c; }
            resto = pior; return p;
        }"""))

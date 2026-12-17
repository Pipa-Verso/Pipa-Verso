using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>Acessório 3D (pasta "Objetos dos npcs"): boné/chapéu na cabeça ou mochila nas costas.</summary>
    [System.Serializable]
    public class AcessorioDef
    {
        public string id;
        public string nome;
        /// <summary>"cabeca" ou "costas"</summary>
        public string tipo;
        public GameObject prefab;
        /// <summary>giro (graus) para a frente do modelo ficar em +Z (medido em cada modelo)</summary>
        public float giro;
        /// <summary>largura em relação à cabeça (chapéus) ou altura em relação ao tronco (mochilas)</summary>
        public float escala = 1f;
    }

    /// <summary>
    /// Veste acessórios em qualquer personagem: mede a cabeça e o tronco na
    /// própria malha (pose atual) e ajusta tamanho e posição do modelo.
    /// </summary>
    public static class Vestuario
    {
        struct Medida
        {
            public Vector3 min, max;
            public int n;
        }

        static Medida Medir(Transform personagem, System.Func<Vector3, bool> filtro)
        {
            var med = new Medida { min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue };
            foreach (var smr in personagem.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                smr.BakeMesh(mesh, true);
                var m = smr.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (!filtro(w)) continue;
                    med.min = Vector3.Min(med.min, w);
                    med.max = Vector3.Max(med.max, w);
                    med.n++;
                }
                Object.Destroy(mesh);
            }
            return med;
        }

        /// <summary>Vértices (mundo) da malha deformada do corpo, na pose atual.</summary>
        static System.Collections.Generic.List<Vector3> Vertices(Transform personagem)
        {
            var l = new System.Collections.Generic.List<Vector3>();
            var mesh = new Mesh();
            foreach (var smr in personagem.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                // roupa vestida conta: a mochila apoia sobre a camiseta, não sobre a pele
                smr.BakeMesh(mesh, true);
                var m = smr.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices) l.Add(m.MultiplyPoint3x4(v));
            }
            Object.Destroy(mesh);
            return l;
        }

        struct MedidaCopa { public float largura, topo, borda; public Vector3 centro; public System.Collections.Generic.List<Vector3> vs; }

        /// <summary>
        /// Copa de um chapéu/boné (no espaço do suporte, escala 1): largura lado a lado na faixa
        /// do meio da altura (acima da aba, que no boné vai para a frente e no bucket em volta),
        /// altura do topo e da borda de baixo da copa.
        /// </summary>
        static MedidaCopa Copa(Transform chapeu, Transform suporte)
        {
            var vs = new System.Collections.Generic.List<Vector3>();
            foreach (var mf in chapeu.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var m = suporte.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) vs.Add(m.MultiplyPoint3x4(v));
            }
            var r = new MedidaCopa { vs = vs };
            if (vs.Count == 0) { var b = Limites(chapeu.gameObject); r.largura = Mathf.Min(b.size.x, b.size.z); r.topo = b.size.y * 0.5f; r.borda = -b.size.y * 0.5f; return r; }
            float yMin = float.MaxValue, yMax = float.MinValue;
            foreach (var v in vs) { yMin = Mathf.Min(yMin, v.y); yMax = Mathf.Max(yMax, v.y); }
            float h = yMax - yMin;
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (var v in vs)
                if (v.y > yMin + h * 0.3f && v.y < yMin + h * 0.6f)
                {
                    xMin = Mathf.Min(xMin, v.x); xMax = Mathf.Max(xMax, v.x);
                    zMin = Mathf.Min(zMin, v.z); zMax = Mathf.Max(zMax, v.z);
                }
            r.largura = xMax > xMin ? xMax - xMin : h;
            // centro da copa (a aba desloca o centro da caixa para a frente)
            r.centro = xMax > xMin ? new Vector3((xMin + xMax) * 0.5f, 0f, (zMin + zMax) * 0.5f) : Vector3.zero;
            r.topo = yMax;
            r.borda = yMin; // ponto mais baixo (ponta da aba ou borda): não pode cobrir os olhos
            return r;
        }

        /// <summary>
        /// Perfil da copa em fatias de altura (espaço do chapéu, escala 1, em relação ao centro da
        /// copa): raio para os lados, para a frente e para trás em cada fatia. Serve para checar se
        /// algum ponto do crânio fura o chapéu.
        /// </summary>
        class PerfilCopa
        {
            const int N = 20;
            readonly float[] lado = new float[N], frenteR = new float[N], tras = new float[N];
            readonly float y0, y1;
            // 20/10/2026 (aba estourada): raio da copa SÓ da parte de cima, medido antes do preenchimento abaixo.
            // O preenchimento corre fatia por fatia sobre o próprio vetor e arrasta o raio da aba (fatias de
            // baixo) até o topo: no boné NY a "copa" ficava com 17 cm para a frente (é a aba) e quase toda a
            // aba era tratada como copa — moldada contra a testa e rasgada na emenda com a ponta.
            readonly float rlCopa, rfCopa, rtCopa;

            public PerfilCopa(MedidaCopa c)
            {
                y0 = c.borda; y1 = c.topo;
                if (c.vs == null) return;
                foreach (var v in c.vs)
                {
                    int i = Fatia(v.y);
                    float x = Mathf.Abs(v.x - c.centro.x), z = v.z - c.centro.z;
                    lado[i] = Mathf.Max(lado[i], x);
                    if (z >= 0f) frenteR[i] = Mathf.Max(frenteR[i], z); else tras[i] = Mathf.Max(tras[i], -z);
                }
                for (int i = N / 3; i < N; i++) { rlCopa = Mathf.Max(rlCopa, lado[i]); rfCopa = Mathf.Max(rfCopa, frenteR[i]); rtCopa = Mathf.Max(rtCopa, tras[i]); }
                // abertura do fecho (atrás, embaixo) e fatias vazias: usa a fatia vizinha maior
                for (int i = 0; i < N; i++)
                {
                    float vizL = 0f, vizF = 0f, vizT = 0f;
                    for (int k = Mathf.Max(0, i - 2); k <= Mathf.Min(N - 1, i + 2); k++) { vizL = Mathf.Max(vizL, lado[k]); vizF = Mathf.Max(vizF, frenteR[k]); vizT = Mathf.Max(vizT, tras[k]); }
                    if (lado[i] < vizL * 0.8f) lado[i] = vizL;
                    if (frenteR[i] < vizF * 0.8f) frenteR[i] = vizF;
                    if (tras[i] < vizT * 0.8f || i < N / 4) tras[i] = Mathf.Max(tras[i], vizT);
                }
            }

            int Fatia(float y) => Mathf.Clamp((int)((y - y0) / Mathf.Max(1e-5f, y1 - y0) * N), 0, N - 1);

            /// <summary>Vértice (espaço do chapéu) que sai para fora da copa: é aba (rígida).</summary>
            public bool EhAba(Vector3 v, Vector3 centro)
            {
                float x = v.x - centro.x, z = v.z - centro.z;
                // raio da copa: o maior da parte de cima (acima da aba), na direção do vértice
                // 20/10/2026: medido sem o preenchimento (que trazia o raio da aba para cima)
                float rl = rlCopa, rf = rfCopa, rt = rtCopa;
                float rz = z >= 0f ? rf : rt;
                if (rl < 1e-5f || rz < 1e-5f) return false;
                return Mathf.Sqrt(x * x / (rl * rl) + z * z / (rz * rz)) > 1.12f;
            }

            /// <summary>Fator de escala (lateral/profundidade) para todo o crânio caber dentro da copa com folga.</summary>
            public float EscalaNecessaria(System.Collections.Generic.List<Vector3> cranio, float s, float sy, float y, float folga)
            {
                float precisa = 1f;
                foreach (var p in cranio)
                {
                    float yc = (p.y - y) / sy;
                    if (yc < y0 || yc > y1) continue;
                    int i = Fatia(yc);
                    float rx = lado[i] * s, rz = (p.z >= 0f ? frenteR[i] : tras[i]) * s;
                    if (rx < 1e-4f || rz < 1e-4f) continue;
                    float q = Mathf.Sqrt((p.x * p.x) / (rx * rx) + (p.z * p.z) / (rz * rz));
                    float dist = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                    // com folga de alguns mm além da superfície
                    float qf = q * (dist + folga) / Mathf.Max(1e-4f, dist);
                    if (qf > precisa) precisa = qf;
                }
                return Mathf.Min(precisa, 1.6f);
            }
        }

        const int CamadaTemp = 31;

        /// <summary>Colisão temporária com a malha deformada do corpo (pose atual), só para raios.</summary>
        static GameObject ColisorDoCorpo(Transform personagem)
        {
            var raiz = new GameObject("corpo_temp");
            foreach (var smr in personagem.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                var m = new Mesh();
                smr.BakeMesh(m, true);
                var go = new GameObject("parte") { layer = CamadaTemp };
                go.transform.SetParent(raiz.transform, false);
                go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                go.AddComponent<MeshCollider>().sharedMesh = m;
            }
            Physics.SyncTransforms();
            return raiz;
        }

        static void DestruirColisor(GameObject g)
        {
            foreach (var mc in g.GetComponentsInChildren<MeshCollider>()) Object.Destroy(mc.sharedMesh);
            Object.Destroy(g);
        }

        /// <summary>
        /// Tecido do chapéu moldado ao crânio (como o Shrinkwrap do Blender, com espessura): grade
        /// de direções em volta do centro do crânio; em cada uma, um raio acha a cabeça e a camada
        /// mais interna da copa; todos os vértices daquela direção andam juntos (a espessura do
        /// tecido se mantém) até a camada interna ficar 5 mm fora da cabeça, com no máximo 1,2 cm
        /// de folga. A grade é suavizada (sem facetas). A aba é rígida e acompanha a costura com a copa
        /// (20/10/2026: antes acompanhava só a borda da frente e rasgava na emenda).
        /// </summary>
        static void MoldarChapeu(Transform chapeu, Transform suporte, MedidaCopa copa, PerfilCopa perfil, Vector3 c, Vector3 frente, Vector3 lado, Transform personagem)
        {
            const int NL = 16, NA = 10; // volta × altura
            const float espessura = 0.005f, folgaMax = 0.012f;
            var col = ColisorDoCorpo(personagem);
            try
            {
                var malhas = new System.Collections.Generic.List<(MeshFilter mf, Vector3[] w, bool[] aba)>();
                var rMin = new float[NL, NA];
                for (int a = 0; a < NL; a++) for (int b = 0; b < NA; b++) rMin[a, b] = float.MaxValue;
                foreach (var mf in chapeu.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    var vs = mf.sharedMesh.vertices;
                    var w = new Vector3[vs.Length];
                    var aba = new bool[vs.Length];
                    var m = mf.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        w[i] = m.MultiplyPoint3x4(vs[i]);
                        aba[i] = perfil.EhAba(suporte.InverseTransformPoint(w[i]), copa.centro);
                        if (aba[i]) continue;
                        Celula(w[i] - c, frente, lado, NL, NA, out int ia, out int ib, out float r);
                        if (r < rMin[ia, ib]) rMin[ia, ib] = r;
                    }
                    malhas.Add((mf, w, aba));
                }
                // quanto cada direção precisa andar (+ para fora, − para dentro)
                var delta = new float[NL, NA];
                var tem = new bool[NL, NA];
                var minimo = new float[NL, NA]; // o que evita furar (não pode ser suavizado para baixo)
                for (int a = 0; a < NL; a++)
                    for (int b = 0; b < NA; b++)
                    {
                        if (rMin[a, b] == float.MaxValue) continue;
                        var dir = Direcao(a, b, NL, NA, frente, lado);
                        if (!Physics.Raycast(c + dir * 0.6f, -dir, out var h, 0.6f, 1 << CamadaTemp, QueryTriggerInteraction.Ignore)) continue;
                        float rCab = 0.6f - h.distance;
                        float alvoMin = rCab + espessura, alvoMax = alvoMin + folgaMax;
                        float r = rMin[a, b];
                        delta[a, b] = r < alvoMin ? alvoMin - r : r > alvoMax ? alvoMax - r : 0f;
                        minimo[a, b] = alvoMin - r;
                        tem[a, b] = true;
                    }
                // suaviza (duas passadas; volta circular), sem nunca ficar abaixo do mínimo
                for (int pass = 0; pass < 2; pass++)
                {
                    var nd = (float[,])delta.Clone();
                    for (int a = 0; a < NL; a++)
                        for (int b = 0; b < NA; b++)
                        {
                            if (!tem[a, b]) continue;
                            float soma = 0f; int n = 0;
                            for (int da = -1; da <= 1; da++)
                                for (int db = -1; db <= 1; db++)
                                {
                                    int aa = (a + da + NL) % NL, bb = b + db;
                                    if (bb < 0 || bb >= NA || !tem[aa, bb]) continue;
                                    soma += delta[aa, bb]; n++;
                                }
                            nd[a, b] = Mathf.Max(minimo[a, b], soma / n);
                        }
                    delta = nd;
                }
                // 20/10/2026 (aba estourada): a aba segue a COSTURA com a copa, não mais um deslocamento único
                // para a frente. Antes a aba inteira andava "frente × média das células da frente com latitude
                // abaixo de −4,5°" — no boné essas células ficam vazias (a aba está acima do centro do crânio),
                // então a aba ficava parada enquanto a copa ao lado andava até 1,2 cm: a emenda rasgava (espinhos
                // na ponta). No bucket a aba de trás andava para a frente enquanto a copa de trás ia para trás.
                // Agora: deslocamento da copa por vértice; cada vértice da aba recebe a média (peso 1/d⁴) dos
                // deslocamentos dos vértices da copa que dividem triângulo com a aba — contínuo na emenda e
                // praticamente rígido ao longo da aba.
                var desl = new System.Collections.Generic.List<Vector3[]>();
                var costuraP = new System.Collections.Generic.List<Vector3>();
                var costuraD = new System.Collections.Generic.List<Vector3>();
                bool temAba = false;
                foreach (var (mf, w, aba) in malhas)
                {
                    var dd = new Vector3[w.Length];
                    for (int i = 0; i < w.Length; i++)
                    {
                        if (aba[i]) { temAba = true; continue; }
                        var d = w[i] - c;
                        dd[i] = d.normalized * Interpolar(delta, tem, d, frente, lado, NL, NA);
                    }
                    desl.Add(dd);
                }
                if (temAba)
                {
                    for (int k = 0; k < malhas.Count; k++)
                    {
                        var (mf, w, aba) = malhas[k];
                        var tri = mf.sharedMesh.triangles;
                        var marcado = new bool[w.Length];
                        for (int t = 0; t + 2 < tri.Length; t += 3)
                        {
                            int i0 = tri[t], i1 = tri[t + 1], i2 = tri[t + 2];
                            bool algum = aba[i0] || aba[i1] || aba[i2], todos = aba[i0] && aba[i1] && aba[i2];
                            if (!algum || todos) continue;
                            foreach (int iv in new[] { i0, i1, i2 })
                                if (!aba[iv] && !marcado[iv]) { marcado[iv] = true; costuraP.Add(w[iv]); costuraD.Add(desl[k][iv]); }
                        }
                    }
                    // aba solta da copa (malha separada): segue a copa inteira
                    if (costuraP.Count == 0)
                        for (int k = 0; k < malhas.Count; k++)
                            for (int i = 0; i < malhas[k].w.Length; i++)
                                if (!malhas[k].aba[i]) { costuraP.Add(malhas[k].w[i]); costuraD.Add(desl[k][i]); }
                    // limite de custo (só no vestir): no máximo ~512 pontos de costura
                    int passo = Mathf.Max(1, costuraP.Count / 512);
                    for (int k = 0; k < malhas.Count; k++)
                    {
                        var (mf, w, aba) = malhas[k];
                        for (int i = 0; i < w.Length; i++)
                        {
                            if (!aba[i]) continue;
                            Vector3 soma = Vector3.zero; float peso = 0f;
                            for (int j = 0; j < costuraP.Count; j += passo)
                            {
                                float d2 = (w[i] - costuraP[j]).sqrMagnitude + 1e-8f;
                                float pj = 1f / (d2 * d2);
                                soma += costuraD[j] * pj; peso += pj;
                            }
                            desl[k][i] = peso > 0f ? soma / peso : Vector3.zero;
                        }
                    }
                }
                for (int k = 0; k < malhas.Count; k++)
                {
                    var (mf, w, aba) = malhas[k];
                    var malha = Object.Instantiate(mf.sharedMesh);
                    var vs = malha.vertices;
                    var inv = mf.transform.worldToLocalMatrix;
                    for (int i = 0; i < vs.Length; i++)
                        vs[i] = inv.MultiplyPoint3x4(w[i] + desl[k][i]);
                    malha.vertices = vs;
                    malha.RecalculateNormals();
                    malha.RecalculateBounds();
                    mf.sharedMesh = malha;
                }
            }
            finally { DestruirColisor(col); }
        }

        static void Celula(Vector3 d, Vector3 frente, Vector3 lado, int nl, int na, out int ia, out int ib, out float r)
        {
            r = d.magnitude;
            var n = r > 1e-5f ? d / r : Vector3.up;
            float lon = Mathf.Atan2(Vector3.Dot(n, lado), Vector3.Dot(n, frente)); // −π..π
            float lat = Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f));                      // −π/2..π/2
            ia = ((int)Mathf.Floor((lon + Mathf.PI) / (2f * Mathf.PI) * nl) % nl + nl) % nl;
            ib = Mathf.Clamp((int)((lat + Mathf.PI * 0.25f) / (Mathf.PI * 0.75f) * na), 0, na - 1); // de −45° a +90°
        }

        static Vector3 Direcao(int a, int b, int nl, int na, Vector3 frente, Vector3 lado)
        {
            float lon = (a + 0.5f) / nl * 2f * Mathf.PI - Mathf.PI;
            float lat = (b + 0.5f) / na * Mathf.PI * 0.75f - Mathf.PI * 0.25f;
            return ((frente * Mathf.Cos(lon) + lado * Mathf.Sin(lon)) * Mathf.Cos(lat) + Vector3.up * Mathf.Sin(lat)).normalized;
        }

        /// <summary>Deslocamento da grade na direção de <paramref name="d"/> (bilinear, volta circular).</summary>
        static float Interpolar(float[,] g, bool[,] tem, Vector3 d, Vector3 frente, Vector3 lado, int nl, int na)
        {
            var n = d.normalized;
            float lon = Mathf.Atan2(Vector3.Dot(n, lado), Vector3.Dot(n, frente));
            float lat = Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f));
            float fa = (lon + Mathf.PI) / (2f * Mathf.PI) * nl - 0.5f;
            float fb = Mathf.Clamp((lat + Mathf.PI * 0.25f) / (Mathf.PI * 0.75f) * na - 0.5f, 0f, na - 1f);
            int a0 = (int)Mathf.Floor(fa), b0 = (int)Mathf.Floor(fb);
            float ta = fa - a0, tb = fb - b0;
            float soma = 0f, peso = 0f;
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < 2; k++)
                {
                    int aa = ((a0 + i) % nl + nl) % nl, bb = Mathf.Min(b0 + k, na - 1);
                    if (!tem[aa, bb]) continue;
                    float w = (i == 0 ? 1f - ta : ta) * (k == 0 ? 1f - tb : tb);
                    soma += g[aa, bb] * w; peso += w;
                }
            return peso > 1e-5f ? soma / peso : 0f;
        }

        /// <summary>
        /// Painel das costas e alças da mochila moldados às costas: grade (lado × altura) na face
        /// que encosta; em cada célula, um raio acha as costas e o ponto da mochila mais próximo
        /// delas; os vértices perto dessa face andam até encostar (4 mm), com peso que some até 40%
        /// da profundidade (o corpo da mochila não deforma). Sem atravessar nem flutuar.
        /// </summary>
        static void MoldarMochila(Transform mochila, Vector3 frente, Vector3 lado, Transform personagem)
        {
            const int NX = 8, NY = 10;
            var col = ColisorDoCorpo(personagem);
            try
            {
                var todos = new System.Collections.Generic.List<(MeshFilter mf, Vector3[] w)>();
                float lMin = float.MaxValue, lMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue, fMin = float.MaxValue, fMax = float.MinValue;
                foreach (var mf in mochila.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    var vs = mf.sharedMesh.vertices; var m = mf.transform.localToWorldMatrix;
                    var w = new Vector3[vs.Length];
                    for (int i = 0; i < vs.Length; i++)
                    {
                        w[i] = m.MultiplyPoint3x4(vs[i]);
                        float l = Vector3.Dot(w[i], lado), f = Vector3.Dot(w[i], frente);
                        lMin = Mathf.Min(lMin, l); lMax = Mathf.Max(lMax, l);
                        yMin = Mathf.Min(yMin, w[i].y); yMax = Mathf.Max(yMax, w[i].y);
                        fMin = Mathf.Min(fMin, f); fMax = Mathf.Max(fMax, f);
                    }
                    todos.Add((mf, w));
                }
                if (todos.Count == 0) return;
                float prof = Mathf.Max(0.01f, fMax - fMin);
                int CX(Vector3 p) => Mathf.Clamp((int)((Vector3.Dot(p, lado) - lMin) / Mathf.Max(1e-4f, lMax - lMin) * NX), 0, NX - 1);
                int CY(Vector3 p) => Mathf.Clamp((int)((p.y - yMin) / Mathf.Max(1e-4f, yMax - yMin) * NY), 0, NY - 1);
                // face que encosta = a mais para a frente (lado do corpo), por célula
                var face = new float[NX, NY];
                for (int a = 0; a < NX; a++) for (int b = 0; b < NY; b++) face[a, b] = float.MinValue;
                foreach (var (mf, w) in todos) foreach (var p in w) { int a = CX(p), b = CY(p); face[a, b] = Mathf.Max(face[a, b], Vector3.Dot(p, frente)); }
                var delta = new float[NX, NY];
                var tem = new bool[NX, NY];
                for (int a = 0; a < NX; a++)
                    for (int b = 0; b < NY; b++)
                    {
                        if (face[a, b] == float.MinValue) continue;
                        float l = lMin + (a + 0.5f) / NX * (lMax - lMin), y = yMin + (b + 0.5f) / NY * (yMax - yMin);
                        // atrás da mochila, na linha da célula; raio para a frente (corpo)
                        var origem = lado * l + frente * (fMin - 0.05f);
                        origem.y = y;
                        if (!Physics.Raycast(origem, frente, out var h, prof + 0.4f, 1 << CamadaTemp, QueryTriggerInteraction.Ignore)) continue;
                        delta[a, b] = (Vector3.Dot(h.point, frente) - 0.004f) - face[a, b]; // + aproxima, − afasta
                        tem[a, b] = true;
                    }
                foreach (var (mf, w) in todos)
                {
                    var malha = Object.Instantiate(mf.sharedMesh);
                    var vs = malha.vertices; var inv = mf.transform.worldToLocalMatrix;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        int a = CX(w[i]), b = CY(w[i]);
                        if (!tem[a, b]) continue;
                        // peso: 1 na face das costas, 0 a 40% da profundidade
                        float naFace = (Vector3.Dot(w[i], frente) - (face[a, b] - prof * 0.4f)) / (prof * 0.4f);
                        float peso = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(naFace));
                        vs[i] = inv.MultiplyPoint3x4(w[i] + frente * (delta[a, b] * peso));
                    }
                    malha.vertices = vs;
                    malha.RecalculateNormals();
                    malha.RecalculateBounds();
                    mf.sharedMesh = malha;
                }
            }
            finally { DestruirColisor(col); }
        }


        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Instancia e prende o acessório; devolve o objeto (null se não couber).</summary>
        public static GameObject Vestir(Transform personagem, AcessorioDef def)
        {
            if (def == null || def.prefab == null) return null;
            var frente = personagem.forward;
            frente.y = 0;
            frente.Normalize();
            // modelo normalizado: frente em +Z, centro na origem
            var inst = Object.Instantiate(def.prefab);
            // mantém a rotação própria do modelo (o Sketchfab gira a raiz para Y ficar para cima)
            inst.transform.rotation = Quaternion.Euler(0, def.giro, 0) * def.prefab.transform.rotation;
            inst.transform.position = Vector3.zero;
            inst.transform.localScale = def.prefab.transform.localScale;
            var b0 = Limites(inst);
            var suporte = new GameObject("acessorio_" + def.id).transform;
            suporte.position = Vector3.zero;
            suporte.rotation = Quaternion.identity;
            inst.transform.SetParent(suporte, true);
            inst.transform.position -= b0.center; // centro do modelo na origem do suporte
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                foreach (var c in r.GetComponents<Collider>()) Object.Destroy(c);
            }

            var anim = personagem.GetComponentInChildren<Animator>();
            bool humano = anim != null && anim.isHuman;
            Transform Osso(HumanBodyBones hb, params string[] nomes)
            {
                if (humano) { var t = anim.GetBoneTransform(hb); if (t != null) return t; }
                foreach (var n in nomes) { var t = Tri.Achar(personagem, n); if (t != null) return t; }
                return null;
            }
            var lado = Vector3.Cross(Vector3.up, frente); // direita do personagem
            var corpo = Vertices(personagem);

            if (def.tipo == "cabeca")
            {
                var head = Osso(HumanBodyBones.Head, "Head");
                var pescoco = Osso(HumanBodyBones.Neck, "Neck");
                if (head == null || corpo.Count == 0) { Object.Destroy(suporte.gameObject); return null; }
                // topo do crânio: vértices acima do osso da cabeça, perto do eixo dela
                float topo = float.MinValue;
                foreach (var v in corpo)
                {
                    var d = v - head.position; d.y = 0f;
                    if (v.y > head.position.y - 0.02f && d.sqrMagnitude < 0.25f * 0.25f && v.y > topo) topo = v.y;
                }
                float baseCab = pescoco != null ? pescoco.position.y : head.position.y - 0.1f;
                float alturaCab = topo - baseCab;
                if (alturaCab < 0.08f) { Object.Destroy(suporte.gameObject); return null; }
                // crânio: largura máxima do topo até a testa (acima das orelhas), onde a copa encosta
                float ySobrancelha = topo - alturaCab * 0.33f; // linha das sobrancelhas (medido nos avatares)
                float lMin = float.MaxValue, lMax = float.MinValue, fMin = float.MaxValue, fMax = float.MinValue;
                foreach (var v in corpo)
                {
                    if (v.y < topo - alturaCab * 0.4f) continue;
                    var d = v - head.position;
                    if (new Vector2(d.x, d.z).sqrMagnitude > 0.25f * 0.25f) continue;
                    float l = Vector3.Dot(d, lado), f = Vector3.Dot(d, frente);
                    lMin = Mathf.Min(lMin, l); lMax = Mathf.Max(lMax, l);
                    fMin = Mathf.Min(fMin, f); fMax = Mathf.Max(fMax, f);
                }
                if (lMin == float.MaxValue) { Object.Destroy(suporte.gameObject); return null; }
                float larguraCab = lMax - lMin;
                // copa do chapéu medida na malha dele: faixa do meio da altura (acima da aba)
                var copa = Copa(inst.transform, suporte);
                float s = larguraCab * 1.03f * def.escala / Mathf.Max(0.001f, copa.largura);
                var centroCab = head.position + lado * ((lMin + lMax) * 0.5f) + frente * ((fMin + fMax) * 0.5f);
                // crânio da sobrancelha para cima, em relação ao centro dele (lado, frente)
                var cranio = new System.Collections.Generic.List<Vector3>();
                foreach (var v in corpo)
                {
                    if (v.y < ySobrancelha - 0.01f) continue;
                    var d = v - centroCab;
                    if (new Vector2(d.x, d.z).sqrMagnitude > 0.25f * 0.25f) continue;
                    cranio.Add(new Vector3(Vector3.Dot(d, lado), v.y, Vector3.Dot(d, frente)));
                }
                var perfil = new PerfilCopa(copa);
                float sy = s, y = 0f;
                // ajuste fatia por fatia: nenhum ponto do crânio pode ficar fora da copa
                for (int it = 0; it < 6; it++)
                {
                    // chapéu é de tecido e acomoda: a altura da copa pode achatar até 30% para a aba
                    // ficar na testa (acima das sobrancelhas) com o topo encostado no topo da cabeça
                    float alturaChapeu = (copa.topo - copa.borda) * s;
                    float cabe = topo + 0.01f - (ySobrancelha + 0.005f);
                    sy = s * Mathf.Clamp(cabe / Mathf.Max(0.001f, alturaChapeu), 0.7f, 1f);
                    // topo interno da copa no topo da cabeça (1 cm de tecido)...
                    y = topo + 0.01f - copa.topo * sy;
                    // ...e se ainda assim a aba cobriria os olhos, o chapéu sobe
                    float bordaY = y + copa.borda * sy;
                    if (bordaY < ySobrancelha + 0.005f) y += ySobrancelha + 0.005f - bordaY;
                    float precisa = perfil.EscalaNecessaria(cranio, s, sy, y, 0.006f);
                    if (precisa <= 1.001f) break;
                    s *= precisa;
                }
                suporte.localScale = new Vector3(s, sy, s);
                suporte.rotation = Quaternion.LookRotation(frente, Vector3.up);
                // centro da COPA (não da caixa com a aba) sobre o centro do crânio
                var desloc = suporte.rotation * new Vector3(copa.centro.x * s, 0f, copa.centro.z * s);
                suporte.position = new Vector3(centroCab.x, y, centroCab.z) - desloc;
                suporte.SetParent(head, true);
                // tecido: a copa se molda ao formato do crânio (sem folga nem furo), a aba acompanha
                var centroCranio = new Vector3(centroCab.x, topo - alturaCab * 0.45f, centroCab.z);
                MoldarChapeu(inst.transform, suporte, copa, perfil, centroCranio, frente, lado, personagem);
            }
            else
            {
                var hips = Osso(HumanBodyBones.Hips, "Hips");
                var peito = Osso(HumanBodyBones.UpperChest, "Spine2") ?? Osso(HumanBodyBones.Chest, "Spine1");
                var bracoE = Osso(HumanBodyBones.LeftUpperArm, "LeftArm");
                var bracoD = Osso(HumanBodyBones.RightUpperArm, "RightArm");
                if (hips == null || peito == null || bracoE == null || bracoD == null || corpo.Count == 0) { Object.Destroy(suporte.gameObject); return null; }
                float yOmbro = (bracoE.position.y + bracoD.position.y) * 0.5f;
                float larguraOmbros = Vector3.Distance(bracoE.position, bracoD.position);
                float tronco = yOmbro - hips.position.y;
                // tamanho: do ombro até a lombar (~80% do tronco), sem passar da largura dos ombros
                float sAlt = tronco * 0.8f * def.escala / Mathf.Max(0.001f, b0.size.y);
                float sLarg = larguraOmbros * 0.95f / Mathf.Max(0.001f, b0.size.x);
                float s = Mathf.Min(sAlt, sLarg);
                // profundidade de mochila de criança (~16 cm): o volume de tecido se acomoda; os
                // modelos vêm estufados (até 30 cm) e pareciam desproporcionais
                float sz = Mathf.Min(s, 0.16f / Mathf.Max(0.001f, b0.size.z));
                suporte.localScale = new Vector3(s, s, sz);
                // costas: ponto mais para trás do tronco, no meio (sem braços), da lombar ao ombro
                var eixo = new Vector3(peito.position.x, 0f, peito.position.z);
                float atras = 0f;
                foreach (var v in corpo)
                {
                    if (v.y < hips.position.y + tronco * 0.25f || v.y > yOmbro - tronco * 0.05f) continue;
                    var d = v - peito.position;
                    if (Mathf.Abs(Vector3.Dot(d, lado)) > larguraOmbros * 0.3f) continue;
                    atras = Mathf.Max(atras, Vector3.Dot(new Vector3(v.x, 0f, v.z) - eixo, -frente));
                }
                // a face das alças (−Z do modelo, virada para o corpo) encosta nas costas (+4 mm)
                float fundo = b0.size.z * sz;
                float yCentro = yOmbro - tronco * 0.03f - b0.size.y * s * 0.5f;
                suporte.position = new Vector3(peito.position.x, yCentro, peito.position.z) - frente * (atras + fundo * 0.5f + 0.004f);
                // a frente do modelo (bolsos, +Z) fica para trás
                suporte.rotation = Quaternion.LookRotation(-frente, Vector3.up);
                suporte.SetParent(peito, true);
                // o painel das costas e as alças se moldam à curva das costas; o corpo da mochila
                // balança com inércia (mola) quando o personagem anda, corre e para
                MoldarMochila(inst.transform, frente, lado, personagem);
                // alças: por cima dos ombros, frente do peito, axilas, de volta ao pé da mochila. 06/12/2026 (item 6):
                // medidas sobre a pele + todas as roupas vestidas e refeitas a cada troca de roupa (AlcasMochila.Vincular);
                // as referências são recalculadas na hora de cada refazer (o personagem pode ter andado/girado)
                var mat0 = inst.GetComponentInChildren<Renderer>();
                var pescoco = Osso(HumanBodyBones.Neck, "Neck");
                var instGo = inst.gameObject;
                AlcasMochila.Referencias Refs()
                {
                    var fr = personagem.forward; fr.y = 0f; fr.Normalize();
                    var caixa = Limites(instGo);
                    float face = float.MinValue;
                    foreach (var mf in instGo.GetComponentsInChildren<MeshFilter>())
                    {
                        if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                        var mm = mf.transform.localToWorldMatrix;
                        foreach (var v in mf.sharedMesh.vertices) face = Mathf.Max(face, Vector3.Dot(mm.MultiplyPoint3x4(v), fr));
                    }
                    return new AlcasMochila.Referencias
                    {
                        hips = hips, peito = peito, bracoE = bracoE, bracoD = bracoD, pescoco = pescoco,
                        frente = fr, lado = Vector3.Cross(Vector3.up, fr), mochila = caixa, faceMochila = face,
                        material = mat0 != null ? mat0.sharedMaterial : null,
                    };
                }
                AlcasMochila.Vincular(suporte.gameObject, personagem, Refs);
                var mola = suporte.gameObject.AddComponent<MochilaComInercia>();
                mola.Configurar(frente, b0.size.y * s);
            }
            foreach (var t in suporte.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = personagem.gameObject.layer;
            return suporte.gameObject;
        }
    }
}
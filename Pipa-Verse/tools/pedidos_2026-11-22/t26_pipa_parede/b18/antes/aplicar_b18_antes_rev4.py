# -*- coding: utf-8 -*-
"""
23/11/2026 (T26, PREP_b18): rabiola/cauda sólida em TODA a malha (não só no centro do laço / no osso).

CAUSA (pela medida do cq11):
  - ParedeCauda.Solida trata cada ponto como UMA esfera de raio = meia-espessura + folga. O laço (27 cm de ponta a ponta, franzido)
    e a fita do modelo (vértices a 0,13–0,18 m do osso, log cq11 w1_Mdesc/w1_M-45/w2_M-45) passam muito além dessa esfera.
  - A largura só era conferida por 4 raios do centro (±largura, ±comprimento do laço) e o resultado era IGNORADO quando a superfície
    tinha a mesma normal da que o laço encosta (Dot >= 0.8): quina de degrau/peitoril (FrentePedra_G78 n=(0,1,0), Vila_Patamares_pedra
    n=(0,1,0)) e esquinas/diagonais do laço nunca eram testadas. A fita do modelo não tinha teste nenhum na largura além do "deitar".
  - O tremor e o giro de deitar são aplicados DEPOIS do teste: a rotação final do laço nunca era conferida.
CORREÇÃO:
  - Amostras da malha: os vértices extremos do laço (~1200 direções) e, na cauda do modelo, os de cada osso (~226 direções) de TODAS
    as malhas com pele de TODOS os LODs, com os pesos da pele (a posição da amostra é a conta da pele: soma de peso × osso × lugar).
    Medidas na malha em repouso, 1 vez por modelo (cache).
  - Depois da rotação FINAL (com tremor/deitar), cada amostra é ligada ao centro por Linecast; se cruza o cenário, o ponto sai pela
    normal o que a amostra passou + folga (até 8 voltas); só anda se o trecho do ponto de cima até ele não cruza nada.
  - REVISÃO (REV_T26, 23/11): amostras em ~1200 direções (26 deixavam vértices sem conferir), conferência do que SOBROU depois de sair,
    laço conferido em TODOS os vértices (os extremos não veem a quina que entra no meio da asa), laço parado no lugar já conferido não
    é conferido de novo, laço que não tem para onde sair gira em volta da linha, laço perto do cenário não tremula, atrito (o ponto não acumula queda),
    1 CheckSphere por laço/osso antes das amostras (desempenho), fita: rotação recalculada depois de mexer no ponto (até 3 voltas),
    folga 1,5 mm no laço e 4 mm na fita. Só roda quando a
    corrente tem cenário perto (Solida devolveu true): pipa no céu não paga nada.
  - O teste (tools/ue/rs/t26_teste.cs) passa a pular renderizador com forceRenderingOff: é assim que o SetorCidade apaga o anel
    médio/longe quando o perto chega (SetorCidade.cs:75 e 84) — ex.: Medio_0_0/medio_0_0/LOD2_medio do caso 81 mm, que não é desenhado.

Uso (Unity FECHADO ou fora do Play, com a trava tools/.trava_unity):
    python aplicar.py --conferir   # só confere que todos os trechos batem 1 vez (não grava)
    python aplicar.py              # grava (faz cópias datadas em b18/antes/ antes)
    python aplicar.py --desfazer   # volta b18/antes/*_2026-11-23_antes_b18.cs
"""
import os, sys, io, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {
    "Pipa": os.path.join(S, "Pipa.cs"),
    "Cauda": os.path.join(S, "CaudaFisica.cs"),
    "Teste": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"),
}
E = []

# ------------------------------------------------------------------------------------------------ Pipa.cs (rabiola de laços)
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

# ------------------------------------------------------------------------------------------------ CaudaFisica.cs (cauda do modelo)
E.append(("Cauda",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }""",
"""        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public AmostraPele[][][] amostra; public float[][] amRaio; public float escala = 1f; }

        /// <summary>
        /// 23/11/2026 (T26 b18): um vértice da fita com os ossos que ele mistura (pesos da pele): em cada osso, o lugar dele no espaço
        /// do osso em repouso (m, no mundo). A posição na pose atual é a mesma conta da pele: soma de peso × (osso × lugar).
        /// c = cadeia (−1 = osso fora das cadeias: anda com a pipa), k = osso da cadeia.
        /// </summary>
        class AmostraPele { public int n; public readonly int[] c = new int[4], k = new int[4]; public readonly float[] w = new float[4]; public readonly Vector3[] l = new Vector3[4]; public float wDono, alcance; }

        /// <summary>
        /// 23/11/2026 (T26 b18): de cada osso (dono = o de maior peso, o mesmo de onde a prova mede), os vértices extremos em ~226
        /// direções, de TODAS as malhas com pele de TODOS os LODs, com os pesos. Uma vez por modelo (cache), na pose de repouso.
        /// </summary>
        void MedirAmostras(Larguras lg)
        {
            int nc = cadeias.Count; var D = ParedeCauda.Dirs(200); int nd = D.Length;
            lg.escala = Mathf.Max(1e-4f, transform.lossyScale.x);
            lg.amostra = new AmostraPele[nc][][]; lg.amRaio = new float[nc][];
            var exD = new float[nc][][]; var exA = new AmostraPele[nc][][];
            for (int c = 0; c < nc; c++) { int no = cadeias[c].conjuntos[0].Length; exD[c] = new float[no][]; exA[c] = new AmostraPele[no][]; lg.amostra[c] = new AmostraPele[no][]; lg.amRaio[c] = new float[no]; }
            var tmp = new Mesh(); var vs = new List<Vector3>(); var bws = new List<BoneWeight>();
            var qiT = Quaternion.Inverse(transform.rotation); var mapa = new Dictionary<Transform, int>();
            var bi = new int[4]; var bw4 = new float[4];
            for (int s = 0; s < peles.Count; s++)
            {
                mapa.Clear();
                for (int c = 0; c < nc; c++) { if (s >= cadeias[c].conjuntos.Count) continue; var os = cadeias[c].conjuntos[s]; for (int k = 0; k < os.Length; k++) mapa[os[k]] = c * 1024 + k; }
                foreach (var smr in peles[s])
                {
                    if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                    var bones = smr.bones; smr.sharedMesh.GetBoneWeights(bws);
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    if (bws.Count != vs.Count) continue;
                    for (int i = 0; i < vs.Count; i++)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); var b = bws[i];
                        bi[0] = b.boneIndex0; bi[1] = b.boneIndex1; bi[2] = b.boneIndex2; bi[3] = b.boneIndex3;
                        bw4[0] = b.weight0; bw4[1] = b.weight1; bw4[2] = b.weight2; bw4[3] = b.weight3;
                        // dono: o osso de maior peso (pesos em ordem decrescente) que é de cadeia e não é a raiz presa na pipa
                        int dc = -1, dk = -1; float soma = 0f;
                        for (int j = 0; j < 4; j++)
                        {
                            if (bw4[j] <= 0f || bi[j] < 0 || bi[j] >= bones.Length) { bw4[j] = 0f; continue; }
                            soma += bw4[j];
                            if (dc < 0 && bw4[j] >= 0.2f && bones[bi[j]] != null && mapa.TryGetValue(bones[bi[j]], out int cod) && (cod & 1023) > 0) { dc = cod >> 10; dk = cod & 1023; }
                        }
                        if (dc < 0 || soma <= 0f) continue;
                        var dono = cadeias[dc].conjuntos[0][dk]; var lv = Quaternion.Inverse(dono.rotation) * (w - dono.position);
                        AmostraPele a = null;
                        if (exD[dc][dk] == null) { exD[dc][dk] = new float[nd]; exA[dc][dk] = new AmostraPele[nd]; for (int d = 0; d < nd; d++) exD[dc][dk][d] = float.MinValue; }
                        var eD = exD[dc][dk]; var eA = exA[dc][dk];
                        for (int d = 0; d < nd; d++)
                        {
                            float sc = lv.x * D[d].x + lv.y * D[d].y + lv.z * D[d].z;
                            if (sc <= eD[d]) continue;
                            if (a == null)
                            {
                                a = new AmostraPele { alcance = lv.magnitude };
                                for (int j = 0; j < 4; j++)
                                {
                                    if (bw4[j] <= 0f) continue;
                                    int q = a.n++; a.w[q] = bw4[j] / soma;
                                    if (bones[bi[j]] != null && mapa.TryGetValue(bones[bi[j]], out int cj))
                                    {
                                        a.c[q] = cj >> 10; a.k[q] = cj & 1023; var o = cadeias[a.c[q]].conjuntos[0][a.k[q]];
                                        a.l[q] = Quaternion.Inverse(o.rotation) * (w - o.position);
                                        if (a.c[q] == dc && a.k[q] == dk) a.wDono += a.w[q];
                                    }
                                    else { a.c[q] = -1; a.l[q] = qiT * (w - transform.position); }
                                }
                            }
                            eD[d] = sc; eA[d] = a;
                        }
                    }
                }
            }
            Object.Destroy(tmp);
            var ja = new HashSet<AmostraPele>();
            for (int c = 0; c < nc; c++)
                for (int k = 0; k < exA[c].Length; k++)
                {
                    if (exA[c][k] == null) continue;
                    ja.Clear(); var l = new List<AmostraPele>(); float r = 0f;
                    foreach (var a in exA[c][k]) if (a != null && ja.Add(a)) { l.Add(a); r = Mathf.Max(r, a.alcance); }
                    lg.amostra[c][k] = l.ToArray(); lg.amRaio[c][k] = r;
                }
        }

        /// <summary>23/11/2026 (T26 b18): onde a amostra está agora (mesma conta da pele), com os pontos e rotações das cadeias; f = escala atual / escala da medida.</summary>
        Vector3 PosAmostra(AmostraPele a, float f)
        {
            var r = Vector3.zero;
            for (int j = 0; j < a.n; j++)
            {
                if (a.c[j] >= 0 && a.c[j] < cadeias.Count && cadeias[a.c[j]].rw != null) { var o = cadeias[a.c[j]]; r += a.w[j] * (o.p[a.k[j]] + o.rw[a.k[j]] * (a.l[j] * f)); }
                else if (a.c[j] >= 0) { var o = cadeias[a.c[j]].conjuntos[0][a.k[j]]; r += a.w[j] * (o.position + o.rotation * (a.l[j] * f)); }
                else r += a.w[j] * (transform.position + transform.rotation * (a.l[j] * f));
            }
            return r;
        }

        /// <summary>23/11/2026 (T26 b18): a amostra do osso k que mais entrou no cenário (m; 0 = nenhuma), a normal por onde sair e o peso do
        /// osso nela. Mesma conta da prova: raio do osso de maior peso até o vértice; profundidade = (ponto batido − vértice)·normal.</summary>
        float PiorPele(Cadeia ch, int k, float f, int mask, out Vector3 nP, out float wP)
        {
            float pior = 0f; nP = Vector3.zero; wP = 1f; var am = ch.amostra[k]; var c = ch.p[k];
            for (int s = 0; s < am.Length; s++)
            {
                var w = PosAmostra(am[s], f);
                if (!Physics.Linecast(c, w, out var h, mask, QueryTriggerInteraction.Ignore)) continue;
                float prof = Vector3.Dot(h.point - w, h.normal);
                if (prof > pior) { pior = prof; nP = h.normal; wP = am[s].wDono; }
            }
            return pior;
        }

        /// <summary>Folga (m) da fita depois de sair do cenário (a prova aceita até 1 mm dentro; as amostras deixam até ~2 mm sem conferir).</summary>
        const float FOLGA_PELE = 0.004f;

        /// <summary>
        /// 23/11/2026 (T26 b18): a fita inteira (vértices extremos de cada osso, na posição que a PELE dá a eles) fica fora do cenário: o
        /// osso dono sai pela normal o que a amostra passou + 4 mm, dividido pelo peso dele na amostra (até 10 voltas). Só anda para um
        /// lugar livre e se o trecho do osso de cima até ele não cruza nada. Devolve se mexeu em algum ponto.
        /// </summary>
        bool AmostrasCadeia(Cadeia ch, float f)
        {
            if (ch.amostra == null || ch.amRaio == null || ch.rw == null) return false;
            int n = ch.p.Length, mask = Tri.MascaraCenario; bool mexeu = false; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            for (int k = 1; k < n && k < ch.amostra.Length; k++)
            {
                var am = ch.amostra[k]; if (am == null || am.Length == 0) continue;
                if (!Physics.CheckSphere(ch.p[k], ch.amRaio[k] * f + 0.03f, mask, QT)) continue;
                var c0 = ch.p[k]; float pior = PiorPele(ch, k, f, mask, out var nP, out float wP);
                for (int it = 0; it < 10 && pior > 0f; it++)
                {
                    var q = ch.p[k] + nP * ((pior + FOLGA_PELE) / Mathf.Max(wP, 0.5f));
                    if (Physics.Linecast(ch.p[k - 1], q, mask, QT) || Physics.CheckSphere(q, 0.003f, mask, QT)) break;   // não há para onde sair por aqui
                    ch.p[k] = q; pior = PiorPele(ch, k, f, mask, out nP, out wP);
                }
                if (ch.p[k] == c0) continue;
                ch.prev[k] = Vector3.Lerp(ch.prev[k] + (ch.p[k] - c0), ch.p[k], 0.8f); ch.ok[k] = ch.p[k]; mexeu = true;   // atrito: não acumula queda
            }
            return mexeu;
        }"""))
E.append(("Cauda",
"""                largCache[chave] = lg;""",
"""                MedirAmostras(lg);   // 23/11/2026 (T26 b18)
                largCache[chave] = lg;"""))
E.append(("Cauda",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];""",
"""                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];
                if (lg.amostra != null && c < lg.amostra.Length) { ch.amostra = lg.amostra[c]; ch.amRaio = lg.amRaio[c]; ch.amEscala = lg.escala; }   // 23/11/2026 (T26 b18)"""))
E.append(("Cauda",
"""            public float meia;
        }""",
"""            public float meia;
            /// <summary>23/11/2026 (T26 b18): por osso, vértices extremos da fita com os pesos da pele (o que a esfera do osso não cobre),
            /// o alcance (m) do mais distante e a escala da pipa em que foram medidos.</summary>
            public AmostraPele[][] amostra; public float[] amRaio; public float amEscala = 1f;
        }"""))
E.append(("Cauda",
"""            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];""",
"""            int mask = Tri.MascaraCenario;
            // 23/11/2026 (T26 b18): rotação de todos os ossos -> a fita inteira (amostras com os pesos da pele) sai do cenário -> rotação
            // de novo com os pontos no lugar novo; termina quando nada mais se mexe (a pose final é a que foi conferida) ou em 6 voltas
            float fAm = transform.lossyScale.x / Mathf.Max(1e-4f, ch.amEscala);
            for (int volta = 0; ; volta++)
            {
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];"""))
E.append(("Cauda",
"""                ch.rw[k] = R;
            }""",
"""                ch.rw[k] = R;
            }
            if (volta >= 6 || !ch.perto || !AmostrasCadeia(ch, fAm)) break;
            }"""))

# ------------------------------------------------------------------------------------------------ ParedeCauda (em PipaParede.cs? não: no Pipa.cs não) -> helpers novos
ARQ["Parede"] = os.path.join(S, "PipaParede.cs")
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

# ------------------------------------------------------------------------------------------------ teste: malha que o streaming apagou
# SetorCidade.Atualizar (Scripts/Mundo/SetorCidade.cs:79-84) mostra só o anel mais detalhado que chegou: Ligar(n, n == m) põe
# forceRenderingOff = true nos renderizadores dos outros anéis (linha 75). O Medio_X_Y com o Perto_X_Y carregado continua "enabled" e
# ativo, mas NÃO é desenhado: o teste passa a pular todo renderizador com forceRenderingOff (o que a câmera não vê), e conta quantos.
E.append(("Teste",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto""",
"""      if (!NoLod0(mr)) continue;   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto
      if (mr.forceRenderingOff) { naoDesenhado++; continue; }   // 23/11 b18: anel que o streaming apagou (SetorCidade.Ligar): não aparece na tela"""))
E.append(("Teste",
"""  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();""",
"""  /// <summary>23/11 b18: renderizadores pulados por estarem com forceRenderingOff (anel médio/longe com o perto carregado).</summary>
  static int naoDesenhado;
  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();"""))


def ler(p):
    s = io.open(p, encoding="utf-8-sig" if p.endswith("t26_teste.cs") else "utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in s else "\n"
    return s.replace("\r\n", "\n"), nl


def novos():
    out = {}
    for k, p in ARQ.items():
        out[k] = ler(p)
    ok = True
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def main():
    if "--desfazer" in sys.argv:
        for k, p in ARQ.items():
            c = os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")
            if os.path.exists(c): shutil.copy2(c, p); print("voltou", p)
        return
    out, ok = novos()
    if not ok: sys.exit(1)
    if "--conferir" in sys.argv:
        print("ok: %d trechos batem 1 vez em %d arquivos (nada gravado)" % (len(E), len(ARQ))); return
    os.makedirs(ANTES, exist_ok=True)
    for k, p in ARQ.items():
        c = os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")
        if not os.path.exists(c): shutil.copy2(p, c)
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); print("gravado", p)


if __name__ == "__main__":
    main()

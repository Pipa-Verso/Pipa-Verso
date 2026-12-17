using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04): rabiola de FITAS — a malha do Blender (várias fitas finas e compridas penduradas numa linha, como franja)
    /// dobrada ao longo da corrente da <see cref="Rabiola"/> (Verlet, mesmo vento da pipa e da linha). Nada de física por fita: cada
    /// vértice da malha vai para o ponto da corrente na mesma distância da ponta presa, no referencial que corre pela corrente
    /// (transporte paralelo: sem giro brusco), mais um tremor e um giro suaves que crescem para a ponta solta.
    /// <para>Dois jeitos, decididos pelo tamanho da malha (eixo mais comprido): a malha inteira (linha + fitas, do tamanho da rabiola: a
    /// corrente fica do tamanho dela) ou uma fita só (menor que <c>fracaoFitaInteira</c> da corrente), repetida a cada
    /// <c>espacamentoFitas</c> m. Uma malha só, um desenho só (dois com cores alternadas). Vértices limitados (Android/web).</para>
    /// Não é MonoBehaviour: quem cria é a <see cref="Rabiola"/> (só a da pipa do jogador recebe fitas).
    /// </summary>
    public class RabiolaFitas
    {
        public Mesh Malha { get; private set; }
        public Material Material { get; private set; }
        public AjustesPipaJogador Ajustes { get; private set; }
        /// <summary>Malha inteira (a corrente acompanha o tamanho dela); falso = uma fita repetida.</summary>
        public bool Inteira { get; private set; }
        /// <summary>Comprimento da malha (m) no eixo comprido.</summary>
        public float Comprimento { get; private set; }

        GameObject go;
        Mesh dyn;
        MeshRenderer mr;
        Material matA, matB;
        // por vértice da malha original: distância da ponta presa (s), deslocamento lateral (u) e de espessura (w); normais idem
        float[] vs, vu, vw, ns, nu, nw;
        int nv, copias;
        float espac;
        Vector3[] outV, outN;
        // corrente: comprimento acumulado e referencial em cada ponto
        readonly float[] arco = new float[64];
        readonly Vector3[] tanC = new Vector3[64], ladoC = new Vector3[64], normC = new Vector3[64];
        float maoDir = 1f;

        /// <summary>
        /// Prepara as fitas. <paramref name="malha"/> precisa ser legível (Read/Write no import). <paramref name="comprimentoMaxCorrente"/> =
        /// a maior corrente possível (m), para o número de fitas repetidas. Devolve nulo (e avisa) se a malha não serve.
        /// </summary>
        public static RabiolaFitas Criar(Transform pai, Mesh malha, Material material, AjustesPipaJogador aj, float comprimentoMaxCorrente)
        {
            if (malha == null) return null;
            if (!malha.isReadable) { Debug.LogError($"[RabiolaFitas] a malha '{malha.name}' não é legível: ligar Read/Write no import (rabiola fica com os laços)"); return null; }
            var f = new RabiolaFitas { Malha = malha, Material = material, Ajustes = aj };
            if (!f.Preparar(comprimentoMaxCorrente)) return null;
            f.go = new GameObject("RabiolaFitas");
            f.go.transform.SetParent(pai, false);
            f.go.layer = pai.gameObject.layer;
            f.go.AddComponent<MeshFilter>().sharedMesh = f.dyn;
            f.mr = f.go.AddComponent<MeshRenderer>();
            f.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var baseMat = material != null ? material : Pipa.MaterialLit(Color.white);
            bool duas = !f.Inteira && aj != null && aj.tingirFitas;
            f.matA = aj != null && aj.tingirFitas ? new Material(baseMat) : baseMat;
            f.matB = duas ? new Material(baseMat) : f.matA;
            f.mr.sharedMaterials = duas ? new[] { f.matA, f.matB } : new[] { f.matA };
            return f;
        }

        bool Preparar(float compMax)
        {
            var v = Malha.vertices;
            var nrm = Malha.normals;
            nv = v.Length;
            if (nv < 3) { Debug.LogError("[RabiolaFitas] malha vazia"); return false; }
            if (nrm == null || nrm.Length != nv)
            {
                var tmp = Object.Instantiate(Malha); tmp.RecalculateNormals(); nrm = tmp.normals; Object.Destroy(tmp);
            }
            var b = Malha.bounds;
            var ext = b.extents;
            int a = ext.x >= ext.y && ext.x >= ext.z ? 0 : ext.y >= ext.z ? 1 : 2;   // eixo comprido
            int b1 = a == 0 ? (ext.y >= ext.z ? 1 : 2) : a == 1 ? (ext.x >= ext.z ? 0 : 2) : (ext.x >= ext.y ? 0 : 1);   // largura da fita
            int b2 = 3 - a - b1;                                                                                          // espessura
            bool max = Ajustes == null || Ajustes.pontaPresaNoMaximo;
            float topo = max ? b.max[a] : b.min[a];
            float sinal = max ? -1f : 1f;   // s cresce da ponta presa para a ponta solta
            Comprimento = Mathf.Max(1e-3f, ext[a] * 2f);
            // onde a malha se prende: média dos vértices nos primeiros 2% (a linha que segura as fitas)
            float su = 0f, sw = 0f; int cnt = 0;
            for (int i = 0; i < nv; i++) if (Mathf.Abs(v[i][a] - topo) < Comprimento * 0.02f) { su += v[i][b1]; sw += v[i][b2]; cnt++; }
            float u0 = cnt > 0 ? su / cnt : b.center[b1], w0 = cnt > 0 ? sw / cnt : b.center[b2];
            // mão do referencial da malha (s, u, w): o desenho usa a mesma (os triângulos não viram do avesso)
            var es = Vector3.zero; es[a] = sinal; var eu = Vector3.zero; eu[b1] = 1f; var ew = Vector3.zero; ew[b2] = 1f;
            maoDir = Vector3.Dot(Vector3.Cross(es, eu), ew) >= 0f ? 1f : -1f;
            vs = new float[nv]; vu = new float[nv]; vw = new float[nv]; ns = new float[nv]; nu = new float[nv]; nw = new float[nv];
            for (int i = 0; i < nv; i++)
            {
                vs[i] = (v[i][a] - topo) * sinal; vu[i] = v[i][b1] - u0; vw[i] = v[i][b2] - w0;
                ns[i] = nrm[i][a] * sinal; nu[i] = nrm[i][b1]; nw[i] = nrm[i][b2];
            }
            // corrente média = 22 pontos × 0,3 m = 6,3 m = 70% da maior (9 m)
            Inteira = Ajustes == null || Comprimento >= Ajustes.fracaoFitaInteira * compMax * 0.7f;
            espac = Mathf.Max(0.05f, Ajustes != null ? Ajustes.espacamentoFitas : 0.3f);
            int limite = Mathf.Max(nv, Ajustes != null ? Ajustes.maxVerticesFitas : 12000);
            copias = Inteira ? 1 : Mathf.Clamp(Mathf.FloorToInt(compMax / espac), 1, Mathf.Max(1, limite / nv));
            // malha de saída: as cópias lado a lado (pares e ímpares em dois desenhos quando tinge com duas cores)
            bool duas = !Inteira && Ajustes != null && Ajustes.tingirFitas && copias > 1;
            outV = new Vector3[nv * copias]; outN = new Vector3[nv * copias];
            var uv = Malha.uv; var uvOut = uv != null && uv.Length == nv ? new Vector2[nv * copias] : null;
            var tri = new List<int>(); for (int sm = 0; sm < Malha.subMeshCount; sm++) tri.AddRange(Malha.GetTriangles(sm));
            var triA = new List<int>(); var triB = new List<int>();
            for (int c = 0; c < copias; c++)
            {
                var alvo = duas && (c & 1) == 1 ? triB : triA;
                foreach (int t in tri) alvo.Add(t + c * nv);
                if (uvOut != null) System.Array.Copy(uv, 0, uvOut, c * nv, nv);
            }
            dyn = new Mesh { name = "rabiola_fitas" };
            dyn.indexFormat = outV.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            dyn.MarkDynamic();
            dyn.vertices = outV; dyn.normals = outN;
            if (uvOut != null) dyn.uv = uvOut;
            dyn.subMeshCount = duas ? 2 : 1;
            dyn.SetTriangles(triA, 0);
            if (duas) dyn.SetTriangles(triB, 1);
            return true;
        }

        public void Cores(Color a, Color b)
        {
            if (Ajustes == null || !Ajustes.tingirFitas || matA == null) return;
            matA.SetColor("_BaseColor", a); matA.SetColor("_Color", a);
            if (matB != matA) { matB.SetColor("_BaseColor", b); matB.SetColor("_Color", b); }
        }

        public void Visivel(bool v) { if (go != null && go.activeSelf != v) go.SetActive(v); }

        public void Destruir()
        {
            if (go != null) Object.Destroy(go);
            if (dyn != null) Object.Destroy(dyn);
            if (matA != null && matA != Material) Object.Destroy(matA);
            if (matB != null && matB != Material && matB != matA) Object.Destroy(matB);
        }

        /// <summary>Dobra a malha ao longo dos <paramref name="n"/> pontos da corrente (0 = presa na pipa), deslocada de <paramref name="delta"/>.</summary>
        public void Desenhar(Vector3[] pts, int n, Vector3 delta, Vento vento, float tempo)
        {
            if (go == null || !go.activeInHierarchy || n < 2) return;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            n = Mathf.Min(n, arco.Length);
            // referencial ao longo da corrente: tangente para a ponta solta; lado por transporte paralelo (começa deitado no vento)
            arco[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                var t = i < n - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1];
                tanC[i] = t.sqrMagnitude > 1e-10f ? t.normalized : (i > 0 ? tanC[i - 1] : Vector3.down);
                if (i > 0) arco[i] = arco[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            }
            var w = vento != null ? vento.Amostra(pts[0]) : Vector3.zero;
            var l0 = Vector3.Cross(tanC[0], Vector3.up);
            if (l0.sqrMagnitude < 1e-4f) l0 = Vector3.Cross(tanC[0], w.sqrMagnitude > 1e-4f ? w : Vector3.right);
            if (l0.sqrMagnitude < 1e-6f) l0 = Vector3.Cross(tanC[0], Vector3.forward);
            ladoC[0] = l0.normalized;
            for (int i = 1; i < n; i++)
            {
                var l = ladoC[i - 1] - tanC[i] * Vector3.Dot(ladoC[i - 1], tanC[i]);
                ladoC[i] = l.sqrMagnitude > 1e-8f ? l.normalized : ladoC[i - 1];
            }
            for (int i = 0; i < n; i++) normC[i] = Vector3.Cross(tanC[i], ladoC[i]) * maoDir;
            float L = arco[n - 1];
            float segMedio = Mathf.Max(1e-4f, L / (n - 1));
            float trem = Ajustes != null ? Ajustes.tremorFitas : 0.03f, giro = (Ajustes != null ? Ajustes.giroFitas : 20f) * Mathf.Deg2Rad;
            float compFita = Comprimento;
            var fim = pts[n - 1] + delta;
            for (int c = 0; c < copias; c++)
            {
                float s0 = Inteira ? 0f : (c + 0.5f) * espac;
                int baseI = c * nv;
                if (s0 > L)   // corrente mais curta que esta fita: some (triângulos de área zero na ponta)
                {
                    for (int k = 0; k < nv; k++) { outV[baseI + k] = fim; outN[baseI + k] = Vector3.up; }
                    continue;
                }
                float fase = c * 1.7f;
                for (int k = 0; k < nv; k++)
                {
                    float sk = vs[k];
                    float S = s0 + sk;
                    // trechos quase iguais (corrente inextensível de 0,3 m): chuta pelo trecho médio e acerta em 1–2 passos
                    int j;
                    if (S >= L) j = n - 2;
                    else
                    {
                        j = Mathf.Clamp((int)(S / segMedio), 0, n - 2);
                        while (j > 0 && arco[j] > S) j--;
                        while (j < n - 2 && arco[j + 1] < S) j++;
                    }
                    float seg = Mathf.Max(1e-5f, arco[j + 1] - arco[j]);
                    float x = (S - arco[j]) / seg;
                    var P = Vector3.LerpUnclamped(pts[j], pts[j + 1], x);
                    float xc = Mathf.Clamp01(x);
                    var T = Vector3.Lerp(tanC[j], tanC[j + 1], xc);
                    var Ld = Vector3.Lerp(ladoC[j], ladoC[j + 1], xc);
                    var Nd = Vector3.Lerp(normC[j], normC[j + 1], xc);
                    // tremor e giro no vento, crescendo para a ponta solta (a ponta presa não mexe)
                    float r = Mathf.Clamp01(sk / compFita);
                    float a = giro * r * Mathf.Sin(tempo * 7.3f + fase + sk * 5f);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    var L2 = Ld * ca + Nd * sa; var N2 = Nd * ca - Ld * sa;
                    float lat = trem * r * Mathf.Sin(tempo * 9.1f + fase * 1.3f + sk * 7f);
                    outV[baseI + k] = P + delta + L2 * (vu[k] + lat) + N2 * vw[k];
                    outN[baseI + k] = T * ns[k] + L2 * nu[k] + N2 * nw[k];
                }
            }
            dyn.vertices = outV;
            dyn.normals = outN;
            dyn.RecalculateBounds();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Água de um lago raso: superfície (malha do Blender, Lago_agua), ondas de vento (Gerstner, as mesmas do shader
    /// PipaVerse/AguaLago) e ondulação simulada pela equação da onda em água rasa (velocidade c = √(g·h) medida pela
    /// profundidade real do fundo em cada célula; as ondas refletem nas paredes). Quem mexe na água chama
    /// <see cref="Perturbar"/>; quem precisa da física pergunta <see cref="AlturaEm"/> e <see cref="ProfundidadeEm"/>.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [DefaultExecutionOrder(-50)]
    public class AguaLago : MonoBehaviour
    {
        /// <summary>Todos os lagos ativos (para <see cref="Em"/>).</summary>
        public static readonly List<AguaLago> Todas = new List<AguaLago>();

        [Header("Física")]
        [Tooltip("kg/m³ (água doce)")] public float densidade = 1000f;
        [Tooltip("Arrasto da água por m/s de velocidade relativa, por kg de corpo submerso")] public float arrasto = 1.2f;

        [Header("Ondas de vento (iguais ao material)")]
        public Vector4 ondaA = new Vector4(1f, 0.35f, 0.08f, 7f);
        public Vector4 ondaB = new Vector4(0.3f, 1f, 0.06f, 4.3f);
        public Vector4 ondaC = new Vector4(-0.7f, 0.6f, 0.05f, 2.7f);

        [Header("Ondulação simulada")]
        [Tooltip("Tamanho da célula (m)")] public float celula = 0.25f;
        [Tooltip("Fração de energia mantida por segundo")] [Range(0.5f, 1f)] public float retencao = 0.55f;
        [Tooltip("Profundidade usada onde o raio não acha fundo (m)")] public float profundidadePadrao = 0.8f;
        [Tooltip("Altura máxima da ondulação (m)")] public float alturaMax = 0.25f;
        public LayerMask camadasFundo = ~0;

        Material mat;
        Bounds area;
        int nx, nz;
        float[] h, hAnt, c2, buf;     // altura atual, anterior, (c·dt/dx)² por célula
        bool[] dentro;
        float[] prof;                 // profundidade do fundo (m) por célula
        Texture2D tex;
        float nivel;
        float acumulador;
        const float DT = 1f / 60f;

        public float Nivel => nivel;

        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() { Todas.Remove(this); }

        void Awake()
        {
            var mr = GetComponent<MeshRenderer>();
            mat = mr != null ? mr.material : null;
            var mf = GetComponent<MeshFilter>();
            area = mr != null ? mr.bounds : mf.sharedMesh.bounds;
            nivel = area.center.y;
            area.Expand(new Vector3(celula * 4, 0, celula * 4));
            nx = Mathf.CeilToInt(area.size.x / celula) + 1;
            nz = Mathf.CeilToInt(area.size.z / celula) + 1;
            int n = nx * nz;
            h = new float[n]; hAnt = new float[n]; c2 = new float[n]; buf = new float[n]; dentro = new bool[n]; prof = new float[n];

            // máscara: célula dentro da superfície da água (raio contra um colisor temporário da própria malha)
            var temp = gameObject.AddComponent<MeshCollider>();
            temp.sharedMesh = mf.sharedMesh;
            int dentroN = 0;
            float cMax = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = j * nx + i;
                    var topo = new Vector3(area.min.x + i * celula, nivel + 5f, area.min.z + j * celula);
                    dentro[k] = temp.Raycast(new Ray(topo, Vector3.down), out _, 20f);
                    if (!dentro[k]) continue;
                    dentroN++;
                    float p = 99f;   // primeiro sólido abaixo do nível (o fundo, a ilha, pedras)
                    foreach (var hit in Physics.RaycastAll(new Ray(new Vector3(topo.x, nivel + 0.05f, topo.z), Vector3.down), 6f, camadasFundo, QueryTriggerInteraction.Ignore))
                        if (hit.collider != temp && hit.collider.gameObject != gameObject) p = Mathf.Min(p, hit.distance - 0.05f);
                    if (p >= 99f) p = profundidadePadrao;
                    prof[k] = Mathf.Max(0.02f, p);
                    float c = Mathf.Sqrt(9.81f * prof[k]);             // onda em água rasa
                    cMax = Mathf.Max(cMax, c);
                    float r = c * DT / celula;
                    c2[k] = r * r;
                }
            Destroy(temp);
            if (cMax * DT / celula > 0.7f) Debug.LogWarning($"[Agua] passo instável (c·dt/dx = {cMax * DT / celula:F2}); aumente a célula");

            tex = new Texture2D(nx, nz, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Ondulacao_" + name };
            tex.SetPixelData(h, 0); tex.Apply(false);
            if (mat != null)
            {
                mat.SetTexture("_MapaOndulacao", tex);
                mat.SetVector("_AreaOndulacao", new Vector4(area.min.x, area.min.z, 1f / (nx * celula), 1f / (nz * celula)));
                mat.SetFloat("_TexelOndulacao", celula);
                mat.SetVector("_OndaA", ondaA); mat.SetVector("_OndaB", ondaB); mat.SetVector("_OndaC", ondaC);
            }
            Debug.Log($"[Agua] {name}: {nx}x{nz} células de {celula} m, {dentroN} com água, nível {nivel:F2}, c máx {cMax:F2} m/s");
        }

        void Update()
        {
            acumulador = Mathf.Min(acumulador + Time.deltaTime, DT * 4);
            bool mudou = false;
            while (acumulador >= DT) { Passo(); acumulador -= DT; mudou = true; }
            if (mudou) { tex.SetPixelData(h, 0); tex.Apply(false); }
        }

        void Passo()
        {
            float amort = Mathf.Pow(retencao, DT);
            for (int j = 1; j < nz - 1; j++)
            {
                int linha = j * nx;
                for (int i = 1; i < nx - 1; i++)
                {
                    int k = linha + i;
                    if (!dentro[k]) { buf[k] = 0; continue; }
                    // vizinho fora da água = parede refletora (Neumann: usa a própria altura)
                    float hc = h[k];
                    float e = dentro[k - 1] ? h[k - 1] : hc, d = dentro[k + 1] ? h[k + 1] : hc;
                    float b = dentro[k - nx] ? h[k - nx] : hc, c = dentro[k + nx] ? h[k + nx] : hc;
                    float novo = (2f * hc - hAnt[k] + c2[k] * (e + d + b + c - 4f * hc)) * amort;
                    buf[k] = Mathf.Clamp(novo, -alturaMax, alturaMax);
                }
            }
            var t = hAnt; hAnt = h; h = buf; buf = t;
        }

        // ------------------------------------------------------------------ consultas
        /// <summary>Lago que contém o ponto (no plano XZ), ou null.</summary>
        public static AguaLago Em(Vector3 p)
        {
            for (int i = 0; i < Todas.Count; i++) if (Todas[i].Contem(p)) return Todas[i];
            return null;
        }

        int Indice(Vector3 p, out float fx, out float fz)
        {
            float x = (p.x - area.min.x) / celula, z = (p.z - area.min.z) / celula;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z);
            fx = x - i; fz = z - j;
            if (i < 0 || j < 0 || i >= nx - 1 || j >= nz - 1) return -1;
            return j * nx + i;
        }

        /// <summary>O ponto está sobre a água deste lago?</summary>
        public bool Contem(Vector3 p)
        {
            if (h == null) return false;
            int k = Indice(p, out float fx, out float fz);
            if (k < 0) return false;
            int kk = k + (fx > 0.5f ? 1 : 0) + (fz > 0.5f ? nx : 0);
            return dentro[kk];
        }

        float Ondulacao(Vector3 p)
        {
            int k = Indice(p, out float fx, out float fz);
            if (k < 0) return 0;
            float a = Mathf.Lerp(h[k], h[k + 1], fx), b = Mathf.Lerp(h[k + nx], h[k + nx + 1], fx);
            return Mathf.Lerp(a, b, fz);
        }

        static Vector3 Gerstner(Vector4 onda, Vector3 p, float t)
        {
            float k = 2f * Mathf.PI / onda.w, c = Mathf.Sqrt(9.8f / k);
            var d = new Vector2(onda.x, onda.y).normalized;
            float f = k * (d.x * p.x + d.y * p.z - c * t), a = onda.z / k;
            return new Vector3(d.x * a * Mathf.Cos(f), a * Mathf.Sin(f), d.y * a * Mathf.Cos(f));
        }

        Vector3 DeslocamentoVento(Vector3 p, float t) => Gerstner(ondaA, p, t) + Gerstner(ondaB, p, t) + Gerstner(ondaC, p, t);

        /// <summary>Altura (y no mundo) da superfície da água na posição XZ de p, com ondas de vento e ondulação.</summary>
        public float AlturaEm(Vector3 p)
        {
            float t = Time.timeSinceLevelLoad;
            // a onda de Gerstner desloca a superfície também na horizontal: duas iterações acham o ponto de origem
            Vector3 q = p;
            for (int i = 0; i < 2; i++) { var dsl = DeslocamentoVento(q, t); q = new Vector3(p.x - dsl.x, 0, p.z - dsl.z); }
            float y = nivel + DeslocamentoVento(q, t).y;
            return y + Ondulacao(p);
        }

        /// <summary>Profundidade do fundo abaixo do nível em repouso (m) sob o ponto.</summary>
        public float ProfundidadeEm(Vector3 p)
        {
            int k = Indice(p, out _, out _);
            return k < 0 ? 0 : prof[k];
        }

        /// <summary>Empurra a superfície para baixo (quantidade &gt; 0) num círculo de raio dado: gera anéis de onda.</summary>
        public void Perturbar(Vector3 p, float raio, float quantidade)
        {
            if (h == null) return;
            int r = Mathf.CeilToInt(raio / celula);
            int ci = Mathf.RoundToInt((p.x - area.min.x) / celula), cj = Mathf.RoundToInt((p.z - area.min.z) / celula);
            for (int j = cj - r; j <= cj + r; j++)
                for (int i = ci - r; i <= ci + r; i++)
                {
                    if (i < 1 || j < 1 || i >= nx - 1 || j >= nz - 1) continue;
                    int k = j * nx + i;
                    if (!dentro[k]) continue;
                    float d = Mathf.Sqrt((i - ci) * (i - ci) + (j - cj) * (j - cj)) * celula / Mathf.Max(raio, 1e-3f);
                    if (d > 1f) continue;
                    float w = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * d);
                    h[k] = Mathf.Clamp(h[k] - quantidade * w, -alturaMax, alturaMax);
                }
        }

        /// <summary>Energia aproximada da ondulação (soma de h²), para testes.</summary>
        public float Energia() { float e = 0; for (int i = 0; i < h.Length; i++) e += h[i] * h[i]; return e; }
    }
}

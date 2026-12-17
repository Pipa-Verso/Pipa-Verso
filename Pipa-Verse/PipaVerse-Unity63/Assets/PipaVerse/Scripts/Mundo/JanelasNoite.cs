using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Janelas acesas à noite (12/11/2026, agente t06; Eduardo: "A noite coloca algumas janelas em algumas casas iluminadas para
    /// simular como se tivessem pessoas acordadas nas casas").
    /// <para>Os vidros das casas e prédios (Vila, CasasNovas, Laje Nova, Praça, Centro) foram medidos no editor por
    /// tools/ue/rs/t06_janelas_bake.cs → Resources/Noite/janelas_noite.bytes (um retângulo por vidro, já virado para fora).
    /// Aqui uma parte estável deles (sorteio fixo por casa/janela) ganha um quadro de luz de dentro, 1,2 cm à frente do vidro:</para>
    /// <list type="bullet">
    /// <item>casa pequena (até <see cref="JANELAS_CASA"/> vidros): <see cref="FRACAO_CASAS"/> das casas, 1 ou 2 janelas;</item>
    /// <item>prédio: <see cref="FRACAO_PREDIO"/> das janelas (cada janela é um apartamento);</item>
    /// <item>cada janela tem hora de acender (17h50–20h) e de apagar (21h30–1h30; algumas a noite toda; madrugadores 4h20–6h20);</item>
    /// <item>cores: lâmpada quente, LED branco morno e TV (azulada, piscando).</item>
    /// </list>
    /// Sem nenhuma Light: <see cref="Graphics.RenderMeshInstanced"/> de um quad com material Unlit (6 materiais = ~6 desenhos),
    /// só nas células no campo de visão e até o fim da névoa. De dia (<see cref="CicloDiaNoite.Noite"/> &lt; 0,15) nada é desenhado.
    /// Só LÊ o ciclo (<see cref="CicloDiaNoite.Hora"/>, <see cref="CicloDiaNoite.Noite"/>), não mexe nele.
    /// </summary>
    public class JanelasNoite : MonoBehaviour
    {
        /// <summary>Fração das casas pequenas com alguém acordado.</summary>
        public const float FRACAO_CASAS = 0.26f;
        /// <summary>Fração das janelas de prédio acesas.</summary>
        public const float FRACAO_PREDIO = 0.17f;
        /// <summary>Até este tanto de janelas o grupo conta como casa (1–2 janelas acesas); acima, prédio.</summary>
        public const int JANELAS_CASA = 10;
        /// <summary>Distância máxima (m) — além, a névoa já esconde.</summary>
        public const float DIST_MAX = 420f;
        /// <summary>Lado da célula de recorte (m).</summary>
        public const float CELULA = 64f;
        /// <summary>Brilho (HDR) de cada cor: quente, LED morno, TV.</summary>
        static readonly Color[] CORES =
        {
            new Color(1.00f, 0.66f, 0.30f) * 1.9f,
            new Color(1.00f, 0.86f, 0.62f) * 1.7f,
            new Color(0.55f, 0.70f, 1.00f) * 1.1f,
        };
        const int N_CORES = 3, N_TEX = 2;

        struct Janela { public Matrix4x4 m; public float liga, desliga; public byte mat; }
        class Celula { public Bounds b; public readonly List<int> idx = new List<int>(); }

        Janela[] janelas = new Janela[0];
        readonly List<Celula> celulas = new List<Celula>();
        bool[] acesa = new bool[0];
        Material[] mats;
        Mesh quad;
        readonly List<Matrix4x4>[] porMat = new List<Matrix4x4>[N_CORES * N_TEX];
        readonly Plane[] planos = new Plane[6];
        float proximaHora = -1f, ultimaHora = -99f;
        static readonly Unity.Profiling.ProfilerMarker PM = new Unity.Profiling.ProfilerMarker("PV.JanelasNoite");

        /// <summary>Para teste: vidros medidos, janelas sorteadas, acesas agora e desenhadas no último quadro.</summary>
        public static int Medidas, Sorteadas, AcesasAgora, DesenhadasUltimo;
        public static JanelasNoite Instancia { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("JanelasNoite.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != CargaCidade.CENA) return;
            new GameObject("JanelasNoite").AddComponent<JanelasNoite>();
        }

        void Awake()
        {
            Instancia = this;
            for (int i = 0; i < porMat.Length; i++) porMat[i] = new List<Matrix4x4>(512);
            Carregar();
            CriarMateriais();
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Desenhar;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Desenhar;
        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (mats != null) foreach (var m in mats) if (m != null) { Destroy(m.mainTexture); Destroy(m); }
        }

        // ------------------------------------------------ dados e sorteio

        static uint Hash(uint x) { x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16; return x; }
        static float Rnd(uint semente, uint canal) => (Hash(semente * 0x9E3779B9u + canal * 0x85EBCA6Bu + 0x1234u) & 0xFFFFFF) / 16777216f;

        void Carregar()
        {
            var ta = Resources.Load<TextAsset>("Noite/janelas_noite");
            if (ta == null) { Debug.LogWarning("[JanelasNoite] sem Resources/Noite/janelas_noite.bytes"); return; }
            var b = ta.bytes; int p = 0;
            int n = System.BitConverter.ToInt32(b, p); p += 4;
            // por vidro: pos(3) normal(3) cima(3) larg alt (11 floats) + grupo (int) + janela (int)
            var pos = new Vector3[n]; var nor = new Vector3[n]; var cim = new Vector3[n]; var tam = new Vector2[n];
            var grupo = new int[n]; var jan = new int[n];
            for (int i = 0; i < n; i++)
            {
                float F() { float v = System.BitConverter.ToSingle(b, p); p += 4; return v; }
                pos[i] = new Vector3(F(), F(), F()); nor[i] = new Vector3(F(), F(), F()); cim[i] = new Vector3(F(), F(), F());
                tam[i] = new Vector2(F(), F());
                grupo[i] = System.BitConverter.ToInt32(b, p); p += 4; jan[i] = System.BitConverter.ToInt32(b, p); p += 4;
            }
            Resources.UnloadAsset(ta);
            Medidas = n;

            // janelas (conjunto de vidros) por grupo (casa/prédio)
            var janelasDoGrupo = new Dictionary<int, HashSet<int>>();
            for (int i = 0; i < n; i++)
            {
                if (!janelasDoGrupo.TryGetValue(grupo[i], out var hs)) janelasDoGrupo[grupo[i]] = hs = new HashSet<int>();
                hs.Add(jan[i]);
            }
            // sorteio estável: quais janelas acendem
            var escolhida = new HashSet<int>();
            foreach (var kv in janelasDoGrupo)
            {
                uint g = (uint)kv.Key; var lista = new List<int>(kv.Value); lista.Sort();
                if (lista.Count <= JANELAS_CASA)
                {
                    if (Rnd(g, 1) >= FRACAO_CASAS) continue;
                    int quantas = Rnd(g, 2) < 0.6f || lista.Count == 1 ? 1 : 2;
                    for (int k = 0; k < quantas; k++) escolhida.Add(lista[(int)(Hash(g * 31u + (uint)k * 7919u) % (uint)lista.Count)]);
                }
                else
                    foreach (var j in lista) if (Rnd((uint)j, 3) < FRACAO_PREDIO) escolhida.Add(j);
            }

            var lj = new List<Janela>(); var mapa = new Dictionary<Vector2Int, Celula>();
            for (int i = 0; i < n; i++)
            {
                if (!escolhida.Contains(jan[i])) continue;
                uint s = (uint)jan[i];
                // horário da janela
                float liga, desliga; float r = Rnd(s, 4);
                if (r < 0.08f) { liga = 28.3f + Rnd(s, 5) * 1.2f; desliga = 30.2f + Rnd(s, 6) * 0.4f; }        // madrugador 4h18–5h30 → 6h12–6h36
                else
                {
                    liga = 17.8f + Rnd(s, 5) * 2.2f;                                                             // 17h48–20h
                    desliga = r < 0.18f ? 29.5f + Rnd(s, 6) * 1.0f : 21.5f + Rnd(s, 6) * 4.0f;                   // a noite toda / 21h30–1h30
                }
                float rc = Rnd(s, 7); int cor = rc < 0.58f ? 0 : rc < 0.88f ? 1 : 2;
                int tex = Rnd(s, 8) < 0.45f ? 1 : 0;
                var rot = Quaternion.LookRotation(-nor[i], cim[i]);   // o Quad do Unity se vê pelo -Z local = +normal (de fora)
                var m = Matrix4x4.TRS(pos[i], rot, new Vector3(tam[i].x, tam[i].y, 1f));
                int id = lj.Count;
                lj.Add(new Janela { m = m, liga = liga, desliga = desliga, mat = (byte)(cor * N_TEX + tex) });
                var chave = new Vector2Int(Mathf.FloorToInt(pos[i].x / CELULA), Mathf.FloorToInt(pos[i].z / CELULA));
                if (!mapa.TryGetValue(chave, out var c)) mapa[chave] = c = new Celula { b = new Bounds(pos[i], Vector3.one) };
                c.idx.Add(id); c.b.Encapsulate(new Bounds(pos[i], new Vector3(tam[i].x, tam[i].y, tam[i].x) + Vector3.one * 0.2f));
            }
            janelas = lj.ToArray(); acesa = new bool[janelas.Length];
            celulas.AddRange(mapa.Values);
            Sorteadas = janelas.Length;
            Debug.Log($"[JanelasNoite] {n} vidros medidos em {janelasDoGrupo.Count} casas/prédios; {janelas.Length} vidros sorteados em {celulas.Count} células");
        }

        // ------------------------------------------------ materiais (Unlit + textura feita aqui: luz mais forte no alto, cortina em parte)

        void CriarMateriais()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) { Debug.LogWarning("[JanelasNoite] sem shader URP Unlit"); return; }
            var prim = GameObject.CreatePrimitive(PrimitiveType.Quad); quad = prim.GetComponent<MeshFilter>().sharedMesh; Destroy(prim);
            var tex = new[] { Textura(false), Textura(true) };
            mats = new Material[N_CORES * N_TEX];
            for (int c = 0; c < N_CORES; c++)
                for (int t = 0; t < N_TEX; t++)
                {
                    var m = new Material(sh) { name = $"janela_noite_{c}_{t}", enableInstancing = true };
                    m.SetTexture("_BaseMap", tex[t]); m.mainTexture = tex[t];
                    m.SetColor("_BaseColor", CORES[c]);
                    mats[c * N_TEX + t] = m;
                }
        }

        /// <summary>32×64: claridade de teto (mais forte em cima, cai para baixo), bordas um pouco mais escuras; com cortina, panos laterais.</summary>
        static Texture2D Textura(bool cortina)
        {
            const int W = 32, H = 64;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = cortina ? "janela_noite_cortina" : "janela_noite_lisa" };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float teto = Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, v));
                    float borda = Mathf.Lerp(0.78f, 1f, Mathf.SmoothStep(0f, 0.18f, Mathf.Min(u, 1f - u)));
                    float k = teto * borda;
                    if (cortina)
                    {
                        float lado = Mathf.Min(u, 1f - u);
                        if (lado < 0.27f) k *= 0.55f + 0.18f * Mathf.Sin(u * 70f) * Mathf.Sin(u * 70f);   // pano com dobras
                    }
                    byte g = (byte)Mathf.RoundToInt(Mathf.Clamp01(k) * 255f);
                    px[y * W + x] = new Color32(g, g, g, 255);
                }
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        // ------------------------------------------------ horário

        void Update()
        {
            if (janelas.Length == 0) return;
            float h = CicloDiaNoite.Hora;
            if (Time.time < proximaHora && Mathf.Abs(Mathf.DeltaAngle(h * 15f, ultimaHora * 15f)) < 1.5f) return;   // a cada 1 s (ou se a hora pulou)
            proximaHora = Time.time + 1f; ultimaHora = h;
            float t = h < 12f ? h + 24f : h;
            bool noite = CicloDiaNoite.Noite > 0.15f;
            int n = 0;
            for (int i = 0; i < janelas.Length; i++)
            {
                bool on = noite && t >= janelas[i].liga && t < janelas[i].desliga;
                acesa[i] = on; if (on) n++;
            }
            AcesasAgora = n;
        }

        // ------------------------------------------------ desenho

        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            if (mats == null || quad == null || AcesasAgora == 0) { if (cam == Camera.main) DesenhadasUltimo = 0; return; }
            using (PM.Auto())
            {
                float noite = CicloDiaNoite.Noite;
                float brilho = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.7f, noite));
                float tv = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 2.3f, 0.37f) + 0.12f * Mathf.Sin(Time.time * 11f);
                for (int c = 0; c < N_CORES; c++)
                    for (int t = 0; t < N_TEX; t++)
                        mats[c * N_TEX + t].SetColor("_BaseColor", CORES[c] * (brilho * (c == 2 ? tv : 1f)));

                float dist = DIST_MAX;
                if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance > 50f) dist = Mathf.Min(dist, RenderSettings.fogEndDistance);
                if (Mundo.StreamingSetores.SemLonge) dist = Mathf.Min(dist, Mundo.Horizonte.NaAltura(Mundo.StreamingSetores.Medio, cam.transform.position.y) + 20f);   // 13/11 nevoa_altura rodada6: do telhado o médio sobe (na rua igual)
                if (cam.cameraType == CameraType.Game) dist *= 1f - .2f * Mundo.CenarioAndroid.Gpu;
                float d2max = dist * dist;
                GeometryUtility.CalculateFrustumPlanes(cam, planos);
                var olho = cam.transform.position;
                foreach (var l in porMat) l.Clear();
                foreach (var c in celulas)
                {
                    if (c.b.SqrDistance(olho) > d2max || !GeometryUtility.TestPlanesAABB(planos, c.b)) continue;
                    foreach (int i in c.idx) if (acesa[i]) porMat[janelas[i].mat].Add(janelas[i].m);
                }
                int total = 0;
                for (int k = 0; k < porMat.Length; k++)
                {
                    var lista = porMat[k]; if (lista.Count == 0) continue;
                    total += lista.Count;
                    var rp = new RenderParams(mats[k]) { camera = cam, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = gameObject.layer, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, worldBounds = new Bounds(olho, Vector3.one * (dist * 2f)) };
                    for (int ini = 0; ini < lista.Count; ini += 1023)
                        Graphics.RenderMeshInstanced(rp, quad, 0, lista, Mathf.Min(1023, lista.Count - ini), ini);
                }
                if (cam == Camera.main) DesenhadasUltimo = total;
            }
        }
    }
}

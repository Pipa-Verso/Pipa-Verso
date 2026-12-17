using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva — ETAPA 3 (poças). Poças rasas em rua e calçada perto da câmera (raio ~30 m), com anéis de gota quando chove,
    /// crescendo e secando com a umidade do chão (shader PipaVerse/PocaChuva lê _ChuvaUmidade/_ChuvaAgora). Uma poça por célula
    /// de ~6 m sorteada por hash da célula (sempre no mesmo lugar): o raio desce até o chão do cenário e só aceita piso plano
    /// (normal ≥ 0,985), de rua/calçada (material molhável do ChuvaChao, sem telhado/laje), a céu aberto (nada em cima) e fora de
    /// interior. O mapa não tem dado de escoamento/ponto baixo: a escolha é por piso plano, sem cobertura.
    /// Um conjunto fixo de quads (pool) é reaproveitado; nada é salvo na cena.
    /// </summary>
    [DefaultExecutionOrder(846)]
    public class ChuvaPocas : MonoBehaviour
    {
        struct Celula { public bool ok; public Vector3 pos; public Vector3 normal; public float tamanho; public float giro; }
        readonly Dictionary<long, Celula> cache = new Dictionary<long, Celula>();
        readonly List<MeshRenderer> pool = new List<MeshRenderer>();
        readonly List<(float d, Celula c)> candidatas = new List<(float, Celula)>();
        Material mat; Mesh quad; float proxima; Vector3 ultimoCentro = new Vector3(1e9f, 0, 0);
        static readonly int idAgora = Shader.PropertyToID("_ChuvaAgora"), idCeu = Shader.PropertyToID("_ChuvaCeuCor");
        /// <summary>Poças visíveis agora (para conferir).</summary>
        public static int Ativas { get; private set; }

        static ConfigChuva Cfg => ChuvaClima.Config != null ? ChuvaClima.Config : ConfigChuva.Carregar();

        void Start()
        {
            var baseMat = Resources.Load<Material>("Clima/PocaChuva");
            if (baseMat == null) { Debug.LogWarning("[Chuva] Resources/Clima/PocaChuva.mat não encontrado"); enabled = false; return; }
            mat = new Material(baseMat) { name = "PocaChuva_jogo" };
            quad = new Mesh { name = "poca_quad" };
            quad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            quad.RecalculateBounds();
            var pai = new GameObject("Pocas").transform; pai.SetParent(transform, false);
            for (int i = 0; i < Cfg.pocasMax; i++)
            {
                var go = new GameObject("poca_" + i, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(pai, false);
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                r.enabled = false; pool.Add(r);
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); if (quad != null) Destroy(quad); }

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;
        static float Hash(int x, int z, int k) { uint h = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ (uint)(k * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFFFF) / (float)0xFFFFFF; }

        Celula Calcular(int x, int z, float cel, ConfigChuva cfg, float alturaRef)
        {
            var c = new Celula();
            if (Hash(x, z, 1) > cfg.chancePoca) return c;
            var p = new Vector3((x + 0.15f + 0.7f * Hash(x, z, 2)) * cel, alturaRef + 30f, (z + 0.15f + 0.7f * Hash(x, z, 3)) * cel);
            if (!Physics.Raycast(p, Vector3.down, out var h, 90f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return c;
            if (h.normal.y < 0.985f) return c;
            if (!ChaoDeRuaDoColisor(h.collider)) return c;
            // a céu aberto: nada em cima (raio para cima e, para colisor de malha que só tem a face de cima, de cima para baixo)
            if (Physics.Raycast(h.point + Vector3.up * 0.3f, Vector3.up, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return c;
            foreach (var z2 in ZonaClima.Todas) if (z2 != null && z2.preset == PresetZona.Interior && z2.Contem(h.point + Vector3.up)) return c;
            c.ok = true; c.pos = h.point + h.normal * 0.015f; c.normal = h.normal;
            c.tamanho = Mathf.Lerp(cfg.tamanhoPoca.x, cfg.tamanhoPoca.y, Hash(x, z, 4));
            c.giro = Hash(x, z, 5) * 360f;
            return c;
        }

        /// <summary>
        /// O colisor é chão de rua/calçada onde pode ter poça (Renderer dele ou do pai, ChuvaChao.EhChaoDeRua). 06/11/2026 (agente SS):
        /// colisor separado do visual (cena de setor) usa a resposta gravada pelo pipeline com o objeto original (ColisorSetor).
        /// </summary>
        public static bool ChaoDeRuaDoColisor(Collider col)
        {
            var marca = PipaVerse.Mundo.ColisorSetor.De(col);
            if (marca != null) return marca.chaoDeRua;
            Renderer r = col.GetComponent<Renderer>();
            if (r == null) r = col.GetComponentInParent<Renderer>();
            return r != null && ChuvaChao.EhChaoDeRua(r);
        }

        void LateUpdate()
        {
            Shader.SetGlobalFloat(idAgora, ClimaHorario.Chuva);
            Shader.SetGlobalColor(idCeu, RenderSettings.fogColor);   // SetGlobalColor já converte para linear
            var cfg = Cfg; var cam = Camera.main;
            bool mostrar = cam != null && ChuvaChao.Umidade > 0.35f && !ChuvaGotas.Abrigada;
            if (!mostrar) { if (Ativas > 0) { foreach (var r in pool) r.enabled = false; Ativas = 0; } return; }
            if (Time.unscaledTime < proxima && (cam.transform.position - ultimoCentro).sqrMagnitude < 16f && Ativas > 0) return;
            proxima = Time.unscaledTime + 0.5f; ultimoCentro = cam.transform.position;
            if (cache.Count > 6000) cache.Clear();
            float cel = Mathf.Max(2f, cfg.celulaPoca); int n = Mathf.CeilToInt(cfg.raioPocas / cel);
            var o = cam.transform.position; int cx = Mathf.FloorToInt(o.x / cel), cz = Mathf.FloorToInt(o.z / cel);
            candidatas.Clear();
            int calculadas = 0;
            for (int dz = -n; dz <= n; dz++)
                for (int dx = -n; dx <= n; dx++)
                {
                    long k = Chave(cx + dx, cz + dz);
                    if (!cache.TryGetValue(k, out var c))
                    {
                        if (calculadas++ > 60) continue;                     // no máximo 60 raios por meio segundo
                        c = Calcular(cx + dx, cz + dz, cel, cfg, o.y); cache[k] = c;
                    }
                    if (!c.ok) continue;
                    float d = (c.pos - o).sqrMagnitude;
                    if (d < cfg.raioPocas * cfg.raioPocas) candidatas.Add((d, c));
                }
            candidatas.Sort((a, b) => a.d.CompareTo(b.d));
            int usadas = Mathf.Min(pool.Count, candidatas.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                var r = pool[i];
                if (i >= usadas) { r.enabled = false; continue; }
                var c = candidatas[i].c;
                r.transform.SetPositionAndRotation(c.pos, Quaternion.FromToRotation(Vector3.up, c.normal) * Quaternion.Euler(0f, c.giro, 0f));
                r.transform.localScale = new Vector3(c.tamanho, 1f, c.tamanho * 0.75f);
                r.enabled = true;
            }
            Ativas = usadas;
        }
    }
}

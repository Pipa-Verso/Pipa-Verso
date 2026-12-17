using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Efeitos de partícula sem asset (16/10/2026): poeira de objeto de rua derrubado, faísca de batida de carro e jato do hidrante,
    /// todos com o ParticleSystem do Unity, o material Resources/GTA4/FumacaMotor (menu "Pipa Verse/GTA4/Criar material da fumaça")
    /// e uma textura redonda gerada aqui. Sem o material, nada aparece (aviso 1×). No máximo <see cref="MAX_SIMULTANEOS"/> ao mesmo
    /// tempo; cada um se apaga sozinho.
    /// </summary>
    public static class EfeitosGTA4
    {
        public const int MAX_SIMULTANEOS = 8;
        static Material baseMat, matFumaca, matBrilho; static bool procurou; static Texture2D tex; static int vivos;

        /// <summary>Material transparente das partículas (com a textura redonda), ou null se o material não foi criado.</summary>
        public static Material Material()
        {
            if (!procurou)
            {
                procurou = true; baseMat = Resources.Load<Material>("GTA4/FumacaMotor");
                if (baseMat == null) { Debug.LogWarning("[GTA4/Efeitos] sem Resources/GTA4/FumacaMotor.mat: efeitos de partícula desligados (menu Pipa Verse/GTA4/Criar material da fumaça)"); return null; }
                matFumaca = new Material(baseMat); matFumaca.SetTexture("_BaseMap", Textura());
            }
            return matFumaca;
        }

        // faísca: mesmo material, cor quente forte (o shader é unlit: a cor da partícula já brilha)
        static Material MaterialBrilho()
        {
            if (matBrilho == null && Material() != null) { matBrilho = new Material(matFumaca); }
            return matBrilho;
        }

        /// <summary>Textura redonda e suave (alfa cai do centro para a borda).</summary>
        public static Texture2D Textura()
        {
            if (tex != null) return tex;
            const int n = 64; tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ParticulaRedonda" };
            var px = new Color32[n * n]; float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c; float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px); tex.Apply(false, true); return tex;
        }

        static ParticleSystem Novo(string nome, Vector3 pos, Quaternion rot, Material m, float duracaoTotal)
        {
            if (m == null || vivos >= MAX_SIMULTANEOS) return null;
            var go = new GameObject(nome); go.transform.SetPositionAndRotation(pos, rot);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            vivos++; go.AddComponent<FimEfeito>(); Object.Destroy(go, duracaoTotal);
            return ps;
        }

        class FimEfeito : MonoBehaviour { void OnDestroy() { vivos = Mathf.Max(0, vivos - 1); } }

        static Gradient Some(Color c, float alfa)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(alfa, 0f), new GradientAlphaKey(alfa * 0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>Poeira cinza no pé do objeto derrubado (uma rajada de 15, ~1 s).</summary>
        public static void Poeira(Vector3 pos)
        {
            var ps = Novo("Poeira_GTA4", pos + Vector3.up * 0.2f, Quaternion.Euler(-90f, 0f, 0f), Material(), 2.5f); if (ps == null) return;
            var m = ps.main; m.loop = false; m.duration = 0.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); m.startColor = new Color(0.62f, 0.58f, 0.52f, 0.5f); m.gravityModifier = 0.05f; m.maxParticles = 20;
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 15) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.4f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Some(new Color(0.62f, 0.58f, 0.52f), 0.5f);
            ps.Play();
        }

        /// <summary>Faíscas na batida de carro (ponto e direção para fora da batida), ~0,4 s.</summary>
        public static void Faisca(Vector3 pos, Vector3 paraFora)
        {
            var rot = paraFora.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(paraFora.normalized) : Quaternion.identity;
            var ps = Novo("Faisca_GTA4", pos, rot, MaterialBrilho(), 1.2f); if (ps == null) return;
            var m = ps.main; m.loop = false; m.duration = 0.1f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); m.startColor = new Color(1f, 0.78f, 0.35f, 1f); m.gravityModifier = 1f; m.maxParticles = 30;
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 45f; sh.radius = 0.05f;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Some(new Color(1f, 0.7f, 0.3f), 1f);
            ps.Play();
        }

        /// <summary>Jato d'água do hidrante arrancado: sobe ~3 m e cai por <paramref name="segundos"/> s.</summary>
        public static void JatoHidrante(Vector3 pos, float segundos = 20f)
        {
            var ps = Novo("JatoHidrante_GTA4", pos + Vector3.up * 0.4f, Quaternion.Euler(-90f, 0f, 0f), Material(), segundos + 3f); if (ps == null) return;
            var m = ps.main; m.loop = true; m.duration = segundos; m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f); m.startColor = new Color(0.82f, 0.9f, 1f, 0.6f); m.gravityModifier = 1f; m.maxParticles = 220;
            var e = ps.emission; e.rateOverTime = 120f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.06f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Some(new Color(0.82f, 0.9f, 1f), 0.6f);
            ps.Play();
            var parar = ps.gameObject.AddComponent<PararDepois>(); parar.em = segundos;
        }

        class PararDepois : MonoBehaviour
        {
            public float em; float t;
            void Update() { t += Time.deltaTime; if (t >= em) { var ps = GetComponent<ParticleSystem>(); if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); enabled = false; } }
        }
    }
}

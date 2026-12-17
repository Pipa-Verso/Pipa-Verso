using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Respingos de água: um único sistema de partículas reaproveitado (gotas balísticas com gravidade real que
    /// somem ao voltar à água) + névoa curta. <see cref="Em"/> emite proporcional à energia (0..2).
    /// </summary>
    public static class Respingo
    {
        static ParticleSystem gotas, nevoa;

        static Material Mat()
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(sh) { name = "Respingo" };
            // gota redonda de borda suave (gerada, sem arquivo)
            const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).magnitude / (N / 2);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3 - 2 * a);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            m.SetTexture("_BaseMap", t); m.mainTexture = t;
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3100;
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return m;
        }

        static ParticleSystem Criar(string nome, Material m, bool nevoaTipo)
        {
            var go = new GameObject(nome); Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = nevoaTipo ? 0.15f : 1f;
            main.startLifetime = nevoaTipo ? new ParticleSystem.MinMaxCurve(0.4f, 0.9f) : new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = nevoaTipo ? new ParticleSystem.MinMaxCurve(0.3f, 1.2f) : new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = nevoaTipo ? new ParticleSystem.MinMaxCurve(0.25f, 0.6f) : new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = nevoaTipo ? new Color(0.9f, 0.95f, 0.97f, 0.35f) : new Color(0.85f, 0.93f, 0.95f, 0.9f);
            var em = ps.emission; em.enabled = false;
            var shp = ps.shape; shp.enabled = true; shp.shapeType = ParticleSystemShapeType.Cone; shp.angle = nevoaTipo ? 60f : 28f; shp.radius = 0.15f;
            shp.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(nevoaTipo ? 0 : 0.6f, 1) });
            col.color = gr;
            if (!nevoaTipo)
            {   // gota morre ao bater na água/chão
                var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D;
                c.lifetimeLoss = 1f; c.quality = ParticleSystemCollisionQuality.Low;
            }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        /// <summary>Emite um respingo em p com energia 0..2.</summary>
        public static void Em(Vector3 p, float energia)
        {
            if (gotas == null)
            {
                var m = Mat();
                gotas = Criar("Respingo_gotas", m, false); nevoa = Criar("Respingo_nevoa", m, true);
            }
            energia = Mathf.Clamp(energia, 0f, 2f);
            var ep = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.02f, applyShapeToPosition = true };
            ep.velocity = Vector3.zero;
            int n = Mathf.RoundToInt(Mathf.Lerp(8, 220, energia / 2f));
            gotas.Emit(new ParticleSystem.EmitParams { position = p + Vector3.up * 0.02f, applyShapeToPosition = true }, n);
            nevoa.Emit(new ParticleSystem.EmitParams { position = p, applyShapeToPosition = true }, Mathf.RoundToInt(Mathf.Lerp(1, 18, energia / 2f)));
        }
    }
}

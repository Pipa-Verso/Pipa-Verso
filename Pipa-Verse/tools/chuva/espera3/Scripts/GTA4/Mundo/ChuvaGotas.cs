using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva — ETAPA 2 (gotas). MUN-03 do GTA IV: as gotas nascem num disco preso à câmera (adiantado para onde ela olha) e
    /// caem retas em riscos finos (Stretched Billboard: o comprimento vem da velocidade, como o motion blur da chuva do GTA).
    /// Dois sistemas de partículas (CPU, ParticleSystem — VFX Graph não está no projeto):
    ///  • PERTO (raio ~9 m): colidem com o mundo (qualidade baixa, cache de voxels): não atravessam marquise/telhado/laje e,
    ///    quando batem no chão perto da câmera, uma parte vira respingo (sub-emissor);
    ///  • LONGE (anel 9–28 m): sem colisão (leve) — dão o volume da chuva ao fundo.
    /// Quantidade, velocidade, espessura e opacidade pela intensidade (ClimaHorario.Chuva): garoa fina e rala, tempestade densa,
    /// rápida e inclinada pelo vento do jogo (o mesmo da pipa). Nada de gotas dentro de loja, em ZonaClima Interior nem embaixo
    /// d'água. Cor das gotas pela luz do céu/névoa do quadro (de noite não brilham).
    /// </summary>
    [DefaultExecutionOrder(850)]
    public class ChuvaGotas : MonoBehaviour
    {
        ParticleSystem perto, longe, respingos;
        ParticleSystemRenderer rPerto, rLonge;
        Material matGota, matRespingo;
        Jogo jogo; float proximaBusca;
        bool estavaFechado = true, estavaSoLonge;

        /// <summary>Gotas vivas agora (perto + longe), para medir.</summary>
        public static int Vivas { get; private set; }
        /// <summary>A câmera está num lugar sem chuva (loja, interior, embaixo d'água).</summary>
        public static bool Abrigada { get; private set; }

        static ConfigChuva Cfg => ChuvaClima.Config != null ? ChuvaClima.Config : ConfigChuva.Carregar();

        void Start()
        {
            var baseGota = Resources.Load<Material>("Clima/GotaChuva");
            var baseResp = Resources.Load<Material>("Clima/RespingoChuva");
            if (baseGota == null || baseResp == null) { Debug.LogWarning("[Chuva] materiais das gotas não encontrados em Resources/Clima"); enabled = false; return; }
            matGota = new Material(baseGota) { name = "GotaChuva_jogo" };
            matRespingo = new Material(baseResp) { name = "RespingoChuva_jogo" };
            var cfg = Cfg;
            float fracPerto = cfg.raioPerto * cfg.raioPerto / (cfg.raioLonge * cfg.raioLonge);
            respingos = CriarRespingos();
            perto = CriarGotas("Chuva_perto", Mathf.CeilToInt(cfg.gotasMax * fracPerto) + 200, cfg.raioPerto, 1f, true, out rPerto);
            longe = CriarGotas("Chuva_longe", Mathf.CeilToInt(cfg.gotasMax * (1f - fracPerto)) + 200, cfg.raioLonge, 1f - cfg.raioPerto / cfg.raioLonge, false, out rLonge);
            respingos.transform.SetParent(perto.transform, false);           // sub-emissor: filho de quem colide
            var sub = perto.subEmitters; sub.enabled = true;
            sub.AddSubEmitter(respingos, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, cfg.chanceRespingo);
        }

        void OnDestroy()
        {
            if (matGota != null) Destroy(matGota);
            if (matRespingo != null) Destroy(matRespingo);
        }

        ParticleSystem CriarGotas(string nome, int max, float raio, float espessuraAnel, bool colide, out ParticleSystemRenderer r)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true; m.playOnAwake = false; m.duration = 5f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.maxParticles = max;
            m.startSpeed = 0f; m.gravityModifier = 0f;
            m.startLifetime = 1f;
            m.startSize3D = false; m.startSize = 0.01f;
            m.startRotation = 0f;
            m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = raio; sh.radiusThickness = Mathf.Clamp01(espessuraAnel); sh.arc = 360f;
            sh.rotation = new Vector3(90f, 0f, 0f);                         // disco deitado
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = 0f; v.y = -20f; v.z = 0f;
            if (colide)
            {
                var c = ps.collision; c.enabled = true;
                c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D;
                c.quality = ParticleSystemCollisionQuality.Low;               // cache de voxels: barato
                c.voxelSize = 0.5f;
                c.lifetimeLoss = 1f; c.bounce = 0f; c.dampen = 1f;
                c.radiusScale = 0.5f; c.maxCollisionShapes = 64;
                c.enableDynamicColliders = false;                             // só o cenário (carros/gente não param a chuva)
                c.collidesWith = ~0; c.sendCollisionMessages = false;
            }
            r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1f; r.velocityScale = 0.016f; r.cameraVelocityScale = 0f;
            r.sharedMaterial = matGota;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.sortingFudge = 0f; r.minParticleSize = 0f; r.maxParticleSize = 1f;
            r.alignment = ParticleSystemRenderSpace.View;
            ps.Play();
            return ps;
        }

        ParticleSystem CriarRespingos()
        {
            var go = new GameObject("Chuva_respingos");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = false; m.playOnAwake = false; m.duration = 1f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 1500;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            m.startColor = new Color(1f, 1f, 1f, 0.5f);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var sh = ps.shape; sh.enabled = false;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.2f)));
            var cor = ps.colorOverLifetime; cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = matRespingo;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return ps;                                                       // não toca sozinho: só nasce pelo sub-emissor
        }

        /// <summary>Loja "no mapa" (vitrine para a rua): só a chuva de longe (anel ≥ raioPerto), que aparece pelo vidro;
        /// as paredes e o teto da loja escondem o resto pela profundidade.</summary>
        bool SoLonge => jogo != null && jogo.DentroDeLoja && !jogo.DentroDeSalaFechada;

        bool LugarFechado(Camera cam)
        {
            if (jogo == null && Time.unscaledTime >= proximaBusca) { proximaBusca = Time.unscaledTime + 2f; jogo = FindFirstObjectByType<Jogo>(); }
            if (jogo != null && jogo.DentroDeSalaFechada) return true;
            var p = cam.transform.position;
            foreach (var z in ZonaClima.Todas) if (z != null && z.preset == PresetZona.Interior && z.Contem(p)) return true;
            if (RenderSettings.fogMode != FogMode.Linear) return true;          // embaixo d'água (VisualSubmerso troca a névoa)
            return false;
        }

        void LateUpdate()
        {
            if (perto == null) return;
            var cam = Camera.main;
            float c = ClimaHorario.Chuva;
            bool fechado = cam == null || LugarFechado(cam);
            Abrigada = fechado;
            if (fechado || c <= 0.001f)
            {
                Taxa(perto, 0f); Taxa(longe, 0f);
                if (fechado && !estavaFechado) { perto.Clear(); longe.Clear(); respingos.Clear(); }   // entrou: some na hora
                estavaFechado = fechado;
                Vivas = perto.particleCount + longe.particleCount;
                return;
            }
            estavaFechado = false;
            var cfg = Cfg;

            // disco preso à câmera, adiantado para onde ela olha (no plano)
            var f = cam.transform.forward; f.y = 0f;
            f = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            var centro = cam.transform.position + f * cfg.adiantar + Vector3.up * cfg.alturaNascer;
            transform.SetPositionAndRotation(centro, Quaternion.identity);

            // intensidade → queda, quantidade, espessura, opacidade, inclinação
            float t = Mathf.Clamp01(c);
            float v = Mathf.Lerp(cfg.velocidadeQueda.x, cfg.velocidadeQueda.y, t);
            float altura = cfg.alturaNascer + 6f;                                   // até ~6 m abaixo da câmera
            float vida = altura / v;
            Vector3 vento = jogo != null ? jogo.VentoAqui(cam.transform.position) : Vector3.zero;
            vento.y = 0f;
            vento *= Mathf.Lerp(cfg.inclinacaoVento.x, cfg.inclinacaoVento.y, t);
            float vivasAlvo = cfg.gotasMax * Mathf.Lerp(0.12f, 1f, Mathf.Pow(t, 1.3f));   // garoa rala, tempestade cheia
            float fracPerto = cfg.raioPerto * cfg.raioPerto / (cfg.raioLonge * cfg.raioLonge);

            // cor: a luz do céu/névoa deste quadro (de noite as gotas não brilham), com um pouco de branco
            var luz = Color.Lerp(RenderSettings.fogColor, RenderSettings.ambientSkyColor * 2.2f, 0.5f);
            luz = Color.Lerp(luz, new Color(0.82f, 0.85f, 0.9f) * Mathf.Max(0.3f, 1f - CicloDiaNoite.Noite * 0.7f), 0.4f);
            luz.a = Mathf.Lerp(cfg.opacidade.x, cfg.opacidade.y, t);
            float esp = Mathf.Lerp(cfg.espessura.x, cfg.espessura.y, t);

            bool soLonge = SoLonge;
            if (soLonge && !estavaSoLonge) perto.Clear();
            estavaSoLonge = soLonge;
            Ajustar(perto, rPerto, soLonge ? 0f : vivasAlvo * fracPerto, vida, v, vento, luz, esp, cfg);
            Ajustar(longe, rLonge, vivasAlvo * (1f - fracPerto), vida, v, vento, luz, esp * 1.25f, cfg);
            Vivas = perto.particleCount + longe.particleCount;
        }

        static void Taxa(ParticleSystem ps, float r) { var em = ps.emission; em.rateOverTime = r; }

        static void Ajustar(ParticleSystem ps, ParticleSystemRenderer r, float vivas, float vida, float v, Vector3 vento, Color cor, float esp, ConfigChuva cfg)
        {
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.85f, vida * 1.1f);
            m.startColor = cor;
            m.startSize = new ParticleSystem.MinMaxCurve(esp * 0.7f, esp * 1.3f);
            var vel = ps.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(vento.x - 0.4f, vento.x + 0.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-v * 1.06f, -v * 0.94f);
            vel.z = new ParticleSystem.MinMaxCurve(vento.z - 0.4f, vento.z + 0.4f);
            r.velocityScale = cfg.riscoPorVelocidade;
            Taxa(ps, vivas / Mathf.Max(0.05f, vida));
        }
    }
}

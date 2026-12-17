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
    /// d'água. Cor das gotas pela luz do céu/névoa do quadro.
    /// 19/10/2026 (2c): MARQUISES das lojas (fachadas sem colisor: Reelo Pipas/Wear/Barbearia, Reelo Bikes e Skate) viram
    /// "caixas de chuva" (Resources/Clima/marquises_chuva.json, em coordenadas da raiz de cada loja) que SÓ A CHUVA enxerga —
    /// nada de colisor/camada nova: assim câmera, jogador, NPC, carro e todos os raios do jogo continuam iguais. A gota de perto
    /// que entra na projeção da caixa abaixo do topo some ali e respinga EM CIMA da marquise; ChuvaClima usa a mesma caixa para o
    /// som de chuva no telhado. NOITE: shader PipaVerse/GotaChuva acende a gota perto das luzes (16 luzes pontuais mais perto).
    /// </summary>
    [DefaultExecutionOrder(850)]
    public class ChuvaGotas : MonoBehaviour
    {
        ParticleSystem perto, longe, respingos;
        ParticleSystemRenderer rPerto, rLonge;
        Material matGota, matRespingo;
        Jogo jogo; float proximaBusca;
        bool estavaFechado = true, estavaSoLonge;

        // ---- marquises (caixas que só a chuva vê)
        [System.Serializable] class CaixaJson { public string loja; public string raiz; public float[] min; public float[] max; public string material; }
        [System.Serializable] class ListaJson { public CaixaJson[] caixas; }
        struct Caixa { public string loja; public Vector3 centro; public Quaternion rot; public Vector2 meia; public float topo; public bool metal; }
        static readonly System.Collections.Generic.List<Caixa> caixas = new System.Collections.Generic.List<Caixa>();
        static CaixaJson[] caixasJson; float proximaResolucao;
        ParticleSystem.Particle[] buf;
        /// <summary>Marquises (caixas de chuva) achadas na cena.</summary>
        public static int Marquises => caixas.Count;
        /// <summary>Nomes das lojas com marquise achada (para conferir).</summary>
        public static string ListaMarquises { get { var s = new System.Text.StringBuilder(); foreach (var c in caixas) s.Append(c.loja).Append(c.metal ? "" : " (lona)").Append("; "); return s.ToString(); } }
        /// <summary>Gotas paradas em marquise no último segundo (para conferir).</summary>
        public static int ParadasPorSegundo { get; private set; }
        int paradasConta; float paradasT;

        // ---- luzes nas gotas (noite)
        const int MAX_LUZES = 16;
        static readonly int idLuzPos = Shader.PropertyToID("_ChuvaLuzPos"), idLuzCor = Shader.PropertyToID("_ChuvaLuzCor"),
            idLuzN = Shader.PropertyToID("_ChuvaLuzN"), idPerto = Shader.PropertyToID("_ChuvaPerto");
        readonly Vector4[] luzPos = new Vector4[MAX_LUZES], luzCor = new Vector4[MAX_LUZES];
        Light[] luzesCena = new Light[0]; float proximaBuscaLuzes;
        readonly System.Collections.Generic.List<(float d, Light l)> luzesPerto = new System.Collections.Generic.List<(float, Light)>();
        /// <summary>Luzes que acendem as gotas agora (para conferir).</summary>
        public static int LuzesNasGotasAgora { get; private set; }

        /// <summary>Ponto debaixo de uma marquise de loja (até 6 m abaixo do topo)? Devolve se é de metal e a altura do teto.</summary>
        public static bool SobMarquise(Vector3 p, out bool metal, out float altura)
        {
            metal = false; altura = 0f;
            foreach (var c in caixas)
            {
                if (p.y >= c.topo || p.y < c.topo - 6f) continue;
                var l = Quaternion.Inverse(c.rot) * (p - c.centro);
                if (Mathf.Abs(l.x) <= c.meia.x && Mathf.Abs(l.z) <= c.meia.y) { metal = c.metal; altura = c.topo - p.y; return true; }
            }
            return false;
        }

        void ResolverMarquises()
        {
            if (Time.unscaledTime < proximaResolucao) return;
            proximaResolucao = Time.unscaledTime + 5f;
            if (caixasJson == null)
            {
                var ta = Resources.Load<TextAsset>("Clima/marquises_chuva");
                caixasJson = ta != null ? JsonUtility.FromJson<ListaJson>(ta.text)?.caixas : null;
                if (caixasJson == null) { caixasJson = new CaixaJson[0]; Debug.LogWarning("[Chuva] Resources/Clima/marquises_chuva.json não encontrado"); }
            }
            if (caixas.Count == caixasJson.Length) return;
            caixas.Clear();
            foreach (var j in caixasJson)
            {
                if (j.min == null || j.max == null || j.min.Length < 3 || j.max.Length < 3) continue;
                // 06/11/2026 (agente WW): a pose da raiz da loja vem do pacote (DadosSetoresCidade, marco PF_Shop_/PF_loja_): a fachada
                // pode estar numa célula ainda não carregada e o nome não prende mais a loja no núcleo. Sem pacote: procura como antes.
                Matrix4x4 M; float guinada;
                if (PipaVerse.Mundo.DadosSetoresCidade.Marco(j.raiz, out var mk)) { M = Matrix4x4.TRS(mk.p, mk.rot, mk.escala); guinada = mk.rot.eulerAngles.y; }
                else
                {
                    var r = GameObject.Find(j.raiz);
                    if (r == null) continue;
                    M = r.transform.localToWorldMatrix; guinada = r.transform.eulerAngles.y;
                }
                var mn = new Vector3(j.min[0], j.min[1], j.min[2]); var mx = new Vector3(j.max[0], j.max[1], j.max[2]);
                var cLocal = (mn + mx) * 0.5f; cLocal.y = mx.y;
                var cMundo = M.MultiplyPoint3x4(cLocal);
                caixas.Add(new Caixa
                {
                    loja = j.loja, rot = Quaternion.Euler(0f, guinada, 0f), centro = cMundo,
                    meia = new Vector2((mx.x - mn.x) * 0.5f, (mx.z - mn.z) * 0.5f), topo = cMundo.y,
                    metal = j.material != "lona"
                });
            }
            if (caixas.Count > 0) Debug.Log($"[Chuva] {caixas.Count} marquises de loja param a chuva: {ListaMarquises}");
        }

        /// <summary>Gota de perto dentro da projeção de uma marquise, abaixo do topo: some ali e (às vezes) respinga em cima.</summary>
        void PararNasMarquises(Vector3 cam, ConfigChuva cfg)
        {
            if (caixas.Count == 0 || perto.particleCount == 0) return;
            float r = cfg.raioPerto + cfg.adiantar + 12f;
            bool algumaPerto = false;
            foreach (var c in caixas) if ((c.centro - cam).sqrMagnitude < r * r) { algumaPerto = true; break; }
            if (!algumaPerto) return;
            if (buf == null || buf.Length < perto.main.maxParticles) buf = new ParticleSystem.Particle[perto.main.maxParticles];
            int n = perto.GetParticles(buf); bool mudou = false;
            for (int i = 0; i < n; i++)
            {
                var p = buf[i].position;
                foreach (var c in caixas)
                {
                    if (p.y >= c.topo || p.y < c.topo - 25f) continue;
                    var l = Quaternion.Inverse(c.rot) * (p - c.centro);
                    if (Mathf.Abs(l.x) > c.meia.x || Mathf.Abs(l.z) > c.meia.y) continue;
                    if (Random.value < cfg.chanceRespingo * 1.5f)
                    {
                        var s = buf[i]; s.position = new Vector3(p.x, c.topo + 0.02f, p.z);
                        perto.TriggerSubEmitter(1, ref s);
                    }
                    buf[i].remainingLifetime = -1f; mudou = true; paradasConta++;
                    break;
                }
            }
            if (mudou) perto.SetParticles(buf, n);
        }

        /// <summary>Até 16 luzes pontuais acesas mais perto da câmera (postes, lojas) → globais do shader GotaChuva.</summary>
        void LuzesNasGotas(Vector3 cam)
        {
            if (Time.unscaledTime >= proximaBuscaLuzes)
            {
                proximaBuscaLuzes = Time.unscaledTime + 3f;
                var todas = FindObjectsByType<Light>(FindObjectsSortMode.None);
                var l = new System.Collections.Generic.List<Light>();
                foreach (var x in todas) if (x.type == LightType.Point || x.type == LightType.Spot) l.Add(x);
                luzesCena = l.ToArray();
            }
            luzesPerto.Clear();
            foreach (var l in luzesCena)
            {
                if (l == null || !l.isActiveAndEnabled || l.intensity <= 0.01f) continue;
                float d = (l.transform.position - cam).sqrMagnitude;
                if (d < 45f * 45f) luzesPerto.Add((d, l));
            }
            luzesPerto.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Min(MAX_LUZES, luzesPerto.Count);
            LuzesNasGotasAgora = n;
            for (int i = 0; i < MAX_LUZES; i++)
            {
                if (i < n)
                {
                    var l = luzesPerto[i].l; float alc = Mathf.Max(1f, l.range);
                    var lp = l.transform.position;
                    // 21/10 (T27): a luz do poste tem força = E × altura² (≈80 num poste de 8,6 m) para iluminar a rua de verdade e é
                    // um spot para baixo. A gota não usa 1/d² nem cone: o próprio CicloDiaNoite devolve a força na escala de antes
                    // (≈2,2) e uma esfera só embaixo da luminária (a chuva acima da lâmpada não acende).
                    if (!CicloDiaNoite.LuzDePosteNaChuva(l, ref lp, ref alc, out float forca)) forca = l.intensity;
                    luzPos[i] = new Vector4(lp.x, lp.y, lp.z, 1f / (alc * alc));
                    var c = l.color.linear * (forca * 0.35f);
                    luzCor[i] = new Vector4(c.r, c.g, c.b, 0f);
                }
                else { luzPos[i] = new Vector4(0f, -9999f, 0f, 1f); luzCor[i] = Vector4.zero; }
            }
            Shader.SetGlobalVectorArray(idLuzPos, luzPos);
            Shader.SetGlobalVectorArray(idLuzCor, luzCor);
            Shader.SetGlobalFloat(idLuzN, n);
            // perto do jogador, à noite: a luz da cidade/vitrines que bate na chuva bem na frente da câmera
            float noite = Mathf.Clamp01(CicloDiaNoite.Noite);
            Shader.SetGlobalVector(idPerto, new Vector4(cam.x, cam.y, cam.z, 0.22f * noite));
        }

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
            sub.AddSubEmitter(respingos, ParticleSystemSubEmitterType.Manual, ParticleSystemSubEmitterProperties.InheritNothing, 1f);   // 1 = marquise
            ResolverMarquises();
        }

        void OnDestroy()
        {
            if (matGota != null) Destroy(matGota);
            if (matRespingo != null) Destroy(matRespingo);
            caixas.Clear();   // 04/11/2026: as marquises são da cena; a próxima carga acha de novo (e loga de novo)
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
            // luzes para o shader das gotas E das poças (que seguem molhadas depois da chuva)
            if (cam != null && (c > 0.001f || ChuvaChao.Umidade > 0.01f)) LuzesNasGotas(cam.transform.position);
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
            ResolverMarquises();
            PararNasMarquises(cam.transform.position, cfg);
            paradasT += Time.unscaledDeltaTime;
            if (paradasT >= 1f) { ParadasPorSegundo = paradasConta; paradasConta = 0; paradasT = 0f; }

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

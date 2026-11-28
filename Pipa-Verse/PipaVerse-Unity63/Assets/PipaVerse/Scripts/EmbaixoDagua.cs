using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Visual e som de "estar embaixo d'água" (18/10/2026). Liga sozinho quando a câmera principal entra no lago/riacho
    /// (<see cref="AguaMundo.Nivel"/>): neblina verde da água, absorção da cor, reflexos de luz no fundo, linha d'água na lente,
    /// gotas ao sair, bolhas saindo da cabeça, sujeira boiando e som abafado. Tudo pela MESMA câmera: três triângulos de tela
    /// (Resources/Agua/AguaTela.shader) e dois ParticleSystem — nenhuma câmera nova nem RenderTexture.
    /// Também segura a câmera embaixo d'água enquanto o jogador mergulha (<see cref="LimitarCamera"/>, chamado pelo CameraRig).
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class EmbaixoDagua : MonoBehaviour
    {
        const float DENSIDADE = 0.10f;                                     // neblina por metro (lago turvo: ~25 m de visão)
        static readonly Color COR = new Color(0.10f, 0.31f, 0.27f);
        static readonly Vector4 ABSORCAO = new Vector4(0.42f, 0.11f, 0.09f, 0); // vermelho some primeiro
        const float CAUSTICAS = 2.4f;
        const float FOLGA_CAMERA = 0.3f;                                   // câmera fica ao menos isto abaixo da superfície
        const float MOLHADO_S = 1.6f;                                      // gotas na lente depois de sair

        public static EmbaixoDagua Instancia { get; private set; }
        /// <summary>A câmera principal está embaixo d'água neste quadro.</summary>
        public static bool CameraSubmersa { get; private set; }

        Camera cam;
        readonly MeshRenderer[] telas = new MeshRenderer[3];
        Mesh triangulo;
        ParticleSystem bolhas, sujeira;
        ParticleSystem.Particle[] arr = new ParticleSystem.Particle[700];
        AudioLowPassFilter abafar;
        AudioSource somBolhas;
        AudioClip[] clipesBolhas;
        Jogador jogador; Mergulho mergulho; Transform cabeca; float tCabeca;
        float molhado, proxBafo = 1f, gotejo, nivelCam;
        bool estavaSubmersa, cabecaEstava;
        Vector3 ultimaCabeca;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (Instancia != null) return;
            var go = new GameObject("EmbaixoDagua");
            DontDestroyOnLoad(go);
            go.AddComponent<EmbaixoDagua>();
        }

        void Awake()
        {
            Instancia = this;
            triangulo = new Mesh { name = "TrianguloTela" };
            triangulo.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(3, -1, 0), new Vector3(-1, 3, 0) };
            triangulo.triangles = new[] { 0, 1, 2 };
            triangulo.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);     // nunca some no corte da câmera
            var sh = Resources.Load<Shader>("Agua/AguaTela");
            // modo 0 cáusticas (One One), 1 absorção (DstColor Zero), 2 neblina (SrcAlpha OneMinusSrcAlpha)
            var blends = new[] { (1, 1), (2, 0), (5, 10) };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("TelaAgua" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = triangulo;
                var mr = go.AddComponent<MeshRenderer>();
                if (sh != null)
                {
                    var m = new Material(sh) { name = "AguaTela" + i, renderQueue = 3100 + i };
                    m.SetFloat("_Modo", i); m.SetFloat("_Origem", blends[i].Item1); m.SetFloat("_Destino", blends[i].Item2);
                    mr.sharedMaterial = m;
                }
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                mr.enabled = false;
                telas[i] = mr;
            }
            var shP = Resources.Load<Shader>("Agua/AguaParticula");
            bolhas = CriarParticulas("Bolhas", shP, 0, 260);
            sujeira = CriarParticulas("Sujeira", shP, 1, 700);
            clipesBolhas = new[] { Resources.Load<AudioClip>("Agua/Bolhas1"), Resources.Load<AudioClip>("Agua/Bolhas2"), Resources.Load<AudioClip>("Agua/Bolhas3") };
            var sGo = new GameObject("SomBolhas"); sGo.transform.SetParent(transform, false);
            somBolhas = sGo.AddComponent<AudioSource>();
            somBolhas.playOnAwake = false; somBolhas.spatialBlend = 1f; somBolhas.minDistance = 1.5f; somBolhas.maxDistance = 15f; somBolhas.rolloffMode = AudioRolloffMode.Linear;
            Shader.SetGlobalFloat("_AguaMolhado", 0f);
        }

        void OnDestroy() { if (Instancia == this) { Instancia = null; CameraSubmersa = false; } }

        ParticleSystem CriarParticulas(string nome, Shader sh, int modo, int max)
        {
            var go = new GameObject(nome); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = true; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission; em.rateOverTime = 0f;
            var noise = ps.noise; noise.enabled = true; noise.quality = ParticleSystemNoiseQuality.Low;
            var shape = ps.shape;
            if (modo == 0)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.035f);
                main.gravityModifier = -0.09f;                                // empuxo: sobem acelerando
                main.startColor = new Color(0.85f, 0.95f, 1f, 0.85f);
                shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = 0.03f;
                shape.rotation = new Vector3(-90f, 0f, 0f);                   // cone apontando para cima
                noise.strength = 0.18f; noise.frequency = 1.6f; noise.scrollSpeed = 0.6f;
                var tam = ps.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.4f));
            }
            else
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.04f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.03f);
                main.gravityModifier = 0.002f;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.78f, 0.62f, 0.55f), new Color(0.55f, 0.62f, 0.48f, 0.35f));
                shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(14f, 7f, 14f);
                noise.strength = 0.05f; noise.frequency = 0.4f; noise.scrollSpeed = 0.1f;
                var cor = ps.colorOverLifetime; cor.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
                cor.color = g;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (sh != null) { var m = new Material(sh) { name = "AguaParticula" + modo }; m.SetFloat("_Modo", modo); r.sharedMaterial = m; }
            ps.Play();
            return ps;
        }

        /// <summary>
        /// Chamado pelo CameraRig: com o jogador mergulhado e a cabeça embaixo d'água, a câmera não sobe acima da superfície
        /// (sem isso ela subia para fora ao olhar para baixo e o mergulho era visto de cima). Encurta o braço da câmera ao longo dele mesmo.
        /// </summary>
        public static Vector3 LimitarCamera(Vector3 pivo, Vector3 pos)
        {
            var e = Instancia;
            if (e == null || e.mergulho == null || !e.mergulho.Submerso) return pos;
            float? n = AguaMundo.Nivel(pivo);
            if (n == null) return pos;
            // e fica perto da altura do mergulhador (olhando para baixo ela subia 3,5 m acima dele)
            float lim = Mathf.Min(n.Value - FOLGA_CAMERA, pivo.y + 1.1f);
            if (pivo.y > lim || pos.y <= lim) return pos;
            var d = pos - pivo;
            if (d.y <= 1e-4f) return pos;
            return pivo + d * ((lim - pivo.y) / d.y);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (jogador == null) { jogador = Jogador.Atual; if (jogador != null) mergulho = jogador.GetComponent<Mergulho>(); }
            if (cam == null) { Desligar(); return; }

            // 05/11/2026 (agente FF, ativação travada): a grade do lago não é montada no quadro da ativação (vai pela FilaCarga)
            if (AguaMundo.EsperarFila()) return;
            var cp = cam.transform.position;
            float? n = AguaMundo.Nivel(cp);
            bool sobreAgua = n != null;
            if (sobreAgua) nivelCam = n.Value;
            bool submersa = sobreAgua && cp.y < nivelCam + 0.01f;
            if (estavaSubmersa && !submersa) molhado = 1f;                  // acabou de sair: gotas na lente
            molhado = Mathf.Max(0f, molhado - dt / MOLHADO_S);
            CameraSubmersa = submersa;
            estavaSubmersa = submersa;

            bool perto = sobreAgua && cp.y < nivelCam + 0.8f;
            bool ligar = submersa || perto || molhado > 0f;
            for (int i = 0; i < 3; i++) if (telas[i] != null) telas[i].enabled = ligar && (i == 2 || submersa || perto);
            if (ligar)
            {
                transform.position = cp;
                Shader.SetGlobalFloat("_AguaNivel", sobreAgua ? nivelCam : -10000f);
                Shader.SetGlobalFloat("_AguaDensidade", DENSIDADE);
                Shader.SetGlobalColor("_AguaCor", COR);
                Shader.SetGlobalVector("_AguaAbsorcao", ABSORCAO);
                Shader.SetGlobalFloat("_AguaCausticas", CAUSTICAS);
                Shader.SetGlobalFloat("_AguaMolhado", molhado);
                Shader.SetGlobalVector("_AguaCamPos", cp);
            }

            Som(submersa, dt);
            Sujeira(submersa, cp);
            Bolhas(dt);
        }

        void Desligar()
        {
            foreach (var t in telas) if (t != null) t.enabled = false;
            CameraSubmersa = false;
        }

        void Som(bool submersa, float dt)
        {
            if (abafar == null)
            {
                var ouvinte = FindAnyObjectByType<AudioListener>();
                if (ouvinte == null) return;
                abafar = ouvinte.GetComponent<AudioLowPassFilter>();
                if (abafar == null) abafar = ouvinte.gameObject.AddComponent<AudioLowPassFilter>();
                abafar.cutoffFrequency = 22000f; abafar.lowpassResonanceQ = 1f; abafar.enabled = false;
            }
            float alvo = submersa ? 650f : 22000f;
            // abafa rápido ao entrar, abre um pouco mais devagar ao sair (ouvido com água)
            float k = 1f - Mathf.Exp(-dt * (submersa ? 14f : 5f));
            abafar.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(abafar.cutoffFrequency), Mathf.Log(alvo), k));
            abafar.enabled = abafar.cutoffFrequency < 21000f;
        }

        void Sujeira(bool submersa, Vector3 cp)
        {
            if (sujeira == null) return;
            sujeira.transform.position = cp + cam.transform.forward * 3f;
            var em = sujeira.emission; em.rateOverTime = submersa ? 70f : 0f;
            if (!submersa && sujeira.particleCount == 0) return;
            MatarAcima(sujeira, submersa ? nivelCam - 0.05f : -10000f);
        }

        Transform AcharCabeca()
        {
            if (jogador == null) return null;
            Transform melhor = null;
            foreach (var an in jogador.GetComponentsInChildren<Animator>(false))
                if (an.isHuman && an.GetBoneTransform(HumanBodyBones.Head) is Transform h && h.gameObject.activeInHierarchy) { melhor = h; break; }
            if (melhor == null)
                foreach (var t in jogador.GetComponentsInChildren<Transform>(false))
                    if (t.name.EndsWith("Head") && !t.name.Contains("Top")) { melhor = t; break; }
            return melhor;
        }

        void Bolhas(float dt)
        {
            if (bolhas == null) return;
            tCabeca -= dt;
            if (tCabeca <= 0f || cabeca == null || !cabeca.gameObject.activeInHierarchy) { cabeca = AcharCabeca(); tCabeca = 2f; }
            if (cabeca == null) { MatarAcima(bolhas, -10000f); return; }
            var boca = cabeca.position + jogador.transform.forward * 0.09f + Vector3.up * 0.02f;
            float? n = AguaMundo.Nivel(boca);
            bool dentro = n != null && boca.y < n.Value - 0.05f;
            float vel = dt > 0f ? (boca - ultimaCabeca).magnitude / dt : 0f; ultimaCabeca = boca;
            if (dentro && !cabecaEstava) { Soltar(boca, 45, 0.25f); TocarBolhas(boca, 0.55f); proxBafo = Random.Range(1.2f, 2.2f); }  // entrou: nuvem de bolhas
            if (dentro)
            {
                proxBafo -= dt;
                if (proxBafo <= 0f) { Soltar(boca, Random.Range(8, 15), 0.04f); TocarBolhas(boca, 0.35f); proxBafo = Random.Range(1.8f, 3.6f); }   // solta o ar pelo nariz/boca
                gotejo -= dt * (0.6f + Mathf.Min(vel, 2f) * 2.5f);              // fio de bolhinhas, mais nadando
                if (gotejo <= 0f) { Soltar(boca, 1, 0.02f); Soltar(boca - Vector3.up * Random.Range(0.4f, 1.1f), 1, 0.15f); gotejo = 0.35f; }
            }
            cabecaEstava = dentro;
            MatarAcima(bolhas, n != null ? n.Value - 0.01f : -10000f);
        }

        void Soltar(Vector3 p, int qtd, float espalha)
        {
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < qtd; i++) { ep.position = p + Random.insideUnitSphere * espalha; bolhas.Emit(ep, 1); }
        }

        void TocarBolhas(Vector3 p, float vol)
        {
            if (somBolhas == null || clipesBolhas == null || clipesBolhas.Length == 0) return;
            var c = clipesBolhas[Random.Range(0, clipesBolhas.Length)];
            if (c == null) return;
            somBolhas.transform.position = p;
            somBolhas.pitch = Random.Range(0.9f, 1.15f);
            somBolhas.PlayOneShot(c, vol);
        }

        // partícula que chega à superfície estoura (some) em vez de sair voando pelo ar
        void MatarAcima(ParticleSystem ps, float y)
        {
            int c = ps.particleCount;
            if (c == 0) return;
            if (arr.Length < c) arr = new ParticleSystem.Particle[c];
            int k = ps.GetParticles(arr, c);
            bool mudou = false;
            for (int i = 0; i < k; i++)
                if (arr[i].position.y > y && arr[i].remainingLifetime > 0f) { arr[i].remainingLifetime = 0f; mudou = true; }
            if (mudou) ps.SetParticles(arr, k);
        }
    }
}

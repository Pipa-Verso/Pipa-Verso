# Chuva 2c: edições na pasta de espera4 (marquises que só a chuva vê, gotas acesas perto das luzes, som de telhado/lona).
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera4")

def edit(p, pares):
    s = open(p, encoding='utf-8').read()
    for a, b in pares:
        assert a in s, (p, a[:80])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8', newline='').write(s)

edit('Scripts/GTA4/Mundo/ChuvaGotas.cs', [
("""    /// d'água. Cor das gotas pela luz do céu/névoa do quadro (de noite não brilham).
    /// </summary>""", """    /// d'água. Cor das gotas pela luz do céu/névoa do quadro.
    /// 19/10/2026 (2c): MARQUISES das lojas (fachadas sem colisor: Reelo Pipas/Wear/Barbearia, Reelo Bikes e Skate) viram
    /// "caixas de chuva" (Resources/Clima/marquises_chuva.json, em coordenadas da raiz de cada loja) que SÓ A CHUVA enxerga —
    /// nada de colisor/camada nova: assim câmera, jogador, NPC, carro e todos os raios do jogo continuam iguais. A gota de perto
    /// que entra na projeção da caixa abaixo do topo some ali e respinga EM CIMA da marquise; ChuvaClima usa a mesma caixa para o
    /// som de chuva no telhado. NOITE: shader PipaVerse/GotaChuva acende a gota perto das luzes (16 luzes pontuais mais perto).
    /// </summary>"""),
("""        bool estavaFechado = true, estavaSoLonge;""", """        bool estavaFechado = true, estavaSoLonge;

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
                var r = GameObject.Find(j.raiz);
                if (r == null || j.min == null || j.max == null || j.min.Length < 3 || j.max.Length < 3) continue;
                var t = r.transform;
                var mn = new Vector3(j.min[0], j.min[1], j.min[2]); var mx = new Vector3(j.max[0], j.max[1], j.max[2]);
                var cLocal = (mn + mx) * 0.5f; cLocal.y = mx.y;
                var cMundo = t.TransformPoint(cLocal);
                caixas.Add(new Caixa
                {
                    loja = j.loja, rot = Quaternion.Euler(0f, t.eulerAngles.y, 0f), centro = cMundo,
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
                    luzPos[i] = new Vector4(lp.x, lp.y, lp.z, 1f / (alc * alc));
                    var c = l.color.linear * (l.intensity * 0.35f);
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
        }"""),
("""            sub.AddSubEmitter(respingos, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, cfg.chanceRespingo);""",
"""            sub.AddSubEmitter(respingos, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, cfg.chanceRespingo);
            sub.AddSubEmitter(respingos, ParticleSystemSubEmitterType.Manual, ParticleSystemSubEmitterProperties.InheritNothing, 1f);   // 1 = marquise
            ResolverMarquises();"""),
("""            estavaFechado = false;
            var cfg = Cfg;""", """            estavaFechado = false;
            var cfg = Cfg;
            ResolverMarquises();
            LuzesNasGotas(cam.transform.position);
            PararNasMarquises(cam.transform.position, cfg);
            paradasT += Time.unscaledDeltaTime;
            if (paradasT >= 1f) { ParadasPorSegundo = paradasConta; paradasConta = 0; paradasT = 0f; }"""),
])

edit('Scripts/GTA4/Mundo/ChuvaClima.cs', [
("""        /// <summary>Altura do teto acima da câmera (m), quando coberto.</summary>""", """        /// <summary>…e é toldo de lona (som de chuva no telhado mais abafado).</summary>
        public static bool CobertoLona { get; private set; }
        /// <summary>Altura do teto acima da câmera (m), quando coberto.</summary>"""),
("""            var p = cam.transform.position + Vector3.up * 0.2f;
            if (Physics.Raycast""", """            var p = cam.transform.position + Vector3.up * 0.2f;
            CobertoLona = false;
            // marquises de loja (caixas que só a chuva vê): vale a cabeça do jogador OU a câmera
            if (jogador == null) jogador = FindFirstObjectByType<Jogador>();
            Vector3 cabeca = jogador != null ? jogador.Posicao + Vector3.up * 1.6f : p;
            if (ChuvaGotas.SobMarquise(cabeca, out bool mt, out float alt) || ChuvaGotas.SobMarquise(p, out mt, out alt))
            {
                Coberto = true; AlturaTeto = alt; CobertoMetal = mt; CobertoLona = !mt;
                return;
            }
            if (Physics.Raycast"""),
("""        float proximaCobertura;""", """        float proximaCobertura; Jogador jogador;"""),
])

edit('Scripts/Audio/SonsCidade.cs', [
("""            float telhado = GTA4.ChuvaClima.CobertoMetal && !dentro ? vT * Mathf.Clamp01(c * 1.6f) : 0f;""",
"""            // telhado: chapa/ACM = cheio; toldo de lona = mais baixo e abafado (mesmo som, passa-baixa)
            bool lona = GTA4.ChuvaClima.CobertoLona && !dentro;
            float telhado = (GTA4.ChuvaClima.CobertoMetal || lona) && !dentro ? vT * Mathf.Clamp01(c * 1.6f) * (lona ? 0.6f : 1f) : 0f;
            if (fTelhado != null) fTelhado.cutoffFrequency = Mathf.Lerp(fTelhado.cutoffFrequency, lona ? 2500f : 22000f, k);"""),
("""            chuvaTelhado = Laco(b.chuvaTelhadoMetal, 0f);""", """            chuvaTelhado = Laco(b.chuvaTelhadoMetal, 0f); fTelhado = Filtro(chuvaTelhado);"""),
("""        AudioLowPassFilter fFraca, fForte, fTrovoada;""", """        AudioLowPassFilter fFraca, fForte, fTrovoada, fTelhado;"""),
])
print('ok')

TROCAS = [
("""            if (apararNoAr) ApararAvoadas(kites);""","""            if (apararNoAr) ApararAvoadas(kites, dt);"""),
("""        void ApararAvoadas(Pipa[] kites)
        {
            for (int i = 0; i < kites.Length; i++)
            {
                var c = kites[i];
                if (c == null || !c.Avoada || c.cortadaT < apararDepoisDe) continue;
                int ns = c.PontosSobra(sobraBuf);
                if (ns < 2) continue;
                var cx = new Bounds(sobraBuf[0], Vector3.zero);
                for (int p = 1; p < ns; p++) cx.Encapsulate(sobraBuf[p]);
                cx.Expand(raioApararNoAr * 2f);
                for (int j = 0; j < kites.Length; j++)
                {
                    var k = kites[j];
                    if (k == null || k == c || !k.Active || k.leve || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;
                    if (MinDistancia(finos[j], nFino[j], sobraBuf, ns, out float fk, out _, out _, out _) > raioApararNoAr) continue;
                    c.ApararNoAr(k, fk);
                    break;
                }
            }
        }""","""        void ApararAvoadas(Pipa[] kites, float dt)
        {
            enroscoVistos.Clear();
            for (int i = 0; i < kites.Length; i++)
            {
                var c = kites[i];
                if (c == null || !c.Avoada || c.cortadaT < apararDepoisDe) continue;
                int ns = c.PontosSobra(sobraBuf);
                if (ns < 2) continue;
                var cx = new Bounds(sobraBuf[0], Vector3.zero);
                for (int p = 1; p < ns; p++) cx.Encapsulate(sobraBuf[p]);
                cx.Expand(Mathf.Max(raioApararNoAr, distAtravessou) * 2f);
                for (int j = 0; j < kites.Length; j++)
                {
                    var k = kites[j];
                    if (k == null || k == c || !k.Active || k.leve || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;
                    float d = MinDistancia(finos[j], nFino[j], sobraBuf, ns, out float fk, out float fs, out var pk, out var ps);
                    if (d > distAtravessou) continue;
                    // 07/12/2026 (reformulação do combate, item 13; vídeo 06.37.38): pegar a cortada no ar é ENROSCAR — a linha do jogador
                    // passa por cima/por baixo do pedaço de linha solta dela (troca de lado), cruzando com ângulo e velocidade. Encostar
                    // devagar ou correr junto ao longo da linha não pega (antes pegava sozinho a 0,5 m).
                    k.PontoNaLinha(fk, out var tk);
                    var ts = SobraTangente(ns, fs);
                    var nrm = Vector3.Cross(tk, ts);
                    float sen = nrm.magnitude;
                    var chave = (c, k);
                    enroscoVistos.Add(chave);
                    if (sen < 1e-3f) { ladoEnrosco.Remove(chave); continue; }
                    float lado = Vector3.Dot(ps - pk, nrm / sen);
                    bool lembra = ladoEnrosco.TryGetValue(chave, out var antes);
                    ladoEnrosco[chave] = (lado, Time.time);
                    if (!lembra) continue;
                    float dtl = Mathf.Max(dt, Time.time - antes.t);
                    bool trocou = Mathf.Sign(lado) != Mathf.Sign(antes.lado) && Mathf.Abs(lado) + Mathf.Abs(antes.lado) < 2f * distAtravessou;
                    float vel = (Mathf.Abs(lado) + Mathf.Abs(antes.lado)) / Mathf.Max(1e-3f, dtl);
                    if (!trocou || sen < Mathf.Sin(enroscoAnguloMin * Mathf.Deg2Rad) || vel < enroscoVelMin) continue;
                    Debug.Log($"[Enrosco] linha de {k.owner} enroscou a cortada de {c.owner}: ângulo {Mathf.Asin(Mathf.Min(1f, sen)) * Mathf.Rad2Deg:0}° vel {vel:0.0} m/s");
                    ladoEnrosco.Remove(chave);
                    c.ApararNoAr(k, fk);
                    break;
                }
            }
            // pares que não estão mais perto saem da memória
            velhosEnrosco.Clear();
            foreach (var kv in ladoEnrosco) if (!enroscoVistos.Contains(kv.Key)) velhosEnrosco.Add(kv.Key);
            foreach (var kk in velhosEnrosco) ladoEnrosco.Remove(kk);
        }
        /// <summary>07/12/2026 (item 13): ângulo mínimo (°) entre a linha e o pedaço solto da cortada para enroscar.</summary>
        public float enroscoAnguloMin = 30f;
        /// <summary>07/12/2026 (item 13): velocidade mínima (m/s) da linha atravessando o pedaço solto para enroscar.</summary>
        public float enroscoVelMin = 1.5f;
        readonly Dictionary<(Pipa, Pipa), (float lado, float t)> ladoEnrosco = new Dictionary<(Pipa, Pipa), (float, float)>();
        readonly HashSet<(Pipa, Pipa)> enroscoVistos = new HashSet<(Pipa, Pipa)>();
        readonly List<(Pipa, Pipa)> velhosEnrosco = new List<(Pipa, Pipa)>();
        Vector3 SobraTangente(int ns, float f)
        {
            float x = Mathf.Clamp01(f) * (ns - 1); int a = Mathf.Min(ns - 2, Mathf.FloorToInt(x));
            var t = sobraBuf[a + 1] - sobraBuf[a];
            return t.sqrMagnitude > 1e-8f ? t.normalized : Vector3.up;
        }"""),
]

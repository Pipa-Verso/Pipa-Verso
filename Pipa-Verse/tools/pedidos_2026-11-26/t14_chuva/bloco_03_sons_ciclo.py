# -*- coding: utf-8 -*-
# T14 bloco 3 — sons (SonsCidade, BancoSons, BancoSonsGerar, BancoSons.asset) e relógio/postes (CicloDiaNoite).
# Roda dentro do trocas.py (T, S, P já definidos).

# =================================================================== SonsCidade.cs — sai o som da chuva, telhado e trovões
SC = S + "Audio/SonsCidade.cs"
T(SC, """        AudioSource dia, passaros, noite, grilos, vento, agua;
        // chuva (18/10/2026, etapa 2): laços 2D com filtro (abafa dentro da loja / debaixo de teto) e trovões
        AudioSource chuvaFraca, chuvaForte, chuvaTelhado, trovoada;
        AudioLowPassFilter fFraca, fForte, fTrovoada, fTelhado;
        readonly AudioSource[] trovoes = new AudioSource[2]; readonly AudioLowPassFilter[] fTrovoes = new AudioLowPassFilter[2]; int proximoTrovao;
        float corteChuva = 22000f;
""", """        AudioSource dia, passaros, noite, grilos, vento, agua;
""")
T(SC, """            agua = Laco(b.embaixoDagua, 0f);
            chuvaFraca = Laco(b.chuvaFraca, 0f); fFraca = Filtro(chuvaFraca);
            chuvaForte = Laco(b.chuvaForte, 0f); fForte = Filtro(chuvaForte);
            chuvaTelhado = Laco(b.chuvaTelhadoMetal, 0f); fTelhado = Filtro(chuvaTelhado);
            trovoada = Laco(b.trovoada, 0f); fTrovoada = Filtro(trovoada);
            for (int i = 0; i < trovoes.Length; i++) { trovoes[i] = Fonte("trovao_" + i, false); fTrovoes[i] = Filtro(trovoes[i]); }
            // 18/11/2026 (T11): grupos do mixer (MixSom); volumes em Resources/ajustes_som.json
            foreach (var s in new[] { dia, passaros, noite, grilos, vento, agua, chuvaFraca, chuvaForte, chuvaTelhado, trovoada }) MixSom.Por(s, MixSom.Grupo.Ambiente);
            foreach (var s in trovoes) MixSom.Por(s, MixSom.Grupo.Ambiente);
""", """            agua = Laco(b.embaixoDagua, 0f);
            // 18/11/2026 (T11): grupos do mixer (MixSom); volumes em Resources/ajustes_som.json
            foreach (var s in new[] { dia, passaros, noite, grilos, vento, agua }) MixSom.Por(s, MixSom.Grupo.Ambiente);
""")
T(SC, """        static AudioLowPassFilter Filtro(AudioSource s)
        {
            var f = s.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f; f.lowpassResonanceQ = 1f;
            return f;
        }

""", "")
T(SC, """            passaros.volume = Mathf.Lerp(passaros.volume, aj.passaros * (1f - n) * fora * (1f - 0.9f * Mathf.Clamp01(GTA4.ClimaHorario.Chuva * 2f)), k);   // passarinho some na chuva""",
"""            passaros.volume = Mathf.Lerp(passaros.volume, aj.passaros * (1f - n) * fora, k);""")
T(SC, """            foreach (var c in criancas) c.volume = Mathf.Lerp(c.volume, aj.criancas * (1f - n) * (dentro ? 0f : 1f) * (1f - Mathf.Clamp01(GTA4.ClimaHorario.Chuva * 2f)), k);
            Chuva(dt, dentro, submerso);
        }
""", """            foreach (var c in criancas) c.volume = Mathf.Lerp(c.volume, aj.criancas * (1f - n) * (dentro ? 0f : 1f), k);
        }
""")
T(SC, """        /// <summary>Chuva (etapa 2): fraca e forte pela intensidade, telhado de metal debaixo de cobertura de metal, trovoada de
        /// fundo na tempestade; dentro da loja abafada (passa-baixa) e mais baixa; debaixo de teto um pouco abafada.</summary>
        void Chuva(float dt, bool dentro, bool submerso)
        {
            if (chuvaFraca == null) return;
            var cfg = GTA4.ChuvaClima.Config;
            float c = Mathf.Clamp01(GTA4.ClimaHorario.Chuva);
            float vf = cfg != null ? cfg.volumeChuvaFraca : 0.5f, vF = cfg != null ? cfg.volumeChuvaForte : 0.65f;
            float vT = cfg != null ? cfg.volumeTelhadoMetal : 0.7f, vTr = cfg != null ? cfg.volumeTrovoada : 0.35f;
            float abafa = dentro ? 0.4f : submerso ? 0.1f : 1f;
            bool coberto = GTA4.ChuvaClima.Coberto && !dentro;
            float fraca = vf * Suave(0f, 0.15f, c) * (1f - 0.55f * Suave(0.3f, 0.9f, c));
            float forte = vF * Suave(0.3f, 0.9f, c);
            // telhado: chapa/ACM = cheio; toldo de lona = mais baixo e abafado (mesmo som, passa-baixa)
            bool lona = GTA4.ChuvaClima.CobertoLona && !dentro;
            float telhado = (GTA4.ChuvaClima.CobertoMetal || lona) && !dentro ? vT * Mathf.Clamp01(c * 1.6f) * (lona ? 0.6f : 1f) : 0f;
            float fundo = vTr * Suave(0.75f, 0.95f, c);
            float k = 1f - Mathf.Exp(-dt * 2f);
            chuvaFraca.volume = Mathf.Lerp(chuvaFraca.volume, fraca * abafa, k);
            chuvaForte.volume = Mathf.Lerp(chuvaForte.volume, forte * abafa, k);
            chuvaTelhado.volume = Mathf.Lerp(chuvaTelhado.volume, telhado, k);
            trovoada.volume = Mathf.Lerp(trovoada.volume, fundo * abafa, k);
            if (fTelhado != null) fTelhado.cutoffFrequency = Mathf.Lerp(fTelhado.cutoffFrequency, lona ? 2500f : 22000f, k);
            float alvo = dentro ? 900f : submerso ? 400f : coberto ? 5000f : 22000f;
            corteChuva = Mathf.Lerp(corteChuva, alvo, 1f - Mathf.Exp(-dt * 4f));
            fFraca.cutoffFrequency = fForte.cutoffFrequency = fTrovoada.cutoffFrequency = corteChuva;
        }

        /// <summary>0 antes de a, 1 depois de b, curva suave no meio (Mathf.SmoothStep interpola ENTRE a e b — não serve aqui).</summary>
        static float Suave(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Trovão do relâmpago (RelampagoClima): chega depois de <paramref name="atraso"/> s; <paramref name="perto"/> 1 = perto
        /// (alto e seco), 0 = longe (baixo e abafado).</summary>
        public static void Trovao(float atraso, float perto)
        {
            if (inst == null || inst.b == null || inst.b.trovoes == null || inst.b.trovoes.Length == 0) return;
            var cfg = GTA4.ChuvaClima.Config;
            var s = inst.trovoes[inst.proximoTrovao]; var f = inst.fTrovoes[inst.proximoTrovao];
            inst.proximoTrovao = (inst.proximoTrovao + 1) % inst.trovoes.Length;
            bool dentro = inst.jogo != null && inst.jogo.DentroDeLoja;
            s.clip = BancoSons.Um(inst.b.trovoes);
            s.volume = (cfg != null ? cfg.volumeTrovao : 0.9f) * Mathf.Lerp(0.3f, 1f, perto) * (dentro ? 0.55f : 1f);
            s.pitch = Random.Range(0.9f, 1.05f) * Mathf.Lerp(0.85f, 1f, perto);
            f.cutoffFrequency = Mathf.Lerp(700f, 12000f, perto * perto) * (dentro ? 0.5f : 1f);
            s.PlayDelayed(Mathf.Max(0f, atraso));
        }

""", "")

# =================================================================== BancoSons.cs + Editor/BancoSonsGerar.cs + BancoSons.asset — saem os campos de chuva/trovão
BS = S + "Audio/BancoSons.cs"
T(BS, """        [Header("Chuva (18/10/2026, etapa 2)")]
        [Tooltip("Laços 2D: chuva fraca, chuva forte, chuva no telhado de metal, trovoada de fundo (tempestade).")]
        public AudioClip chuvaFraca, chuvaForte, chuvaTelhadoMetal, trovoada;
        [Tooltip("Trovões de uma vez (sem chuva/vento no fundo).")]
        public AudioClip[] trovoes;
""", "")
BG = P + "Editor/BancoSonsGerar.cs"
T(BG, """            // chuva (18/10/2026, etapa 2): laços longos em streaming; trovões curtos em memória
            b.chuvaFraca = Um(Achar(N, "Ambiance_Rain_Calm_Loop_Stereo.wav"), true);
            b.chuvaForte = Um(Achar(N, "Ambiance_Rain_Strong_Loop_Stereo.wav"), true);
            b.chuvaTelhadoMetal = Um(Achar(G, "Rain - Falling on a metal roof.wav"), true);
            b.trovoada = Um(Achar("Free Pack/", "Thunder strikes 30 second- Loop.wav"), true);
            b.trovoes = new[]
            {
                Um(Achar(G, "Thunder - Lightning - I - Without rain, wind, background noise.wav"), false),
                Um(Achar(G, "Thunder - Lightning - II - Without rain, wind, background noise.wav"), false),
                Um(Achar(G, "Thunder - Lightning - III - Without rain, wind, background noise.wav"), false),
            }.Where(c => c != null).ToArray();

""", "")
BA = P + "Resources/BancoSons.asset"   # as linhas dos campos que saíram (o asset fica sem referência aos .wav de chuva)
T(BA, """  chuvaFraca: {fileID: 8300000, guid: d6cb6466a567b4e47a2f8ae99e882edc, type: 3}
  chuvaForte: {fileID: 8300000, guid: 3a9e52985b9e3c54c9979718b76095ac, type: 3}
  chuvaTelhadoMetal: {fileID: 8300000, guid: 55f4a248971614a48b1eb946eed6f96d, type: 3}
  trovoada: {fileID: 8300000, guid: 7dc48ac47b618424f8d032a339525809, type: 3}
  trovoes:
  - {fileID: 8300000, guid: 5dc259388afd94d05952a752946634f5, type: 3}
  - {fileID: 8300000, guid: ff9a7dda9a9ac4232b2056d2cd2cc323, type: 3}
  - {fileID: 8300000, guid: f55b2ab1af7484d03a6556946e867287, type: 3}
""", "")

# =================================================================== CicloDiaNoite.cs — relógio sem ícone de chuva/tempestade; sai a luz do poste na gota
CD = S + "Mundo/CicloDiaNoite.cs"
T(CD, """        // 18/10/2026 (chuva, etapa 2): ícone do clima no relógio (nuvem, chuva, tempestade) por cima da bolinha
        RawImage relogioClima; Texture2D icNublado, icChuva, icTempestade; int climaMostrado = -1;""",
"""        // 18/10/2026: ícone do clima no relógio (nuvem) por cima da bolinha. 26/11/2026 (T14): sem chuva nem tempestade.
        RawImage relogioClima; Texture2D icNublado; int climaMostrado = -1;""")
T(CD, """        // 32 luzes, sem sombra na rua: custo de GPU igual — só muda a força). A chuva recebe a força antiga (FATOR_CHUVA).""",
"""        // 32 luzes, sem sombra na rua: custo de GPU igual — só muda a força).""")
T(CD, """        const float FATOR_CHUVA = 2.2f / E_ALVO;   // gota de chuva perto do poste: brilho de antes (não estoura de branco)
""", "")
T(CD, """        /// <summary>Para a chuva (ChuvaGotas): se a luz é de um poste, devolve a força equivalente para a gota (a escala da
        /// regra antiga, ≈2,2 no máximo) e, se for spot, troca a esfera da luz por uma que fica só embaixo da luminária
        /// (a chuva acima da lâmpada não acende).</summary>
        public static bool LuzDePosteNaChuva(Light l, ref Vector3 pos, ref float alcance, out float forca)
        {
            forca = 0f; var ci = Instancia;
            if (ci == null || l == null || !ci.indiceLuz.TryGetValue(l, out int k)) return false;
            int i = ci.luzDaLampada[k]; if (i < 0) return true;
            float h = ci.alturaLampada[i];
            forca = l.intensity / (h * h) * 2f * FATOR_CHUVA;
            if (l.type == LightType.Spot) { alcance = h * 0.75f; pos = ci.lampadas[i] + Vector3.down * alcance; }
            return true;
        }

""", "")
T(CD, """            icNublado = Resources.Load<Texture2D>("Icones/clima_nublado");
            icChuva = Resources.Load<Texture2D>("Icones/clima_chuva");
            icTempestade = Resources.Load<Texture2D>("Icones/clima_tempestade");
""", """            icNublado = Resources.Load<Texture2D>("Icones/clima_nublado");
""")
T(CD, """        /// <summary>0 limpo, 1 nublado, 2 chuva/garoa, 3 tempestade (ClimaHorario). Fora do limpo a bolinha fica cinza/azul/escura
        /// com o desenho branco da nuvem por cima.</summary>
        void AtualizarIconeClima()
        {
            if (relogioClima == null) return;
            float c = GTA4.ClimaHorario.Chuva;
            int e = GTA4.ClimaHorario.Atual == GTA4.TipoClima.Tempestade ? 3 : c > 0.02f ? 2 : GTA4.ClimaHorario.Nublado > 0.5f ? 1 : 0;
            if (e == climaMostrado) return;
            climaMostrado = e;
            if (e == 0) { relogioClima.enabled = false; minutoMostrado = -1; return; }   // volta o sol/lua no próximo quadro
            relogioClima.texture = e == 3 ? icTempestade : e == 2 ? icChuva : icNublado;
            relogioClima.enabled = relogioClima.texture != null;
            relogioIcone.color = e == 3 ? new Color(0.27f, 0.25f, 0.38f) : e == 2 ? new Color(0.29f, 0.48f, 0.72f) : new Color(0.55f, 0.6f, 0.68f);
        }""", """        /// <summary>0 limpo, 1 nublado (ClimaHorario). Nublado: a bolinha fica cinza com o desenho branco da nuvem por cima.</summary>
        void AtualizarIconeClima()
        {
            if (relogioClima == null) return;
            int e = GTA4.ClimaHorario.Nublado > 0.5f ? 1 : 0;
            if (e == climaMostrado) return;
            climaMostrado = e;
            if (e == 0) { relogioClima.enabled = false; minutoMostrado = -1; return; }   // volta o sol/lua no próximo quadro
            relogioClima.texture = icNublado;
            relogioClima.enabled = relogioClima.texture != null;
            relogioIcone.color = new Color(0.55f, 0.6f, 0.68f);
        }""")

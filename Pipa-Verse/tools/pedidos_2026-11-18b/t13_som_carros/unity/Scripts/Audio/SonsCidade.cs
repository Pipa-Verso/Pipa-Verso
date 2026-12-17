using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Audio
{
    /// <summary>
    /// Sons da Reelo City (13/10/2026, Eduardo: "sons de tudo o que tem na cidade para ficar mais real"), com os pacotes grátis
    /// importados (<see cref="BancoSons"/>). Leve para PC fraco: poucas fontes reaproveitadas, só o que está perto do jogador toca.
    ///  • ambiente 2D: cidade e passarinhos de dia, noite e grilos à noite (CicloDiaNoite.Noite), vento que cresce com a altura;
    ///    abafado dentro das lojas e embaixo d'água;
    ///  • molecada brincando (3D) onde as crianças empinam: Praça do Vento, Pracinha da Vila, Arena e Laje Nova (só de dia);
    ///  • trânsito: 6 fontes de motor que vão para os carros mais perto (tom pela velocidade) e buzina de vez em quando;
    ///  • passos do jogador pelo tipo de chão (asfalto/pedra, grama, terra, madeira, metal, piso, areia, água) e o pouso do pulo;
    ///  • cães latindo, gatos miando e galinhas perto do jogador; água (cair, sair, mergulhar, embaixo d'água);
    ///  • chamados de fora: golpes (<see cref="GolpeNoAr"/>, <see cref="Acerto"/>), elevador, moedas da loja.
    /// </summary>
    public class SonsCidade : MonoBehaviour
    {
        static SonsCidade inst;
        BancoSons b;
        Jogador jogador;
        Mergulho mergulho;
        Jogo jogo;

        AudioSource dia, passaros, noite, grilos, vento, agua;
        // chuva (18/10/2026, etapa 2): laços 2D com filtro (abafa dentro da loja / debaixo de teto) e trovões
        AudioSource chuvaFraca, chuvaForte, chuvaTelhado, trovoada;
        AudioLowPassFilter fFraca, fForte, fTrovoada, fTelhado;
        readonly AudioSource[] trovoes = new AudioSource[2]; readonly AudioLowPassFilter[] fTrovoes = new AudioLowPassFilter[2]; int proximoTrovao;
        float corteChuva = 22000f;
        readonly List<AudioSource> criancas = new List<AudioSource>();
        readonly List<AudioSource> soltos = new List<AudioSource>();
        int proximoSolto;

        // trânsito
        const int MOTORES = 6;
        const float RAIO_MOTOR = 45f;
        readonly AudioSource[] motores = new AudioSource[MOTORES];
        readonly Motorista[] motorDe = new Motorista[MOTORES];
        Motorista[] carros = new Motorista[0];
        float tCarros, tMotores, tBuzina = 20f;

        // animais
        readonly List<Transform> caes = new List<Transform>(), gatos = new List<Transform>(), galinhas = new List<Transform>();
        float tBichos, tCao = 6f, tGato = 12f, tGalinha = 4f;

        // moradores (tosse, pigarro, risada, suspiro perto do jogador)
        VidaNpc[] moradores = new VidaNpc[0];
        float tMorador = 10f;

        // passos
        float passoAndado, noArT, tOuvinte;
        bool estavaNoChao = true, estavaNadando, estavaSubmerso;
        Vector3 ultimaPos;
        readonly Dictionary<int, int> chaoDe = new Dictionary<int, int>();

        static readonly Vector3[] LugaresCriancas =
        {
            new Vector3(775f, 1.5f, 36f), new Vector3(-26f, 7f, -26f), new Vector3(371f, 4f, 49f), new Vector3(-33.5f, 1.5f, 233f),
        };

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Subir() => CargaCidade.Sempre("SonsCidade.Subir", SubirNaCarga);
        static void SubirNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity" || inst != null) return;
            if (BancoSons.Atual == null) { Debug.LogWarning("[SonsCidade] Resources/BancoSons não encontrado"); return; }
            new GameObject("SonsCidade").AddComponent<SonsCidade>();
        }

        void Awake()
        {
            inst = this;
            b = BancoSons.Atual;
            dia = Laco(b.ambienteDia, 0f);
            passaros = Laco(b.passarosDia, 0f);
            noite = Laco(b.ambienteNoite, 0f);
            grilos = Laco(b.grilosNoite, 0f);
            vento = Laco(b.vento, 0f);
            agua = Laco(b.embaixoDagua, 0f);
            chuvaFraca = Laco(b.chuvaFraca, 0f); fFraca = Filtro(chuvaFraca);
            chuvaForte = Laco(b.chuvaForte, 0f); fForte = Filtro(chuvaForte);
            chuvaTelhado = Laco(b.chuvaTelhadoMetal, 0f); fTelhado = Filtro(chuvaTelhado);
            trovoada = Laco(b.trovoada, 0f); fTrovoada = Filtro(trovoada);
            for (int i = 0; i < trovoes.Length; i++) { trovoes[i] = Fonte("trovao_" + i, false); fTrovoes[i] = Filtro(trovoes[i]); }
            // 18/11/2026 (T11): grupos do mixer (MixSom); volumes em Resources/ajustes_som.json
            foreach (var s in new[] { dia, passaros, noite, grilos, vento, agua, chuvaFraca, chuvaForte, chuvaTelhado, trovoada }) MixSom.Por(s, MixSom.Grupo.Ambiente);
            foreach (var s in trovoes) MixSom.Por(s, MixSom.Grupo.Ambiente);
            foreach (var p in LugaresCriancas)
            {
                var s = Laco(b.criancasBrincando, 0f, p);
                MixSom.Rolloff(s, AjustesSom.Atual.criancasMin, AjustesSom.Atual.criancasMax); MixSom.Por(s, MixSom.Grupo.Ambiente);   // T11: 8–70 m linear → some em 40 m
                s.time = Random.Range(0f, s.clip != null ? s.clip.length * 0.9f : 0f);
                criancas.Add(s);
            }
            for (int i = 0; i < MOTORES; i++)
            {
                var s = Laco(b.motorAndando, 0f, Vector3.zero);
                s.minDistance = 4f; s.maxDistance = RAIO_MOTOR; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0.3f;
                s.Stop();
                MixSom.Por(s, MixSom.Grupo.Veiculos);   // T11: grupo Veiculos (volumes do trânsito = T13)
                motores[i] = s;
            }
            for (int i = 0; i < 10; i++)
            {
                var s = Fonte("solto_" + i, true);
                soltos.Add(s);
            }
            // 18/11/2026 (T13): motor dos carros do trânsito passando perto — pool próprio (ver SomVeiculos), mesma vida deste objeto
            if (GetComponent<SomVeiculos>() == null) gameObject.AddComponent<SomVeiculos>();
        }

        void OnDestroy() { if (inst == this) inst = null; }

        static AudioLowPassFilter Filtro(AudioSource s)
        {
            var f = s.gameObject.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f; f.lowpassResonanceQ = 1f;
            return f;
        }

        AudioSource Fonte(string nome, bool em3D)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = em3D ? 1f : 0f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            return s;
        }

        AudioSource Laco(AudioClip c, float vol, Vector3? onde = null)
        {
            var s = Fonte(c != null ? c.name : "vazio", onde.HasValue);
            if (onde.HasValue) s.transform.position = onde.Value;
            s.clip = c; s.loop = true; s.volume = vol;
            if (c != null) s.Play();
            return s;
        }

        /// <summary>Som de uma vez num ponto (3D) — fontes reaproveitadas em roda.</summary>
        AudioSource Tocar(AudioClip c, Vector3 onde, float vol, float min = 2f, float max = 35f, float tom = 1f, float atraso = 0f, MixSom.Grupo grupo = MixSom.Grupo.Efeitos)
        {
            if (c == null) return null;
            var s = soltos[proximoSolto];
            proximoSolto = (proximoSolto + 1) % soltos.Count;
            s.transform.position = onde;
            s.clip = c; s.volume = vol; s.pitch = tom;
            MixSom.Rolloff(s, min, max); MixSom.Por(s, grupo);   // T11: some em max (o Logarithmic ficava a −20 dB em qualquer distância)
            if (atraso > 0f) s.PlayDelayed(atraso); else s.Play();
            return s;
        }

        static Vector3 Ouvido => Camera.main != null ? Camera.main.transform.position : Vector3.zero;

        void Update()
        {
            if (jogador == null) { jogador = Jogador.Atual; if (jogador != null) { mergulho = jogador.GetComponent<Mergulho>(); ultimaPos = jogador.Posicao; } }
            if (jogo == null) jogo = FindFirstObjectByType<Jogo>();
            float dt = Time.deltaTime;
            tOuvinte -= dt;
            if (tOuvinte <= 0f)
            {
                tOuvinte = 3f;
                var ouv = Object.FindAnyObjectByType<AudioListener>();
                if (ouv == null && Camera.main != null) ouv = Camera.main.gameObject.AddComponent<AudioListener>();
                if (ouv != null && ouv.GetComponent<LimitadorSaida>() == null) ouv.gameObject.AddComponent<LimitadorSaida>();   // T11: teto −1,5 dBFS na saída
            }
            Ambiente(dt);
            Transito(dt);
            Bichos(dt);
            Passos();
            Agua();
        }

        // ------------------------------------------------------------------ ambiente
        void Ambiente(float dt)
        {
            float n = Mathf.Clamp01(CicloDiaNoite.Noite);
            bool dentro = jogo != null && jogo.DentroDeLoja;
            bool submerso = mergulho != null && mergulho.Submerso;
            float fora = dentro ? 0.12f : submerso ? 0.15f : 1f;
            float alt = jogador != null ? Mathf.Clamp01((jogador.Posicao.y - 8f) / 45f) : 0f;
            float k = 1f - Mathf.Exp(-dt * 1.5f);
            var aj = AjustesSom.Atual;   // T11 (18/11): ruído bem mais baixo — era dia .32, pássaros .22, grilos .22, crianças .55
            dia.volume = Mathf.Lerp(dia.volume, aj.ambienteDia * (1f - n) * fora, k);
            passaros.volume = Mathf.Lerp(passaros.volume, aj.passaros * (1f - n) * fora * (1f - 0.9f * Mathf.Clamp01(GTA4.ClimaHorario.Chuva * 2f)), k);   // passarinho some na chuva
            noite.volume = Mathf.Lerp(noite.volume, aj.ambienteNoite * n * fora, k);
            grilos.volume = Mathf.Lerp(grilos.volume, aj.grilos * n * fora, k);
            vento.volume = Mathf.Lerp(vento.volume, (0.06f + 0.5f * alt) * fora, k);
            agua.volume = Mathf.Lerp(agua.volume, submerso ? 0.6f : 0f, 1f - Mathf.Exp(-dt * 4f));
            foreach (var c in criancas) c.volume = Mathf.Lerp(c.volume, aj.criancas * (1f - n) * (dentro ? 0f : 1f) * (1f - Mathf.Clamp01(GTA4.ClimaHorario.Chuva * 2f)), k);
            Chuva(dt, dentro, submerso);
        }

        /// <summary>Chuva (etapa 2): fraca e forte pela intensidade, telhado de metal debaixo de cobertura de metal, trovoada de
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

        // ------------------------------------------------------------------ trânsito
        void Transito(float dt)
        {
            // 18/11/2026 (T13): o motor dos carros passou para o SomVeiculos; o antigo abaixo só volta com SomVeiculos.Ativo = false (A/B)
            if (SomVeiculos.Ativo) { PararMotoresAntigos(); BuzinaDeVezEmQuando(dt); return; }
            tCarros -= dt;
            if (tCarros <= 0f) { tCarros = 3f; carros = FindObjectsByType<Motorista>(FindObjectsSortMode.None); }
            var o = Ouvido;
            tMotores -= dt;
            if (tMotores <= 0f)
            {
                tMotores = 0.3f;
                // os MOTORES carros mais perto, dentro do raio
                var perto = new List<(float d, Motorista m)>();
                foreach (var m in carros)
                {
                    if (m == null || !m.isActiveAndEnabled) continue;
                    float d = (m.transform.position - o).sqrMagnitude;
                    if (d < RAIO_MOTOR * RAIO_MOTOR) perto.Add((d, m));
                }
                perto.Sort((x, y) => x.d.CompareTo(y.d));
                for (int i = 0; i < MOTORES; i++)
                {
                    var m = i < perto.Count ? perto[i].m : null;
                    if (motorDe[i] == m) continue;
                    motorDe[i] = m;
                    if (m == null) { motores[i].Stop(); continue; }
                    motores[i].time = Random.Range(0f, 1f);
                    if (!motores[i].isPlaying) motores[i].Play();
                }
            }
            for (int i = 0; i < MOTORES; i++)
            {
                var m = motorDe[i]; var s = motores[i];
                if (m == null) continue;
                s.transform.position = m.transform.position + Vector3.up * 0.6f;
                bool andando = m.v > 0.6f;
                var clip = andando ? b.motorAndando : b.motorParado;
                if (clip != null && s.clip != clip) { s.clip = clip; s.Play(); }
                s.pitch = andando ? Mathf.Lerp(0.85f, 1.35f, m.v / 15f) : 1f;
                s.volume = andando ? 0.55f : 0.35f;
            }
            BuzinaDeVezEmQuando(dt);
        }

        void PararMotoresAntigos()
        {
            for (int i = 0; i < MOTORES; i++)
                if (motorDe[i] != null || motores[i].isPlaying) { motorDe[i] = null; motores[i].Stop(); }
        }

        /// <summary>Buzina de vez em quando, de um carro parado perto (com o SomVeiculos, procurado na lista do trânsito).</summary>
        void BuzinaDeVezEmQuando(float dt)
        {
            tBuzina -= dt;
            if (tBuzina > 0f) return;
            tBuzina = Random.Range(25f, 60f);
            Motorista parado = null;
            if (SomVeiculos.Ativo) parado = SomVeiculos.CarroParadoPerto(Ouvido, RAIO_MOTOR);
            else foreach (var m in motorDe) if (m != null && m.v < 1f) { parado = m; break; }
            if (parado != null) Tocar(BancoSons.Um(b.buzina), parado.transform.position + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f), grupo: MixSom.Grupo.Veiculos);
        }

        // ------------------------------------------------------------------ animais
        void Bichos(float dt)
        {
            tBichos -= dt;
            if (tBichos <= 0f)
            {
                tBichos = 8f;
                caes.Clear(); gatos.Clear(); galinhas.Clear();
                // (por componente e pela raiz de cada bando: nada de varrer os milhares de objetos da cena)
                foreach (var c in FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)) caes.Add(c.transform);
                foreach (var c in FindObjectsByType<PipaVerse.Demo.Cachorro>(FindObjectsSortMode.None)) caes.Add(c.transform);
                Filhos("Gatos", gatos);
                Filhos("Galinhas", galinhas);
                moradores = FindObjectsByType<VidaNpc>(FindObjectsSortMode.None);
            }
            if (jogador == null) return;
            var p = jogador.Posicao;
            tCao -= dt; tGato -= dt; tGalinha -= dt;
            var aj = AjustesSom.Atual;   // T11 (18/11): bichos/moradores mais baixos e mais espaçados (cão era .7 a cada 9–22 s, galinha .45 a cada 4–10 s)
            if (tCao <= 0f) { tCao = Random.Range(aj.caoIntervaloMin, aj.caoIntervaloMax); Bicho(caes, p, aj.caoMax, b.cao, aj.cao, 4f, aj.caoMax); }
            if (tGato <= 0f) { tGato = Random.Range(14f, 30f); Bicho(gatos, p, 25f, b.gato, aj.gato, 2f, 25f); }
            if (tGalinha <= 0f) { tGalinha = Random.Range(aj.galinhaIntervaloMin, aj.galinhaIntervaloMax); Bicho(galinhas, p, 25f, b.galinha, aj.galinha, 2f, 22f); }
            tMorador -= dt;
            if (tMorador <= 0f) { tMorador = Random.Range(aj.moradorIntervaloMin, aj.moradorIntervaloMax); Morador(p); }
        }

        /// <summary>Um morador perto solta um som de gente: quem está conversando ri; os outros tossem, pigarreiam ou suspiram.</summary>
        void Morador(Vector3 p)
        {
            VidaNpc escolhido = null; int vistos = 0;
            foreach (var v in moradores)
            {
                if (v == null || !v.isActiveAndEnabled || (v.transform.position - p).sqrMagnitude > AjustesSom.Atual.moradorRaio * AjustesSom.Atual.moradorRaio) continue;
                if (Random.Range(0, ++vistos) == 0) escolhido = v;
            }
            if (escolhido == null) return;
            var voz = VozDe(escolhido.gameObject);
            if (voz == null) return;
            AudioClip[] sons;
            if (escolhido.Conversando) sons = voz.risada;
            else
            {
                float r = Random.value;
                sons = r < 0.35f ? voz.tosse : r < 0.65f ? voz.pigarro : r < 0.85f ? voz.suspiro : voz.risada;
            }
            var clip = BancoSons.Um(sons); var boca = escolhido.transform.position + Vector3.up * 1.6f;
            if (clip == null || !MixSom.PodeGente(boca, clip.length)) return;   // T11: no máximo 2 vozes de gente juntas
            Tocar(clip, boca, AjustesSom.Atual.morador, 2f, 16f, Random.Range(0.96f, 1.04f), grupo: MixSom.Grupo.Vozes);
        }

        static readonly string[] Femininos = { "dona", "tia ", "menina", "moça", "moca", "moradora", "vendedora", "senhora", "garota", "empinadora", "mulher", "vó ", "avó" };

        /// <summary>Voz de homem ou de mulher pelo nome/apelido do morador (o jogador e quem não tem nome usam a de homem).</summary>
        BancoSons.Voz VozDe(GameObject go)
        {
            if (go == null || go.GetComponent<Jogador>() != null) return b.vozHomem;
            var v = go.GetComponent<VidaNpc>();
            var fem = VozNpc.Feminina(v != null && v.ficha != null ? v.ficha.slug : null);   // tipo de voz da ficha gravada (15/10)
            if (fem.HasValue) return fem.Value ? b.vozMulher : b.vozHomem;
            var nome =(go.name + " " + (v != null && v.ficha != null ? v.ficha.apelido + " " + v.ficha.slug : "")).ToLowerInvariant().Replace('_', ' ');
            foreach (var f in Femininos) if (nome.Contains(f)) return b.vozMulher;
            return b.vozHomem;
        }

        // 29/10/2026 (60 fps): raiz de cada bando guardada pelo nome — GameObject.Find varria a cidade inteira (22 ms cada, a cada 8 s)
        static readonly Dictionary<string, GameObject> raizes = new Dictionary<string, GameObject>();
        static void Filhos(string raiz, List<Transform> l)
        {
            if (!raizes.TryGetValue(raiz, out var r) || r == null || !r.activeInHierarchy || r.name != raiz) raizes[raiz] = r = GameObject.Find(raiz);
            if (r == null) return;
            foreach (Transform t in r.transform) if (t.gameObject.activeInHierarchy) l.Add(t);
        }

        void Bicho(List<Transform> l, Vector3 p, float raio, AudioClip[] sons, float vol, float min, float max)
        {
            Transform melhor = null; int vistos = 0;
            foreach (var t in l)
            {
                if (t == null || (t.position - p).sqrMagnitude > raio * raio) continue;
                if (Random.Range(0, ++vistos) == 0) melhor = t;          // um qualquer dos que estão perto
            }
            if (melhor != null) Tocar(BancoSons.Um(sons), melhor.position + Vector3.up * 0.4f, vol, min, max, Random.Range(0.93f, 1.07f), grupo: MixSom.Grupo.Animais);
        }

        // ------------------------------------------------------------------ passos
        static readonly (string chave, string chao)[] Chaos =
        {
            ("agua", "Water"), ("lago", "Water"), ("grama", "Grass"), ("gramado", "Grass"), ("campo", "Grass"), ("grass", "Grass"),
            ("terra", "DirtyGround"), ("dirt", "DirtyGround"), ("barro", "Mud"), ("lama", "Mud"), ("areia", "Sand"), ("sand", "Sand"),
            ("madeira", "Wood"), ("wood", "Wood"), ("deck", "Wood"), ("metal", "Metal"), ("ferro", "Metal"), ("grade", "Metal"),
            ("piso", "Tile"), ("ceram", "Tile"), ("azulejo", "Tile"), ("tile", "Tile"), ("brita", "Gravel"), ("cascalho", "Gravel"),
            ("folha", "Leaves"),
        };

        BancoSons.Passos ChaoEmbaixo(Vector3 p)
        {
            int idx = 0;   // Rock (asfalto, calçada, laje de concreto)
            if (Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 1.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                int id = h.collider.GetInstanceID();
                if (!chaoDe.TryGetValue(id, out idx))
                {
                    var nome = h.collider.name.ToLowerInvariant();
                    var mat = PipaVerse.Mundo.ColisorSetor.NomeMaterial(h.collider);   // 06/11 (SS): também do colisor separado do visual
                    if (mat != null) nome += " " + mat.ToLowerInvariant();
                    idx = 0;
                    foreach (var (chave, chao) in Chaos)
                        if (nome.Contains(chave)) { idx = System.Array.FindIndex(b.passos, x => x.chao == chao); if (idx < 0) idx = 0; break; }
                    chaoDe[id] = idx;
                }
            }
            return b.passos != null && b.passos.Length > 0 ? b.passos[Mathf.Clamp(idx, 0, b.passos.Length - 1)] : null;
        }

        void Passos()
        {
            if (jogador == null) return;
            var p = jogador.Posicao;
            var d = p - ultimaPos; float subiu = d.y; d.y = 0f;
            ultimaPos = p;
            var bike = jogador.GetComponent<Pedalar>(); var skate = jogador.GetComponent<Skate>();
            bool aPe = !jogador.Nadando && !jogador.Escalando && (bike == null || !bike.Ativo) && (skate == null || !skate.Ativo);
            bool podePisar = jogador.grounded && aPe && d.magnitude < 2f;
            // saiu do chão subindo = pulo: às vezes solta o "hup"
            if (estavaNoChao && !jogador.grounded && aPe && subiu > 0.01f && Random.value < 0.4f)
                Tocar(BancoSons.Um(b.vozHomem?.pular), p + Vector3.up * 1.6f, 0.45f, 1.5f, 18f, Random.Range(0.97f, 1.03f));
            if (!jogador.grounded) noArT += Time.deltaTime;
            if (podePisar && !estavaNoChao && noArT > 0.35f)
            {
                var c = ChaoEmbaixo(p);
                if (c != null) Tocar(BancoSons.Um(c.pular), p, 0.55f, 1.5f, 20f);
                if (noArT > 0.9f) Tocar(BancoSons.Um(b.vozHomem?.pousar), p + Vector3.up * 1.6f, 0.5f, 1.5f, 18f);   // queda alta: o "uff"
            }
            if (jogador.grounded) noArT = 0f;
            estavaNoChao = jogador.grounded;
            if (!podePisar) { passoAndado = 0f; return; }
            float vel = d.magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
            if (vel < 0.4f) { passoAndado = 0.5f; return; }
            bool correndo = vel > 4f;
            passoAndado += d.magnitude;
            float passada = correndo ? 1.3f : 0.75f;
            if (passoAndado < passada) return;
            passoAndado = 0f;
            var chao = ChaoEmbaixo(p);
            if (chao == null) return;
            Tocar(BancoSons.Um(correndo ? chao.correr : chao.andar), p, correndo ? 0.5f : 0.38f, 1.5f, 18f, Random.Range(0.95f, 1.05f));
        }

        // ------------------------------------------------------------------ água
        void Agua()
        {
            if (jogador == null) return;
            bool nadando = jogador.Nadando;
            bool submerso = mergulho != null && mergulho.Submerso;
            if (nadando && !estavaNadando) Tocar(BancoSons.Um(b.cairNaAgua), jogador.Posicao, 0.8f, 3f, 40f);
            if (!nadando && estavaNadando) Tocar(BancoSons.Um(b.sairDaAgua), jogador.Posicao, AjustesSom.Atual.sairDaAgua, 3f, 30f);   // T11: 2 dos clipes vêm saturados
            if (submerso && !estavaSubmerso) Tocar(b.mergulhar, jogador.Posicao, 0.8f, 3f, 40f);
            if (!submerso && estavaSubmerso) Tocar(BancoSons.Um(b.vozHomem?.folego), jogador.Posicao + Vector3.up * 1.4f, 0.6f, 2f, 20f);   // voltou à tona: puxa o ar
            estavaNadando = nadando; estavaSubmerso = submerso;
        }

        // ------------------------------------------------------------------ chamados de fora
        /// <summary>Golpe saindo (soco ou chute): o "vuuush" no instante do impacto.</summary>
        public static void GolpeNoAr(Vector3 onde, bool chute, float atraso)
        {
            if (inst == null) return;
            inst.Tocar(BancoSons.Um(chute ? inst.b.chuteAr : inst.b.socoAr), onde + Vector3.up * 1.2f, 0.55f, 2f, 25f, Random.Range(0.95f, 1.08f), atraso);
            // o grito de quem bate, um pouco antes do impacto (nem todo golpe, para não cansar)
            if (Random.value < AjustesSom.Atual.golpeGritoChance)   // T11: era 60%, volume .6
                inst.Tocar(BancoSons.Um(inst.b.vozHomem?.ataque), onde + Vector3.up * 1.6f, AjustesSom.Atual.golpeGrito, 2f, 25f, Random.Range(0.97f, 1.03f), Mathf.Max(0f, atraso - 0.12f), MixSom.Grupo.Vozes);
        }

        /// <summary>O golpe pegou: soco no rosto, chute no corpo. Com <paramref name="quemApanhou"/>, ele solta o gemido (voz de homem ou de mulher).</summary>
        public static void Acerto(Vector3 onde, bool chute, GameObject quemApanhou = null)
        {
            if (inst == null) return;
            inst.Tocar(BancoSons.Um(chute ? inst.b.acertoCorpo : inst.b.acertoRosto), onde + Vector3.up * 1.3f, 0.85f, 3f, 40f, Random.Range(0.95f, 1.05f));
            if (quemApanhou == null) return;
            var voz = inst.VozDe(quemApanhou);
            if (voz != null) inst.Tocar(BancoSons.Um(Random.value < 0.75f ? voz.apanhar : voz.dor), quemApanhou.transform.position + Vector3.up * 1.6f, AjustesSom.Atual.apanhar, 2f, 30f, Random.Range(0.97f, 1.03f), 0.06f, MixSom.Grupo.Vozes);   // T11: era .75
        }

        /// <summary>Quem viu a briga de perto leva um susto (puxa o ar).</summary>
        public static void Susto(GameObject quem)
        {
            if (inst == null || quem == null) return;
            var voz = inst.VozDe(quem);
            var clip = voz != null ? BancoSons.Um(voz.susto) : null; var boca = quem.transform.position + Vector3.up * 1.6f;
            if (clip == null || !MixSom.PodeGente(boca, clip.length + 0.5f)) return;   // T11: a plateia inteira não puxa o ar junta
            inst.Tocar(clip, boca, AjustesSom.Atual.susto, 2f, 18f, Random.Range(0.97f, 1.03f), Random.Range(0.1f, 0.5f), MixSom.Grupo.Vozes);
        }

        /// <summary>15/10/2026 (trânsito v2): buzina de um carro do trânsito parado atrás de algo que não sai (antes de contornar).</summary>
        public static void Buzina(Vector3 onde)
        {
            if (inst == null || inst.b == null) return;
            inst.Tocar(BancoSons.Um(inst.b.buzina), onde + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f), grupo: MixSom.Grupo.Veiculos);
        }

        /// <summary>Cabine andando (portas fechadas) por <paramref name="duracao"/> segundos.</summary>
        public static void Elevador(Vector3 onde, float duracao)
        {
            if (inst == null || inst.b.elevador == null) return;
            var s = inst.Tocar(inst.b.elevador, onde + Vector3.up * 1.5f, 0.6f, 2f, 15f);
            if (s != null) inst.StartCoroutine(Parar(s, inst.b.elevador, duracao + 0.6f));
        }

        static System.Collections.IEnumerator Parar(AudioSource s, AudioClip c, float t)
        {
            yield return new WaitForSeconds(t);
            if (s != null && s.clip == c) s.Stop();
        }

        /// <summary>Compra na loja.</summary>
        public static void Moedas()
        {
            if (inst == null) return;
            var s = inst.Tocar(BancoSons.Um(inst.b.moedas), Ouvido, 0.7f, grupo: MixSom.Grupo.UI);
            if (s != null) s.spatialBlend = 0f;
            inst.StartCoroutine(Voltar3D(s));
        }

        static System.Collections.IEnumerator Voltar3D(AudioSource s)
        {
            yield return new WaitForSeconds(3f);
            if (s != null) s.spatialBlend = 1f;
        }
    }
}

using UnityEngine;
using UnityEngine.Audio;

namespace PipaVerse.Audio
{
    /// <summary>
    /// Som dos veículos do trânsito passando perto do jogador (18/11/2026, T13 — Eduardo: "os carros quando passam perto não têm
    /// barulho de carro"). Antes, o SonsCidade tocava um laço só de ronco grave (80 % da energia abaixo de 250 Hz, some em caixa
    /// pequena e debaixo do ambiente), com estalo na emenda e reiniciando a fonte toda vez que a ordem dos carros mais perto mudava.
    ///
    /// Leve (Celeron/4 GB): um POOL de poucas fontes 3D (6; 4 na máquina fraca/perfil mínimo) que vão para os carros EM MOVIMENTO
    /// mais perto do ouvinte — nada de AudioSource em cada um dos 200 carros. A escolha roda 4×/s varrendo a lista do
    /// <see cref="TrafegoCidade"/> (posições já guardadas pelo Motorista); por quadro só as fontes ativas são atualizadas.
    ///  • volume pela velocidade (parado = silêncio), tom pela velocidade e uma variação fixa por carro;
    ///  • Doppler calculado aqui (leve, sem o salto do Doppler da Unity quando a fonte muda de carro);
    ///  • queda 3D própria: 1/distância a partir de <see cref="Ajustes.distanciaCheia"/> m, zerando em <see cref="Ajustes.raio"/> m;
    ///  • três laços (Resources/SomVeiculos): carro comum, carro velho/pequeno e pesado (ônibus, caminhões, furgão);
    ///  • abafa dentro da loja e embaixo d'água, como o ambiente do SonsCidade.
    /// Ajustes em Resources/SomVeiculos/ajustes_som_veiculos.json. <see cref="Ativo"/> = false devolve o motor antigo do SonsCidade (A/B).
    /// Criado pelo SonsCidade (mesmo objeto, mesma vida).
    /// </summary>
    public class SomVeiculos : MonoBehaviour
    {
        /// <summary>Valores ajustáveis (JSON em Resources/SomVeiculos/ajustes_som_veiculos.json).</summary>
        [System.Serializable]
        public class Ajustes
        {
            /// <summary>Fontes no pool (PC normal / máquina fraca ou perfil mínimo).</summary>
            public int vozes = 6, vozesMaquinaFraca = 4;
            /// <summary>Alcance (m): a queda zera aqui. Até esta distância o som é cheio (1/d depois dela).</summary>
            public float raio = 40f, distanciaCheia = 4f;
            /// <summary>Fração do raio onde a queda final (até zero) começa.</summary>
            public float inicioQueda = 0.6f;
            /// <summary>Volume da fonte em velocidade cheia, por tipo.</summary>
            public float volumeCarro = 0.8f, volumePesado = 0.95f;
            /// <summary>Velocidades (m/s): abaixo de vMin = silêncio; em vCheio o volume é o cheio; expoente da subida.</summary>
            public float vMin = 0.6f, vCheio = 11f, curvaVolume = 0.8f;
            /// <summary>Tom com o carro devagar e rápido (em vTomMax m/s) e variação fixa por carro (±).</summary>
            public float tomDevagar = 0.82f, tomRapido = 1.22f, vTomMax = 16.7f, variacaoTom = 0.06f;
            /// <summary>Quanto do Doppler físico entra (0 = nada, 1 = físico).</summary>
            public float doppler = 0.6f;
            /// <summary>Intervalo da escolha dos carros (s) e velocidade de subida/descida do volume (por s).</summary>
            public float intervaloEscolha = 0.25f, subir = 4f, descer = 3f;
            /// <summary>Multiplicador dentro de loja e embaixo d'água.</summary>
            public float dentroDeLoja = 0.15f, submerso = 0.1f;
            /// <summary>Prioridade das fontes (0 = maior, 256 = menor; padrão da Unity 128).</summary>
            public int prioridade = 100;
        }

        /// <summary>false = desliga este sistema e o SonsCidade volta ao motor antigo (teste A/B).</summary>
        public static bool Ativo = true;
        public static SomVeiculos Instancia;
        /// <summary>Grupo do mixer (T11: "Veiculos"), se existir; aplicado às fontes quando muda.</summary>
        public static AudioMixerGroup Grupo;
        /// <summary>Custo do Update (ms): média móvel e pico; fontes tocando agora.</summary>
        public static double MsMedio, MsPico;
        public static int Tocando, Escolhas;

        const float SOM = 343f;

        class Voz
        {
            public AudioSource s;
            public Motorista m;
            public bool solta = true, pesado;
            public float g, tom = 1f, tomAtual = 1f, doppler = 1f;
        }

        readonly Ajustes aj = new Ajustes();
        AudioClip carroA, carroB, pesado;
        Voz[] vozes = new Voz[0];
        Motorista[] melhores; float[] melhoresD;
        float tEscolha;
        AudioListener ouvinte; Vector3 ouvAnt, ouvVel;
        Jogo jogo; Mergulho mergulho; float tAchar;
        AudioMixerGroup grupoAplicado;
        readonly System.Diagnostics.Stopwatch relogio = new System.Diagnostics.Stopwatch();

        void Awake()
        {
            Instancia = this;
            var txt = Resources.Load<TextAsset>("SomVeiculos/ajustes_som_veiculos");
            if (txt != null) JsonUtility.FromJsonOverwrite(txt.text, aj);
            carroA = Resources.Load<AudioClip>("SomVeiculos/veiculo_carro_a");
            carroB = Resources.Load<AudioClip>("SomVeiculos/veiculo_carro_b");
            pesado = Resources.Load<AudioClip>("SomVeiculos/veiculo_pesado");
            if (carroA == null && BancoSons.Atual != null) carroA = BancoSons.Atual.motorAndando;   // sem os laços novos: o antigo
            if (carroB == null) carroB = carroA;
            if (pesado == null) pesado = carroA;
            // mixer do jogo (T11, MixSom: Resources/Audio/MixerPipaVerse, grupo Master/Veiculos); sem ele a fonte toca direto
            if (Grupo == null)
            {
                var mixer = Resources.Load<AudioMixer>("Audio/MixerPipaVerse");
                var g = mixer != null ? mixer.FindMatchingGroups("Master/Veiculos") : null;
                if (g != null && g.Length > 0) Grupo = g[0];
            }
            bool fraca = PipaVerse.Demo.MenuInicial.MaquinaFraca || PipaVerse.Mundo.OrcamentoVideo.Minimo;
            int n = Mathf.Clamp(fraca ? aj.vozesMaquinaFraca : aj.vozes, 1, 12);
            var curva = Curva();
            vozes = new Voz[n]; melhores = new Motorista[n]; melhoresD = new float[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("motor_veiculo_" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = true; s.volume = 0f;
                s.spatialBlend = 1f; s.dopplerLevel = 0f; s.spread = 0f; s.priority = aj.prioridade;
                s.rolloffMode = AudioRolloffMode.Custom; s.minDistance = 1f; s.maxDistance = aj.raio;
                s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curva);
                vozes[i] = new Voz { s = s };
            }
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>Queda com a distância (x = d / raio): 1 até distanciaCheia, depois distanciaCheia/d (−6 dB a cada dobro), zerando
        /// suave entre inicioQueda·raio e o raio.</summary>
        AnimationCurve Curva()
        {
            float[] xs = { 0f, 0.025f, 0.05f, 0.075f, 0.1f, 0.15f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f };
            var k = new Keyframe[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                float d = xs[i] * aj.raio;
                float g = Mathf.Min(1f, aj.distanciaCheia / Mathf.Max(d, 0.01f));
                float fim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(aj.inicioQueda, 1f, xs[i]));
                k[i] = new Keyframe(xs[i], g * fim);
            }
            var c = new AnimationCurve(k);
            for (int i = 0; i < k.Length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        /// <summary>Ganho da queda 3D para <paramref name="d"/> m (o mesmo da curva; para o teste de nível × distância).</summary>
        public float GanhoDistancia(float d)
        {
            float x = d / aj.raio; if (x >= 1f) return 0f;
            return Mathf.Min(1f, aj.distanciaCheia / Mathf.Max(d, 0.01f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(aj.inicioQueda, 1f, x)));
        }

        void Update()
        {
            relogio.Restart();
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            Ouvinte(dt);
            if (Grupo != grupoAplicado) { grupoAplicado = Grupo; foreach (var v in vozes) v.s.outputAudioMixerGroup = Grupo; }
            bool ligado = Ativo && ouvinte != null && TrafegoCidade.Instancia != null;
            if (ligado)
            {
                tEscolha -= dt;
                if (tEscolha <= 0f) { tEscolha = aj.intervaloEscolha; Escolher(); }
            }
            float abafa = jogo != null && jogo.DentroDeLoja ? aj.dentroDeLoja : mergulho != null && mergulho.Submerso ? aj.submerso : 1f;
            Vector3 o = ouvinte != null ? ouvinte.transform.position : Vector3.zero;
            int tocando = 0;
            foreach (var voz in vozes)
            {
                if (voz.m == null && !voz.s.isPlaying) continue;
                float alvo = 0f;
                var m = voz.m;
                if (ligado && m != null && !voz.solta && m.isActiveAndEnabled)
                {
                    Vector3 p = m.transform.position;
                    voz.s.transform.position = p + Vector3.up * 0.5f;
                    float v = Mathf.Abs(m.v);
                    float k = Mathf.Clamp01((v - aj.vMin) / Mathf.Max(aj.vCheio - aj.vMin, 0.1f));
                    alvo = Mathf.Pow(k, aj.curvaVolume) * (voz.pesado ? aj.volumePesado : aj.volumeCarro) * abafa;
                    voz.tomAtual = Mathf.Lerp(aj.tomDevagar, aj.tomRapido, Mathf.Clamp01(v / aj.vTomMax)) * voz.tom;
                    // Doppler: f = (c + v_ouvinte→fonte) / (c − v_fonte→ouvinte), só uma fração dele (leve)
                    Vector3 dir = p - o; float d = dir.magnitude;
                    float f = 1f;
                    if (d > 0.5f)
                    {
                        dir /= d;
                        float vs = Vector3.Dot(m.frenteV * m.v, -dir), vl = Vector3.Dot(ouvVel, dir);
                        f = 1f + ((SOM + vl) / Mathf.Max(SOM - vs, 1f) - 1f) * aj.doppler;
                    }
                    voz.doppler = Mathf.Lerp(voz.doppler, f, 1f - Mathf.Exp(-dt * 8f));
                }
                voz.g = Mathf.MoveTowards(voz.g, alvo, (alvo > voz.g ? aj.subir : aj.descer) * dt);
                voz.s.volume = voz.g;
                voz.s.pitch = Mathf.Clamp(voz.tomAtual * voz.doppler, 0.5f, 2f);
                if (voz.g <= 0.0005f && alvo <= 0f)
                {
                    if (voz.s.isPlaying) voz.s.Stop();      // fonte parada não custa nada na mistura
                    if (voz.solta || !ligado) { voz.m = null; voz.solta = true; }
                }
                else tocando++;
            }
            Tocando = tocando;
            relogio.Stop();
            double ms = relogio.Elapsed.TotalMilliseconds;
            MsMedio = MsMedio <= 0 ? ms : MsMedio * 0.98 + ms * 0.02;
            MsPico = System.Math.Max(ms, MsPico * 0.995);
        }

        void Ouvinte(float dt)
        {
            if (ouvinte == null || !ouvinte.isActiveAndEnabled)
            {
                tAchar -= dt;
                if (tAchar <= 0f)
                {
                    tAchar = 1f;
                    ouvinte = FindAnyObjectByType<AudioListener>();
                    if (ouvinte != null) { ouvAnt = ouvinte.transform.position; ouvVel = Vector3.zero; }
                }
            }
            if (jogo == null || mergulho == null)
            {
                tAchar -= dt;
                if (tAchar <= 0f)
                {
                    tAchar = 1f;
                    if (jogo == null) jogo = FindFirstObjectByType<Jogo>();
                    if (mergulho == null && Jogador.Atual != null) mergulho = Jogador.Atual.GetComponent<Mergulho>();
                }
            }
            if (ouvinte == null) return;
            var p = ouvinte.transform.position;
            var vel = (p - ouvAnt) / dt;
            ouvAnt = p;
            if (vel.sqrMagnitude > 40f * 40f) vel = Vector3.zero;   // corte de câmera/teleporte: não é velocidade
            ouvVel = Vector3.Lerp(ouvVel, vel, 1f - Mathf.Exp(-dt * 6f));
        }

        /// <summary>Os carros andando mais perto do ouvinte ficam com as fontes. Quem já tem fonte tem preferência (menos troca) e
        /// só a perde parando ou saindo do raio; fonte que perde o carro desce o volume até zero antes de ir para outro.</summary>
        void Escolher()
        {
            Escolhas++;
            int n = vozes.Length;
            for (int i = 0; i < n; i++) { melhores[i] = null; melhoresD[i] = float.MaxValue; }
            var lista = TrafegoCidade.Instancia.Motoristas;
            Vector3 o = ouvinte.transform.position;
            float r2 = aj.raio * aj.raio, r2Com = r2 * 1.3f;
            for (int i = 0; i < lista.Count; i++)
            {
                var m = lista[i];
                if (m == null) continue;
                float d = (m.pos - o).sqrMagnitude;
                if (d >= r2Com) continue;
                bool tem = Tem(m);
                if (!tem && (d >= r2 || Mathf.Abs(m.v) < aj.vMin)) continue;
                if (tem && Mathf.Abs(m.v) < aj.vMin * 0.5f) continue;
                if (!m.isActiveAndEnabled) continue;
                if (tem) d *= 0.7f;
                if (d >= melhoresD[n - 1]) continue;
                int j = n - 1;
                while (j > 0 && melhoresD[j - 1] > d) { melhores[j] = melhores[j - 1]; melhoresD[j] = melhoresD[j - 1]; j--; }
                melhores[j] = m; melhoresD[j] = d;
            }
            foreach (var voz in vozes)
            {
                if (voz.m == null) continue;
                bool fica = System.Array.IndexOf(melhores, voz.m) >= 0;
                voz.solta = !fica;
            }
            for (int k = 0; k < n; k++)
            {
                var m = melhores[k];
                if (m == null || Tem(m)) continue;
                Voz livre = null;
                foreach (var voz in vozes) if (voz.m == null) { livre = voz; break; }
                if (livre == null) break;   // todas ocupadas ou descendo: entra na próxima escolha
                Atribuir(livre, m);
            }
        }

        bool Tem(Motorista m)
        {
            foreach (var voz in vozes) if (voz.m == m) return true;
            return false;
        }

        void Atribuir(Voz voz, Motorista m)
        {
            string nome = m.name;
            voz.pesado = nome.Contains("Onibus") || nome.Contains("Caminhao") || nome.Contains("Furgao");
            bool velho = nome.Contains("Fusca") || nome.Contains("Chevette") || nome.Contains("Compacto") || nome.Contains("Perua") || nome.Contains("Kombi");
            var clip = voz.pesado ? pesado : velho ? carroB : carroA;
            voz.m = m; voz.solta = false; voz.g = 0f; voz.doppler = 1f;
            uint h = (uint)m.GetInstanceID() * 2654435761u;
            voz.tom = 1f + ((h & 1023u) / 1023f * 2f - 1f) * aj.variacaoTom;
            voz.tomAtual = aj.tomDevagar * voz.tom;
            voz.s.transform.position = m.transform.position + Vector3.up * 0.5f;
            voz.s.volume = 0f;
            if (clip == null) return;
            if (voz.s.clip != clip) { voz.s.Stop(); voz.s.clip = clip; }
            if (!voz.s.isPlaying)
            {
                voz.s.time = ((h >> 10) & 1023u) / 1023f * clip.length * 0.95f;   // cada carro começa num ponto do laço
                voz.s.Play();
            }
        }

        /// <summary>Um carro do trânsito parado (|v| &lt; 1 m/s) a menos de <paramref name="raio"/> m de <paramref name="o"/> (para a buzina
        /// de vez em quando do SonsCidade); null se não houver.</summary>
        public static Motorista CarroParadoPerto(Vector3 o, float raio)
        {
            var t = TrafegoCidade.Instancia; if (t == null) return null;
            var l = t.Motoristas; float r2 = raio * raio;
            for (int i = 0; i < l.Count; i++)
            {
                var m = l[i];
                if (m != null && Mathf.Abs(m.v) < 1f && (m.pos - o).sqrMagnitude < r2 && m.isActiveAndEnabled) return m;
            }
            return null;
        }

        /// <summary>Estado para os testes no Play.</summary>
        public static string Estado()
        {
            var i = Instancia; if (i == null) return "SomVeiculos=null";
            var sb = new System.Text.StringBuilder();
            sb.Append($"ativo={Ativo} vozes={i.vozes.Length} tocando={Tocando} escolhas={Escolhas} ms_medio={MsMedio:F4} ms_pico={MsPico:F4} ouvinte={(i.ouvinte != null ? i.ouvinte.name : "null")}");
            var o = i.ouvinte != null ? i.ouvinte.transform.position : Vector3.zero;
            foreach (var v in i.vozes)
                sb.Append($"\n  {v.s.name}: carro={(v.m != null ? v.m.name : "-")} solta={v.solta} d={(v.m != null ? Vector3.Distance(v.m.transform.position, o) : -1f):F1} vel={(v.m != null ? v.m.v : 0f):F1} vol={v.s.volume:F3} tom={v.s.pitch:F3} toca={v.s.isPlaying} clip={(v.s.clip != null ? v.s.clip.name : "-")}");
            return sb.ToString();
        }
    }
}

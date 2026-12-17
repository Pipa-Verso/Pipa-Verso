using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // CAM-02 — Biblioteca de tremores de câmera. Origem: GTA IV common\data\stockshake.txt (117 linhas × 10 colunas;
    // tremores reais nas linhas 66–78 e 79–91). Leitura das colunas (hipótese do estudo): 2 = amplitude, 3 = frequência (Hz),
    // 4 = alcance/atenuação, 5 = duração (ms).
    [Serializable]
    public class PerfilTremor
    {
        public string nome = "golpe";
        [Tooltip("Coluna 2 do stockshake.txt. Convertida em graus de rotação e metros de deslocamento pelas escalas do TremorCamera.")]
        public float amplitude = 0.2f;
        [Tooltip("Coluna 3 do stockshake.txt (Hz).")]
        public float frequencia = 6f;
        [Tooltip("Coluna 4 do stockshake.txt (alcance; no GTA 2000). Aqui: metros até o tremor sumir quando disparado num ponto.")]
        public float alcance = 2000f;
        [Tooltip("Coluna 5 do stockshake.txt (ms).")]
        public float duracaoMs = 500f;
        [Tooltip("Fração da duração usada para subir (resto decai).")]
        [Range(0f, 0.5f)] public float ataque = 0.08f;
        [Tooltip("Linha de origem no stockshake.txt (só referência).")]
        public string linhaGta = "";

        public PerfilTremor() { }
        public PerfilTremor(string n, float a, float f, float al, float ms, string linha)
        { nome = n; amplitude = a; frequencia = f; alcance = al; duracaoMs = ms; linhaGta = linha; }
    }

    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Biblioteca de Tremores", fileName = "BibliotecaTremores")]
    public class BibliotecaTremores : ScriptableObject
    {
        public List<PerfilTremor> perfis = PadraoGta4();

        // Valores do stockshake.txt do GTA IV (tabela do 05_jogador_mundo.md, CAM-02).
        public static List<PerfilTremor> PadraoGta4() => new List<PerfilTremor>
        {
            new PerfilTremor("leve",          0.08f, 1f, 2000f,  400f, "78/91"),  // pouso de pulo, BMX
            new PerfilTremor("pouso",         0.08f, 1f, 2000f,  400f, "78/91"),
            new PerfilTremor("golpe",         0.2f,  6f, 2000f,  500f, "67/80"),  // golpe recebido
            new PerfilTremor("golpe_forte",   0.2f,  7f, 2000f,  600f, "66"),
            new PerfilTremor("golpe_suave",   0.1f,  7f, 2000f,  600f, "79"),
            new PerfilTremor("impacto",       0.2f,  6f, 2000f,  500f, "67/80"),  // nome usado pela frente de luta
            new PerfilTremor("longo",         0.1f,  6f, 2000f,  900f, "68"),
            new PerfilTremor("longo_suave",   0.05f, 6f, 2000f,  900f, "81"),
            new PerfilTremor("pesado",        0.3f,  5f, 2000f, 1100f, "72/85"),
            new PerfilTremor("explosao",      5f,    5f, 2000f,  500f, "75/88"),  // forte
            new PerfilTremor("batida_carro",  5f,    3f, 2000f,  800f, "77"),
            new PerfilTremor("ronco",         1f,    3f, 2000f,  800f, "76"),
            new PerfilTremor("queda",         0.3f,  5f, 2000f, 1100f, "72/85"),  // queda de laje
        };

        public PerfilTremor Achar(string nome)
        {
            for (int i = 0; i < perfis.Count; i++) if (string.Equals(perfis[i].nome, nome, StringComparison.OrdinalIgnoreCase)) return perfis[i];
            return null;
        }
    }

    /// <summary>
    /// CAM-02 — Aplica tremores somados à câmera principal DEPOIS do CameraRig (só desloca/gira a câmera que já existe;
    /// nunca cria câmera). Uso: <c>TremorCamera.Disparar("golpe", 1f)</c> ou com posição (atenua pelo alcance).
    /// Se não houver componente na cena, ele é posto na Camera.main no 1º disparo.
    /// </summary>
    [DefaultExecutionOrder(900)]
    [DisallowMultipleComponent]
    public class TremorCamera : MonoBehaviour
    {
        [SerializeField] BibliotecaTremores biblioteca;
        [Tooltip("Graus de rotação por 1,0 de amplitude do stockshake.")]
        [SerializeField] float grausPorAmplitude = 1.2f;
        [Tooltip("Metros de deslocamento por 1,0 de amplitude.")]
        [SerializeField] float metrosPorAmplitude = 0.02f;
        [Tooltip("Teto de rotação somada (graus) — explosão 5.0 não vira câmera girando.")]
        [SerializeField] float tetoGraus = 4f;
        [SerializeField] float tetoMetros = 0.12f;
        [Tooltip("Multiplicador geral (opção de acessibilidade).")]
        [Range(0f, 2f)] public float intensidadeGeral = 1f;

        struct Ativo { public PerfilTremor p; public float inicio, intensidade, semente; }
        readonly List<Ativo> ativos = new List<Ativo>(8);
        static TremorCamera instancia;
        static List<PerfilTremor> padrao;

        Vector3 ultimoDesloc; Quaternion ultimoGiro = Quaternion.identity; bool aplicado;

        public static TremorCamera Instancia
        {
            get
            {
                if (instancia != null) return instancia;
                var cam = Camera.main;
                if (cam == null) return null;
                instancia = cam.GetComponent<TremorCamera>();
                if (instancia == null) instancia = cam.gameObject.AddComponent<TremorCamera>();
                return instancia;
            }
        }

        /// <summary>Dispara um tremor da biblioteca pelo nome (ex.: "golpe", "explosao", "pouso").</summary>
        public static void Disparar(string nome, float intensidade = 1f)
        {
            if (string.IsNullOrEmpty(nome)) return;
            var t = Instancia; if (t == null) return;
            var p = t.Achar(nome);
            if (p == null) { Debug.LogWarning("[TremorCamera] perfil desconhecido: " + nome); return; }
            t.Adicionar(p, intensidade);
        }

        /// <summary>Dispara num ponto do mundo: some linearmente até o alcance do perfil (ou alcanceMetros, se &gt; 0).</summary>
        public static void Disparar(string nome, Vector3 posicao, float intensidade = 1f, float alcanceMetros = 60f)
        {
            if (string.IsNullOrEmpty(nome)) return;
            var t = Instancia; if (t == null) return;
            var p = t.Achar(nome); if (p == null) return;
            float alc = alcanceMetros > 0f ? alcanceMetros : p.alcance;
            float d = Vector3.Distance(t.transform.position, posicao);
            float k = 1f - Mathf.Clamp01(d / Mathf.Max(0.01f, alc));
            if (k > 0.01f) t.Adicionar(p, intensidade * k);
        }

        public static void Parar() { if (instancia != null) instancia.ativos.Clear(); }

        PerfilTremor Achar(string nome)
        {
            if (biblioteca != null) { var b = biblioteca.Achar(nome); if (b != null) return b; }
            if (padrao == null) padrao = BibliotecaTremores.PadraoGta4();
            for (int i = 0; i < padrao.Count; i++) if (string.Equals(padrao[i].nome, nome, StringComparison.OrdinalIgnoreCase)) return padrao[i];
            return null;
        }

        void Adicionar(PerfilTremor p, float intensidade)
        {
            if (ativos.Count >= 16) ativos.RemoveAt(0);
            ativos.Add(new Ativo { p = p, inicio = Time.time, intensidade = intensidade, semente = UnityEngine.Random.value * 100f });
        }

        void Awake() { if (instancia == null) instancia = this; }
        void OnDestroy() { if (instancia == this) instancia = null; }

        void LateUpdate()
        {
            // o CameraRig reescreve a posição a cada quadro; se outro script não reescreveu, desfaz o tremor anterior
            if (aplicado && transform.position == ultimoPosFinal)
            {
                transform.position -= ultimoDesloc;
                transform.rotation = transform.rotation * Quaternion.Inverse(ultimoGiro);
            }
            aplicado = false;
            if (ativos.Count == 0) return;

            float t = Time.time;
            Vector3 rot = Vector3.zero, pos = Vector3.zero;
            for (int i = ativos.Count - 1; i >= 0; i--)
            {
                var a = ativos[i];
                float dur = Mathf.Max(0.05f, a.p.duracaoMs / 1000f);
                float u = (t - a.inicio) / dur;
                if (u >= 1f) { ativos.RemoveAt(i); continue; }
                float env = u < a.p.ataque ? u / Mathf.Max(0.001f, a.p.ataque) : 1f - (u - a.p.ataque) / (1f - a.p.ataque);
                env *= env;
                float amp = a.p.amplitude * a.intensidade * env * intensidadeGeral;
                float fase = (t - a.inicio) * a.p.frequencia;
                float nx = Mathf.PerlinNoise(a.semente, fase) * 2f - 1f;
                float ny = Mathf.PerlinNoise(a.semente + 17.3f, fase) * 2f - 1f;
                float nz = Mathf.PerlinNoise(a.semente + 41.9f, fase) * 2f - 1f;
                rot += new Vector3(nx, ny, nz * 0.5f) * (amp * grausPorAmplitude);
                pos += new Vector3(ny, nx, 0f) * (amp * metrosPorAmplitude);
            }
            rot = Vector3.ClampMagnitude(rot, tetoGraus);
            pos = Vector3.ClampMagnitude(pos, tetoMetros);
            ultimoGiro = Quaternion.Euler(rot);
            ultimoDesloc = transform.rotation * pos;
            transform.position += ultimoDesloc;
            transform.rotation = transform.rotation * ultimoGiro;
            ultimoPosFinal = transform.position;
            aplicado = true;
        }
        Vector3 ultimoPosFinal;
    }
}

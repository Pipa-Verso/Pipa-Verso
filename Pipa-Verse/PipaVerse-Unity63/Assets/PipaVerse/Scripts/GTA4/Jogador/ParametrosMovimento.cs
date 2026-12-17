using System.Reflection;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-01 (velocidades/transições/giros) — No GTA IV as velocidades NÃO estão em texto: o moveblend.dat só tem grupos e o
    // movimento vem da raiz das animações (.rpf). Por isso os números aqui são os do Pipa (Jogador.cs: andar 2,0 / correr 5,2,
    // ACELERACAO 14, FRENAGEM 20, giro 12) e a ESTRUTURA é a do GTA: andar → trotar → correr → sprint, sprint por toques
    // repetidos no botão de correr (como no IV) e trote quando o fôlego acaba.
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Parametros de Movimento", fileName = "ParametrosMovimento")]
    public class ParametrosMovimento : ScriptableObject
    {
        [Header("Velocidades (m/s)")]
        // 12/11/2026 (Eduardo, vídeo "Andar devagar"): andar = metade do correr antigo (2,0 → 2,6); correr +19 % (5,2 → 6,2);
        // trote e sprint (desligados abaixo) na mesma proporção do correr
        // 01/12/2026 (Eduardo, vídeo do andar: passo curto e rápido, braço de avião): andar 2,6 → 1,6 com o andar_natural (Walk_Loop da
        // Quaternius, Jogador.ANDAR_NOVO, 0,88 m/s a 1×): o mesmo número do Jogador.andar. O correr fica.
        public float andar = 1.6f;
        public float trotar = 4.1f;
        public float correr = 6.2f;
        public float sprint = 7.8f;
        [Header("Transições (m/s²) — Jogador.cs ACELERACAO/FRENAGEM/CONTROLE_AR")]
        public float aceleracao = 14f;
        public float frenagem = 20f;
        [Header("Giro (resposta exponencial 1/s) — Jogador.cs DampAngle(..., 12f, dt)")]
        public float respostaGiro = 12f;
        [Tooltip("Giro mais lento correndo/sprint (fração da resposta) — no GTA o raio de curva cresce com a velocidade.")]
        [Range(0.2f, 1f)] public float giroNoSprint = 0.6f;
        [Header("Sprint por toques (GTA IV)")]
        [Tooltip("Toques no botão de correr dentro desta janela (s) contam como sprint.")]
        public float janelaToques = 0.4f;
        [Tooltip("Mantém o sprint por este tempo depois do último toque (s).")]
        public float sustentaSprint = 0.6f;
        [Tooltip("Fôlego de sprint (s) até cair para o trote; recupera 1 s a cada recuperar s.")]
        public float folegoSprint = 8f, recuperar = 1.5f;
        [Header("Ligar só quando houver ciclo aprovado (LEI: sem animação inventada)")]
        public bool usarSprint = false;
        public bool usarTrote = false;
    }

    /// <summary>
    /// Lê a Intencao do Jogador (UltimaIntencao) por reflexão: a classe Intencao tem campo float? e o staging compila
    /// fora do Unity sem mscorlib. Custa 2 leituras por quadro.
    /// </summary>
    public static class IntencaoJogador
    {
        static PropertyInfo pUlt; static FieldInfo fRun, fDir; static bool ok;
        static void Achar()
        {
            if (ok) return; ok = true;
            pUlt = typeof(PipaVerse.Jogador).GetProperty("UltimaIntencao");
            var ti = pUlt != null ? pUlt.PropertyType : null;
            fRun = ti?.GetField("run"); fDir = ti?.GetField("dir");
        }
        public static bool Correr(PipaVerse.Jogador j)
        {
            Achar(); var it = pUlt?.GetValue(j); return it != null && fRun != null && (bool)fRun.GetValue(it);
        }
        public static Vector3 Direcao(PipaVerse.Jogador j)
        {
            Achar(); var it = pUlt?.GetValue(j); return it != null && fDir != null ? (Vector3)fDir.GetValue(it) : Vector3.zero;
        }
    }

    /// <summary>
    /// Aplica ParametrosMovimento ao Jogador atual SEM editar o Jogador: escreve os campos públicos andar/correr a cada quadro
    /// e, se existirem (depois da alteração descrita em 05_jogador_mundo.md), os campos aceleracao/frenagem/respostaGiro.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AplicadorMovimento : MonoBehaviour
    {
        public ParametrosMovimento parametros;
        PipaVerse.Jogador j;
        FieldInfo fAcel, fFren, fGiro;
        bool runAnt; float ultimoToque = -9f, penultimoToque = -9f, sprintAte = -9f, folego;

        public enum Marcha { Parado, Andar, Trotar, Correr, Sprint }
        public Marcha Atual { get; private set; }
        /// <summary>Fôlego de sprint 0–1 (para o HUD).</summary>
        public float Folego01 => parametros != null ? folego / Mathf.Max(0.01f, parametros.folegoSprint) : 1f;

        void Awake()
        {
            j = GetComponent<PipaVerse.Jogador>();
            if (parametros == null) parametros = ScriptableObject.CreateInstance<ParametrosMovimento>();
            var t = typeof(PipaVerse.Jogador);
            fAcel = t.GetField("aceleracao"); fFren = t.GetField("frenagem"); fGiro = t.GetField("respostaGiro");
            folego = parametros.folegoSprint;
        }

        void Update()
        {
            if (j == null) return;
            var p = parametros;
            bool run = IntencaoJogador.Correr(j);
            float t = Time.time;
            if (run && !runAnt) { penultimoToque = ultimoToque; ultimoToque = t; if (ultimoToque - penultimoToque <= p.janelaToques) sprintAte = t + p.sustentaSprint; }
            runAnt = run;

            bool sprintando = p.usarSprint && run && t <= sprintAte && folego > 0f;
            folego = sprintando ? Mathf.Max(0f, folego - Time.deltaTime) : Mathf.Min(p.folegoSprint, folego + Time.deltaTime / Mathf.Max(0.01f, p.recuperar));
            bool cansado = p.usarTrote && folego <= 0f;

            j.andar = p.andar;
            j.correr = sprintando ? p.sprint : cansado ? p.trotar : p.correr;
            if (fAcel != null) fAcel.SetValue(j, p.aceleracao);
            if (fFren != null) fFren.SetValue(j, p.frenagem);
            if (fGiro != null) fGiro.SetValue(j, run ? p.respostaGiro * (sprintando ? p.giroNoSprint : 1f) : p.respostaGiro);

            float v = j.speed;
            Atual = v < 0.2f ? Marcha.Parado : sprintando ? Marcha.Sprint : !run ? Marcha.Andar : cansado ? Marcha.Trotar : Marcha.Correr;
        }
    }
}

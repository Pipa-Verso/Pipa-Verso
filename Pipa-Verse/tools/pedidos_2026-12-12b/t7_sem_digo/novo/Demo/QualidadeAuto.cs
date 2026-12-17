using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Qualidade gráfica automática (04/11/2026, plano de otimização, etapa 4).
    /// <list type="bullet">
    /// <item>Padrão = Automático. Na 1ª abertura começa conservador: <see cref="MenuInicial.NivelDaMaquina"/> limitado à Média
    /// (PC fraco/celular/Web entram na Baixa). Depois começa no último nível que ficou estável (<see cref="CHAVE_SEGURO"/>).</item>
    /// <item>Em jogo (<see cref="Controlador"/>): janelas de <see cref="JANELA"/> s com o quadro p95 e o tempo de CPU/GPU. Desce um nível
    /// após <see cref="JANELAS_DESCER"/> janelas seguidas acima do limite do nível; sobe só após <see cref="JANELAS_SUBIR"/> janelas
    /// folgadas e <see cref="INTERVALO_SUBIR"/> s sem troca. Se descer logo depois de subir, não sobe mais nesta sessão (sem oscilar).</item>
    /// <item>Nível seguro gravado após <see cref="ESTAVEL_GRAVAR"/> s sem trocar.</item>
    /// <item>Manual (escolha no menu) não é mexido pelo automático.</item>
    /// <item>Recuperação: ao abrir, marca "abrindo"; com <see cref="CONFIRMAR_APOS"/> s de jogo ou ao fechar normalmente, desmarca.
    /// Se a próxima abertura encontra a marca (o jogo fechou/travou antes), entra na Baixa em Automático.</item>
    /// </list>
    /// </summary>
    public static class QualidadeAuto
    {
        public const string CHAVE_NIVEL = "pipaverse.qual", CHAVE_MANUAL = "pipaverse.qual.manual",
            CHAVE_SEGURO = "pipaverse.qual.seguro", CHAVE_ABRINDO = "pipaverse.qual.abrindo";
        public const float JANELA = 4f, INTERVALO_SUBIR = 90f, BLOQUEIO_APOS_SUBIR = 120f, ESTAVEL_GRAVAR = 120f, CONFIRMAR_APOS = 60f;
        public const int JANELAS_DESCER = 2, JANELAS_SUBIR = 8;
        /// <summary>Quadro p95 (ms) acima do qual o nível desce: Alta, Média (a Baixa é o piso).</summary>
        static readonly float[] P95_DESCER = { 999f, 36f, 28f };
        /// <summary>Quadro p95 (ms) abaixo do qual há folga para subir para o nível seguinte.</summary>
        const float P95_SUBIR = 18f;

        /// <summary>Esta abertura veio depois de um fechamento inesperado (entrou na Baixa).</summary>
        public static bool Recuperado { get; private set; }
        public static bool Manual => Fixada >= 0 || (!AutoTeste && PlayerPrefs.GetInt(CHAVE_MANUAL, 0) == 1);
        /// <summary>Teste: <c>-qualidade auto</c> = como a 1ª abertura em Automático, sem ler nem gravar as preferências do jogador.</summary>
        public static bool AutoTeste { get { _ = Fixada; return autoTeste; } }
        static bool autoTeste;
        /// <summary>Não grava nada de qualidade (testes de linha de comando).</summary>
        public static bool SoTeste => Fixada >= 0 || AutoTeste;
        /// <summary>Teste: <c>-qualidade N</c> na linha de comando fixa o nível N (0–2) sem gravar nada (comparações A/B do percurso).</summary>
        public static int Fixada { get { if (fixada == -2) { fixada = -1; var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-qualidade"); if (i >= 0 && i + 1 < a.Length) { if (int.TryParse(a[i + 1], out int n)) fixada = Mathf.Clamp(n, 0, 2); else if (a[i + 1] == "auto") autoTeste = true; } } return fixada; } }
        static int fixada = -2;
        public static string Descricao { get; private set; } = "";
        static bool decidido; static int inicial;

        /// <summary>Nível com que o jogo abre (decidido uma vez por execução, antes de a cidade carregar).</summary>
        public static int NivelInicial()
        {
            if (decidido) return inicial;
            decidido = true;
            int maquina = MenuInicial.NivelDaMaquina();
            if (Fixada >= 0) { inicial = Fixada; Descricao = "fixado pela linha de comando (teste)"; return inicial; }
            if (AutoTeste) { inicial = Mathf.Min(1, maquina); Descricao = "Automático, 1ª abertura (teste, sem gravar)"; return inicial; }
            if (PlayerPrefs.GetInt(CHAVE_ABRINDO, 0) == 1)
            {
                Recuperado = true;
                PlayerPrefs.SetInt(CHAVE_MANUAL, 0); PlayerPrefs.SetInt(CHAVE_NIVEL, 0); PlayerPrefs.SetInt(CHAVE_SEGURO, 0);
                inicial = 0; Descricao = "Automático, Baixa (o jogo fechou antes da hora na última vez)";
            }
            else if (Manual) { inicial = Mathf.Clamp(PlayerPrefs.GetInt(CHAVE_NIVEL, 1), 0, 2); Descricao = "manual"; }
            else
            {
                int seguro = PlayerPrefs.GetInt(CHAVE_SEGURO, -1);
                inicial = seguro >= 0 ? Mathf.Clamp(seguro, 0, 2) : Mathf.Min(1, maquina);
                Descricao = seguro >= 0 ? $"Automático, último nível estável" : "Automático, 1ª abertura (conservador)";
            }
            if (!EstadoDemo.SemGravar) { PlayerPrefs.SetInt(CHAVE_ABRINDO, 1); PlayerPrefs.Save(); }
            return inicial;
        }

        /// <summary>O jogo abriu e rodou bem (ou fechou normalmente): a próxima abertura não precisa recuperar.</summary>
        public static void Confirmar()
        {
            if (SoTeste) return;
            if (PlayerPrefs.GetInt(CHAVE_ABRINDO, 0) == 0) return;
            PlayerPrefs.SetInt(CHAVE_ABRINDO, 0); PlayerPrefs.Save();
        }

        public static void GravarSeguro(int q) { if (EstadoDemo.SemGravar || SoTeste) return; PlayerPrefs.SetInt(CHAVE_SEGURO, q); PlayerPrefs.Save(); }

        // 12/11/2026 (t36, Eduardo: "do nada tá baixando a resolução do jogo"): o Automático descia Média → Baixa no meio do jogo
        // (Centro pesado, p95 > 28 ms) e a Baixa punha o render interno em 70–80% (até 720p) + FXAA — imagem borrada sem ele mexer.
        // Agora a NITIDEZ (escala do render interno e antisserrilhado) é a do nível escolhido por ele (manual) ou, no Automático,
        // a da máquina, fixa a sessão inteira; o Automático só troca sombras, distância e densidade. Exceção: ele escolher
        // "Automático" no menu (explícito) — aí a escala acompanha o nível e toda troca aparece na tela.
        public const string CHAVE_AUTO_EXPLICITO = "pipaverse.qual.auto_explicito";
        static int autoExplicitoSessao = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarSessao() => autoExplicitoSessao = -1;   // Play sem recarregar o domínio

        /// <summary>O jogador escolheu "Automático" no menu: só então o automático pode mexer na escala do render (com aviso na tela).</summary>
        public static bool AutoExplicito => autoExplicitoSessao >= 0 ? autoExplicitoSessao == 1 : (!SoTeste && PlayerPrefs.GetInt(CHAVE_AUTO_EXPLICITO, 0) == 1);

        public static void MarcarAutoExplicito(bool v)
        {
            autoExplicitoSessao = v ? 1 : 0;
            if (!EstadoDemo.SemGravar && !SoTeste) PlayerPrefs.SetInt(CHAVE_AUTO_EXPLICITO, v ? 1 : 0);
        }

        /// <summary>Nível que decide a nitidez para o nível <paramref name="nivel"/>: ele mesmo (manual ou Automático explícito) ou o da máquina.</summary>
        public static int Nitidez(int nivel, bool manual) => manual || AutoExplicito ? nivel : MenuInicial.NivelDaMaquina();

        /// <summary>Decide, quadro a quadro, se o Automático deve descer (−1) ou subir (+1) um nível.</summary>
        public sealed class Controlador
        {
            readonly List<float> ms = new List<float>(512);
            readonly FrameTiming[] ft = new FrameTiming[1];
            float janela, desdeTroca, cpu, gpu; int nT, ruins, boas; bool subiuRecente, semSubir;
            public string UltimoMotivo { get; private set; } = "";

            /// <summary>Recomeça a contagem (troca de nível, carregamento, pausa).</summary>
            public void Zerar() { ms.Clear(); janela = 0f; cpu = gpu = 0f; nT = 0; ruins = boas = 0; }

            public int Quadro(float dt, int nivel, int maximo)
            {
                desdeTroca += dt;
                if (subiuRecente && desdeTroca > BLOQUEIO_APOS_SUBIR) subiuRecente = false;
                ms.Add(dt * 1000f); janela += dt;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += (float)ft[0].cpuMainThreadFrameTime; gpu += (float)ft[0].gpuFrameTime; nT++; }
                if (janela < JANELA) return 0;
                ms.Sort();
                float p95 = ms[Mathf.Clamp(Mathf.CeilToInt(0.95f * ms.Count) - 1, 0, ms.Count - 1)];
                float c = nT > 0 ? cpu / nT : 0f, g = nT > 0 ? gpu / nT : 0f;
                ms.Clear(); janela = 0f; cpu = gpu = 0f; nT = 0;
                string gargalo = g > c * 1.1f ? "placa de vídeo" : "processador";
                if (nivel > 0 && p95 > P95_DESCER[nivel]) { ruins++; boas = 0; } else ruins = 0;
                if (nivel < maximo && p95 < P95_SUBIR) boas++; else boas = 0;
                if (ruins >= JANELAS_DESCER)
                {
                    if (subiuRecente) semSubir = true;   // subiu e não aguentou: fica neste nível pelo resto da sessão
                    UltimoMotivo = $"p95 {p95:F0} ms > {P95_DESCER[nivel]:F0} (CPU {c:F0} ms, GPU {g:F0} ms: {gargalo})";
                    Trocou(); return -1;
                }
                if (!semSubir && boas >= JANELAS_SUBIR && desdeTroca > INTERVALO_SUBIR)
                {
                    UltimoMotivo = $"folga: p95 {p95:F0} ms < {P95_SUBIR:F0} por {JANELAS_SUBIR * JANELA:F0} s";
                    Trocou(); subiuRecente = true; return +1;
                }
                return 0;
            }

            /// <summary>Segundos desde a última troca (para gravar o nível seguro).</summary>
            public float DesdeTroca => desdeTroca;
            void Trocou() { desdeTroca = 0f; ruins = boas = 0; }
        }
    }
}

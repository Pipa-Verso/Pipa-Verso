using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Orçamento de vídeo pelo tamanho REAL da máquina (06/11/2026, agente RR; PC do Eduardo: 14 GB / placa de 2 GB → 12 GB de RAM
    /// e placa cheia já no quarto; público-alvo: 4 GB de RAM e 512 MB de vídeo).
    /// <list type="bullet">
    /// <item><b>Perfil mínimo</b> (<see cref="Minimo"/>: placa ≤ <see cref="VRAM_MINIMO"/> MB ou RAM ≤ <see cref="RAM_MINIMO"/> MB):
    ///   além do PC fraco (que ele implica), texturas do cenário a 1/4 (globalTextureMipmapLimit 2; a interface tem ignoreMipmapLimit e
    ///   fica inteira), o streaming pode descer mais um nível longe, render interno até 60%, sombra 512 px até 25 m, menos carros.</item>
    /// <item><b>Teto adaptativo das texturas</b> (placas até 4,6 GB, nunca na Alta de placa grande): a cada <see cref="INTERVALO"/> s lê
    ///   o uso da placa e o orçamento do driver (<see cref="MemoriaVideo"/>, DXGI). Se o uso passa de <see cref="PRESSAO_DESCE"/> do
    ///   orçamento (a placa vai transbordar para a RAM — os 12 GB) o orçamento do streaming de texturas desce <see cref="PASSO_MB"/>;
    ///   com folga (&lt; <see cref="PRESSAO_SOBE"/>) volta a subir até o normal. O streaming corta primeiro o mip de quem está longe ou
    ///   fora da tela; o piso garante o que não faz streaming (interface, roupas tingidas) + <see cref="PisoMb"/>.</item>
    /// </list>
    /// Teste nesta máquina: <c>-vram N</c> e <c>-ram N</c> fingem uma placa/RAM de N MB (o orçamento do driver vira
    /// <see cref="FRACAO_ORC_EMULADO"/> × N, como numa placa de verdade). Não mexe na carga das cenas (PP/QQ).
    /// </summary>
    public class OrcamentoVideo : MonoBehaviour
    {
        public const int VRAM_MINIMO = 1024, RAM_MINIMO = 6144;
        public const float INTERVALO = 2f, PRESSAO_DESCE = 0.92f, PRESSAO_SOBE = 0.80f, PASSO_MB = 64f, FRACAO_ORC_EMULADO = 0.85f;

        static int vram = -1, ram = -1; static bool emulaVram;
        /// <summary>Memória de vídeo da máquina em MB (real, ou a de <c>-vram N</c> num teste).</summary>
        public static int VramMb { get { Decidir(); return vram; } }
        /// <summary>RAM da máquina em MB (real, ou a de <c>-ram N</c> num teste).</summary>
        public static int RamMb { get { Decidir(); return ram; } }
        /// <summary>Máquina do perfil mínimo (placa ≤ 1 GB ou RAM ≤ 6 GB).</summary>
        // O Android compartilha memória. Usar o orçamento leve também quando
        // o driver reporta mais VRAM que a faixa das placas integradas de PC.
#if UNITY_ANDROID && !UNITY_EDITOR
        static bool Celular => true;
#else
        static bool Celular => false;
#endif
        // A RAM abaixo de 4 GiB inclui a faixa do Redmi MT6833 (3606 MiB).
        // 300/600 em cada eixo equivale a 1/4 dos pixels no mesmo aspecto.
        public static bool AndroidLeve => Celular && (RamMb <= 4096 || VramMb <= 1024);
        public static bool Minimo => Celular || VramMb <= VRAM_MINIMO || (RamMb > 0 && RamMb <= RAM_MINIMO);
        /// <summary>O teto adaptativo das texturas age nesta máquina (placa até 4,6 GB).</summary>
        public static bool Adaptativo => VramMb <= 4600;
        /// <summary>Piso do orçamento das texturas acima do que não faz streaming (MB).</summary>
        public static float PisoMb => Minimo ? 64f : 160f;

        /// <summary>Teto atual do orçamento de streaming (MB); infinito = sem teto.</summary>
        public static float TetoMb { get; private set; } = float.PositiveInfinity;
        /// <summary>Uma linha do estado, para o desempenho.txt/Player.log.</summary>
        public static string Estado => $"orçamento: vram {VramMb}{(emulaVram ? " (emulada)" : "")} ram {RamMb} MB{(Minimo ? " PERFIL MÍNIMO" : "")}" +
                                       (Adaptativo ? $", teto texturas {(float.IsInfinity(TetoMb) ? "livre" : TetoMb.ToString("F0") + " MB")}, descidas {descidas}" : "");

        static int descidas;

        static int ArgI(string nome)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, nome);
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int v) ? v : -1;
        }

        static void Decidir()
        {
            if (vram >= 0) return;
            int v = ArgI("-vram"), r = ArgI("-ram");
            emulaVram = v > 0;
            vram = v > 0 ? v : SystemInfo.graphicsMemorySize;
            ram = r > 0 ? r : SystemInfo.systemMemorySize;
        }

        /// <summary>Orçamento de streaming <paramref name="desejado"/> (MB) limitado pelo teto adaptativo.</summary>
        public static float Limitar(float desejado) => Mathf.Min(desejado, CenarioAndroid.Plano != null && CenarioAndroid.Plano.Pressao ? 64f :
            AndroidLeve ? Mathf.Min(TetoMb, RamMb <= 2048 ? 64f : 96f) : TetoMb);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            Decidir();
            if (Minimo) QualitySettings.globalTextureMipmapLimit = 2;   // depois o PcFraco pode pôr 1: reaplicado em AplicarUrp
            if (Application.isEditor) return;
            var go = new GameObject("OrcamentoVideo") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<OrcamentoVideo>();
            Debug.Log("[OrcamentoVideo] " + Estado + $" | placa {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB, RAM {SystemInfo.systemMemorySize} MB");
        }

        /// <summary>Perfil mínimo no asset URP (chamado no fim do <see cref="PerfilGrafico.AplicarUrp"/>, a cada troca de nível).</summary>
        public static void AplicarUrp(UniversalRenderPipelineAsset urp)
        {
            if (!Minimo || urp == null) return;
            QualitySettings.globalTextureMipmapLimit = 2;
            urp.renderScale = Mathf.Min(urp.renderScale, 0.6f);
            urp.mainLightShadowmapResolution = 512;
            urp.shadowDistance = Mathf.Min(urp.shadowDistance, 25f);
            urp.shadowCascadeCount = 1;
            urp.msaaSampleCount = 1;
            // 06/11 (noite, meta 512 MB): render interno até 600 px de altura; HDR e GPU Resident Drawer desligados (A/B:
            // -hdr-on / -grd-on religam para medir); o GRD guarda buffers de instância de toda a cidade carregada na placa
            if (Screen.height > 0) urp.renderScale = Mathf.Min(urp.renderScale, (AndroidLeve ? 300f : Celular ? 480f : 600f) / Screen.height);
            // Reconstrução da cena sem o passe FSR. O Canvas de sobreposição mantém a resolução.
            if (AndroidLeve)
            {
                QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, 0.35f);
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.softParticles = false;
            }
            if (Celular) urp.upscalingFilter = UpscalingFilterSelection.Linear;
            if (!Arg("-hdr-on")) urp.supportsHDR = false;
            if (!Arg("-grd-on")) urp.gpuResidentDrawerMode = UnityEngine.Rendering.GPUResidentDrawerMode.Disabled;
        }

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        /// <summary>
        /// Raio (m) em que os moradores Genies são montados no perfil mínimo (fora dele, o de sempre). 07/11/2026 (agente QQ, b12;
        /// coordenador): 70 → 45 m — censo da b10 no mínimo: 53 MB de textura de personagem só em montados ativos fora da tela. A
        /// histerese do VV continua (NpcsGenies: desmonta só além de Raio + 30 m).
        /// </summary>
        public const float RAIO_MORADORES_MINIMO = 45f;
        public static float RaioMoradores(float normal) => Minimo ? Mathf.Min(normal, AndroidLeve ? 24f : Celular ? 32f : RAIO_MORADORES_MINIMO) : normal;
        /// <summary>Quantos moradores extras a cidade espalha no perfil mínimo (fora dele, o de sempre).</summary>
        public static int MoradoresExtras(int normal) => Minimo ? Mathf.Min(normal, AndroidLeve ? 8 : Celular ? 15 : 30) : normal;

        int altas, baixas;

        void Start() => InvokeRepeating(nameof(Conferir), 10f, INTERVALO);

        void Conferir()
        {
            if (!Adaptativo || !QualitySettings.streamingMipmapsActive) return;
            var l = MemoriaVideo.Ler();
            if (l.vidLocalMb < 0 || l.vidLocalOrcMb <= 0) return;
            float orc = emulaVram ? Mathf.Min(l.vidLocalOrcMb, vram * FRACAO_ORC_EMULADO) : l.vidLocalOrcMb;
            // na placa emulada, o que já transbordou para a compartilhada também conta (numa placa pequena de verdade estaria aqui)
            // 06/11 (2ª rodada): o maior entre a DXGI e o contador do Windows (na build 3 a DXGI subestimava a cidade 3–4×)
            float uso = l.VideoUsoMb + (emulaVram ? Mathf.Max(0f, Mathf.Max(l.vidNaoLocalMb, l.winCompartilhadaMb) - 64f) : 0f);
            float p = uso / orc;
            float fixo = Texture.nonStreamingTextureMemory / (1024f * 1024f);
            float piso = fixo + PisoMb;
            if (p > PRESSAO_DESCE) { altas++; baixas = 0; } else if (p < PRESSAO_SOBE) { baixas++; altas = 0; } else { altas = baixas = 0; }
            float atual = QualitySettings.streamingMipmapsMemoryBudget;
            if (altas >= 2 && atual > piso + 1f)
            {
                TetoMb = Mathf.Max(piso, Mathf.Min(atual, Texture.totalTextureMemory / (1024f * 1024f)) - PASSO_MB);
                QualitySettings.streamingMipmapsMemoryBudget = TetoMb;
                descidas++; altas = 0;
                Debug.Log($"[OrcamentoVideo] placa em {p:P0} do orçamento ({uso:F0}/{orc:F0} MB): texturas {atual:F0} → {TetoMb:F0} MB (piso {piso:F0})");
            }
            else if (baixas >= 5 && !float.IsInfinity(TetoMb))
            {
                TetoMb += PASSO_MB; baixas = 0;
                float normal = fixo + Avatares.StreamingTexturas.FatiaPersonagens();
                if (TetoMb >= normal) TetoMb = float.PositiveInfinity;
                QualitySettings.streamingMipmapsMemoryBudget = Limitar(normal);
                Debug.Log($"[OrcamentoVideo] folga ({p:P0}): teto das texturas {(float.IsInfinity(TetoMb) ? "livre" : TetoMb.ToString("F0") + " MB")}");
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Perfil de render por nível de qualidade (0 Baixa/leve, 1 Média, 2 Alta) no asset URP — 04/11/2026, plano de otimização,
    /// etapa 4: aplicado ANTES de a cidade carregar (<see cref="AntesDoMundo"/>, com o nível de <see cref="Demo.QualidadeAuto"/>)
    /// e de novo a cada troca de nível (JogoDemo.Qualidade). Leve: render interno de até 720p (FSR reconstrói), sombra principal
    /// curta de 1024 em 1 cascata, sem MSAA. Antes o asset abria na Alta (sombra 4096, MSAA 4×, 100%) e só baixava depois da cidade.
    /// </summary>
    public static class PerfilGrafico
    {
        /// <summary>Altura máxima do render interno no perfil leve (px).</summary>
        public const int ALTURA_LEVE = 720;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AntesDoMundo()
        {
            int q = Demo.QualidadeAuto.NivelInicial();
            NivelNitidez = Demo.QualidadeAuto.Nitidez(q, Demo.QualidadeAuto.Manual);
            ultimaEscala = -1f; ultimaTela = Vector2Int.zero;
            AplicarUrp(q);
            ArgumentosDeTeste();
            Debug.Log($"[PerfilGrafico] antes do mundo: nível {q} ({Demo.QualidadeAuto.Descricao})");
        }

        /// <summary>
        /// 04/11/2026 (agente J, CPU da Alta): só para comparações A/B do percurso pela linha de comando; sem argumento nada muda.
        /// <c>-vsync N</c> fixa o QualitySettings.vSyncCount (0 = sem esperar o monitor) e <c>-lodbias X</c> fixa o lodBias, para separar
        /// quanto do quadro da Alta é espera do vsync e quanto vem dos desenhos a mais do LOD. Nada é gravado.
        /// </summary>
        static void ArgumentosDeTeste()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-vsync");
            if (i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int v)) { QualitySettings.vSyncCount = Mathf.Clamp(v, 0, 4); Debug.Log($"[PerfilGrafico] teste: vSyncCount {QualitySettings.vSyncCount}"); }
            i = System.Array.IndexOf(a, "-lodbias");
            if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lb))
            { LodBiasTeste = Mathf.Clamp(lb, 0.2f, 4f); QualitySettings.lodBias = LodBiasTeste; Debug.Log($"[PerfilGrafico] teste: lodBias {LodBiasTeste}"); }
        }

        /// <summary>lodBias fixado por <c>-lodbias</c> (teste), ou −1. Reaplicado a cada troca de nível em <see cref="AplicarUrp"/>.</summary>
        public static float LodBiasTeste { get; private set; } = -1f;

        /// <summary>Escala do render interno para o nível <paramref name="q"/>.</summary>
        public static float EscalaRender(int q)
        {
            if (q > 0) return 1f;   // média e alta: resolução da tela (Web incluída, 27/10/2026)
            float teto = Screen.height > 0 ? Mathf.Min(1f, (float)ALTURA_LEVE / Screen.height) : 1f;
            return Mathf.Min(Demo.MenuInicial.MaquinaFraca ? 0.7f : 0.8f, teto);
        }

        /// <summary>
        /// Nível que decide a nitidez (escala do render interno e antisserrilhado) — 12/11/2026 (t36): o escolhido pelo jogador ou, no
        /// Automático, o da máquina, fixo na sessão (<see cref="Demo.QualidadeAuto.Nitidez"/>). −1 = ainda não decidido (usa o nível).
        /// </summary>
        public static int NivelNitidez { get; private set; } = -1;
        public static void DefinirNitidez(int n) => NivelNitidez = Mathf.Clamp(n, 0, 2);

        static float ultimaEscala = -1f; static Vector2Int ultimaTela;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarSessao() { NivelNitidez = -1; ultimaEscala = -1f; ultimaTela = Vector2Int.zero; }

        /// <summary>Escala atual do render interno no asset URP (−1 sem URP).</summary>
        public static float EscalaAtual => UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u ? u.renderScale : -1f;

        /// <summary>
        /// 12/11/2026 (t36): registra no log QUALQUER troca da escala do render ou do tamanho da tela, venha de onde vier. Chamado a
        /// cada quadro de jogo (JogoDemo.AjusteAutomatico) e no fim de <see cref="AplicarUrp"/>.
        /// </summary>
        public static void Vigiar(string motivo = "")
        {
            float e = EscalaAtual;
            var tela = new Vector2Int(Screen.width, Screen.height);
            if (ultimaEscala >= 0f && Mathf.Abs(e - ultimaEscala) > 0.001f)
                Debug.Log($"[Resolucao] render interno {ultimaEscala:F2} → {e:F2} ({Mathf.RoundToInt(tela.y * e)}p) — {(motivo.Length > 0 ? motivo : "trocado fora do PerfilGrafico")}");
            if (ultimaTela != Vector2Int.zero && tela != ultimaTela)
                Debug.Log($"[Resolucao] tela {ultimaTela.x}x{ultimaTela.y} → {tela.x}x{tela.y} ({Screen.fullScreenMode})");
            ultimaEscala = e; ultimaTela = tela;
        }

        public static void AplicarUrp(int q)
        {
            if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            int n = NivelNitidez >= 0 ? NivelNitidez : q;
            urp.renderScale = EscalaRender(n);
            urp.upscalingFilter = UpscalingFilterSelection.FSR;
            // Sombras: a câmera fica a 5,5 m (até 10 m) do jogador; a primeira cascata cobre 12 m para ele estar sempre na mais
            // nítida. 20/10/2026 (60 fps): cada cascata redesenha todos os objetos com sombra; alta 4→2 cascatas (90→70 m), média 3→2
            urp.shadowDistance = q == 0 ? 35f : q == 1 ? 50f : 70f;
            urp.shadowCascadeCount = q == 0 ? 1 : 2;
            urp.cascade2Split = 15f / (q == 1 ? 50f : 70f);
            urp.cascade3Split = new Vector2(12f / 60f, 30f / 60f);
            urp.cascade4Split = new Vector3(12f / 90f, 30f / 90f, 55f / 90f);
            urp.cascadeBorder = 0.15f;
            urp.mainLightShadowmapResolution = q == 0 ? 1024 : q == 1 ? 2048 : 4096;
            // 03/11/2026 (faixas e anéis na sombra da laje no fim da tarde): 0,25/0,3 dava acne com o sol baixo
            urp.shadowDepthBias = q == 0 ? 1.0f : 0.8f;
            urp.shadowNormalBias = q == 0 ? 1.0f : 0.7f;
            urp.msaaSampleCount = q == 2 ? 4 : 1;
            if (LodBiasTeste > 0f) QualitySettings.lodBias = LodBiasTeste;   // teste A/B (-lodbias): o PcFraco/qualidade não sobrescrevem
            OrcamentoVideo.AplicarUrp(urp);   // 06/11/2026 (agente RR): perfil mínimo (placa até 1 GB / RAM até 6 GB) por cima do nível
            Horizonte.Aplicar(q);   // 05/11/2026 (agente DD): corte distante, névoa, oclusão e tamanho mínimo da GPU por perfil
            if (ultimaEscala < 0f) Debug.Log($"[Resolucao] início: render interno {urp.renderScale:F2} ({Mathf.RoundToInt(Screen.height * urp.renderScale)}p), tela {Screen.width}x{Screen.height}, nível {q}, nitidez {n}");
            Vigiar($"nível {q}, nitidez {n}");
        }
    }
}

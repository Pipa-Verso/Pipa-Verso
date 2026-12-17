using System.Collections;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Texturas dos personagens em qualidade original sem estourar a memória de vídeo
    /// (26/09/2026). As texturas do Meshy vão no jogo inteiras (4096 e 8192 px), com
    /// mipmap streaming: a placa só guarda a resolução que cada personagem precisa
    /// na tela agora. Quem chega perto da câmera recebe a textura completa; quem está
    /// longe usa um mip menor, que naquela distância é idêntico na tela.
    ///
    /// Sem isso, 23 texturas de 4096–8192 px ocupavam ~1,8 GB numa Radeon integrada
    /// de 2 GB e o jogo caía para 10–20 FPS.
    ///
    /// O orçamento é o que as texturas fixas (cidade, interface) já usam mais uma
    /// fatia para os personagens, proporcional à memória de vídeo da máquina.
    /// </summary>
    public class StreamingTexturas : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            Ligar(512);
            QualitySettings.activeQualityLevelChanged += (_, __) => Ligar(QualitySettings.streamingMipmapsMemoryBudget);
            var go = new GameObject("StreamingTexturas") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<StreamingTexturas>();
        }

        static void Ligar(float orcamento)
        {
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            // pode descer até 1/8 da resolução (8192 → 1024) quando o personagem está longe
            // 06/11/2026 (agente RR): no perfil mínimo (placa de até 1 GB) o que está longe pode descer mais um nível (1/16)
            QualitySettings.streamingMipmapsMaxLevelReduction = Mundo.OrcamentoVideo.Minimo ? 4 : 3;
            QualitySettings.streamingMipmapsMemoryBudget = Mundo.OrcamentoVideo.Limitar(orcamento);   // 06/11 (RR): teto adaptativo pela placa
        }

        /// <summary>Fatia de memória para as texturas dos personagens, em MB.</summary>
        public static float FatiaPersonagens()
        {
            int vram = Mathf.Max(512, Mundo.OrcamentoVideo.VramMb);   // 06/11/2026 (RR): a placa real (ou a de -vram N num teste)
            if (Mundo.OrcamentoVideo.Minimo) return Mathf.Clamp(vram * 0.25f, 96f, 256f);   // perfil mínimo: 128 MB numa placa de 512 MB
            // placa de até 2,5 GB (PC fraco): as malhas da cidade já ocupam ~1,5 GB da placa; 35% (717 MB) a transbordava para a RAM
            if (vram <= 2600) return Mathf.Clamp(vram * 0.2f, 256f, 512f);
            // 20/10/2026: desde a compressão das texturas da cidade (que agora também entram no streaming) a fatia de 18% ficava no limite
            // (1234 de 1245 MB) e o que estava perto podia cair de resolução; 35% da placa, até 2,2 GB. Personagens não entram (sem streaming).
            return Mathf.Clamp(vram * 0.35f, 300f, 2200f);
        }

        IEnumerator Start()
        {
            // espera a cena carregar para medir o que já é fixo
            for (int i = 0; i < 30; i++) yield return null;
            while (true)
            {
                float fixo = Texture.nonStreamingTextureMemory / (1024f * 1024f);
                float alvo = fixo + FatiaPersonagens();
                if (Mathf.Abs(alvo - QualitySettings.streamingMipmapsMemoryBudget) > 16f) Ligar(alvo);
                yield return new WaitForSecondsRealtime(5f);
            }
        }
    }
}

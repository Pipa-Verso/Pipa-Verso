using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Placa de vídeo de 2 GB (17/10/2026, Eduardo: "rodar de boa em um pc com 2gb de GPU"). Em 12/10 o jogo usava 3,3 GB de vídeo
    /// (2 GB de texturas). Na máquina fraca (<see cref="Demo.MenuInicial.MaquinaFraca"/>: até 2,5 GB ou vídeo integrado) as texturas do
    /// cenário carregam a partir do 2º nível de mip (metade da resolução, 1/4 da memória) e o LOD troca para o modelo leve um pouco
    /// antes. Imagens de interface (logo, fundo do menu, ícones, HUD) ficam fora: o importador delas tem ignoreMipmapLimit
    /// (Editor/BuildWindows.InterfaceSemLimiteDeMip) — elas não podem perder resolução (logo pixelada em 12/10).
    /// Nada é apagado; nas outras placas não muda nada.
    /// </summary>
    public static class PcFraco
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Aplicar()
        {
            if (!Demo.MenuInicial.MaquinaFraca) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            // 27/10/2026 (Web, plano do Eduardo): as texturas já vêm no tamanho certo da versão Web (tools/web) — sem cortar o mip;
            // anisotrópico 4× deixa rua, calçada e parede inclinada nítidas até longe
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(4, 4);
            QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, 0.85f);
#else
            // 04/11/2026: vale também para a build otimizada do Windows (antes ela seguia a regra da Web): medido com -pc-fraco,
            // 1.536 MB de texturas na memória de vídeo — não cabe numa placa de 2 GB. Pela metade: ~1/4 da memória.
            QualitySettings.globalTextureMipmapLimit = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, 0.7f);
#endif
            QualitySettings.softParticles = false;
            Debug.Log($"[PcFraco] placa {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB): texturas do cenário a 1/2, lodBias {QualitySettings.lodBias}");
        }
    }
}

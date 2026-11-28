using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Quatro ossos por vértice em qualquer nível de qualidade (26/09/2026).
    /// Os níveis Baixo/Médio/Alto do projeto vinham com 2 ossos por vértice (Muito
    /// Baixo com 1): nos PCs fracos, que rodam nesses níveis, o cotovelo, o ombro e
    /// o joelho dos personagens amassavam ("os membros estão se distorcendo").
    /// Os modelos são exportados com até 4 ossos por vértice, normalizados.
    /// O custo a mais é pequeno (a pele é calculada uma vez por quadro por personagem).
    /// </summary>
    public static class PesosDePele
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            Garantir();
            QualitySettings.activeQualityLevelChanged += (_, __) => Garantir();
        }

        public static void Garantir()
        {
            if (QualitySettings.skinWeights != SkinWeights.FourBones)
                QualitySettings.skinWeights = SkinWeights.FourBones;
        }
    }
}

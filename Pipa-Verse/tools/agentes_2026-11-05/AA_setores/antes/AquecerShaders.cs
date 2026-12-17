using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Shaders prontos antes de jogar (04/11/2026, plano de otimização). Medido: na 1ª vez que o jogo roda depois de uma build
    /// (e na 1ª vez de qualquer jogador), chegar a um bairro novo congelava o jogo por 3 a 12,7 s — a placa compila na hora cada
    /// shader que aparece pela primeira vez; na 2ª vez, com o cache do driver, o mesmo trecho tinha 0,15 s. A coleção
    /// Resources/Shaders/VariantesCidade (gerada no editor por tools/ue/rs/variantes_varrer.cs + variantes_salvar.cs: todos os
    /// bairros, 8 direções, os 3 níveis de qualidade, dia e noite) é compilada aos poucos na tela de carregamento
    /// (<see cref="Passo"/> por quadro), e não mais no meio do jogo.
    /// </summary>
    public static class AquecerShaders
    {
        public const string RECURSO = "Shaders/VariantesCidade";
        /// <summary>Variantes compiladas por quadro na tela de carregamento (a barra continua andando).</summary>
        public const int POR_QUADRO = 24;
        static ShaderVariantCollection colecao;
        static bool feito, carregou;

        /// <summary>Fração pronta (0–1); 1 também quando não há coleção.</summary>
        public static float Progresso { get; private set; }
        public static bool Pronto => feito;

        /// <summary>Compila mais um pedaço; devolve true quando terminou.</summary>
        public static bool Passo()
        {
            if (feito) return true;
            if (!carregou)
            {
                carregou = true;
                colecao = Resources.Load<ShaderVariantCollection>(RECURSO);
                if (colecao == null || colecao.variantCount == 0) { feito = true; Progresso = 1f; return true; }
                Debug.Log($"[AquecerShaders] {colecao.shaderCount} shaders, {colecao.variantCount} variantes");
            }
            float t0 = Time.realtimeSinceStartup;
            feito = colecao.WarmUpProgressively(POR_QUADRO);
            Progresso = feito ? 1f : Mathf.Clamp01(colecao.warmedUpVariantCount / (float)Mathf.Max(1, colecao.variantCount));
            if (feito) Debug.Log($"[AquecerShaders] pronto ({colecao.warmedUpVariantCount} variantes)");
            return feito;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Shaders prontos antes de jogar (04/11/2026, plano de otimização). Medido: na 1ª vez que o jogo roda depois de uma build
    /// (e na 1ª vez de qualquer jogador), chegar a um bairro novo congelava o jogo por 3 a 12,7 s — a placa compila na hora cada
    /// shader que aparece pela primeira vez; na 2ª vez, com o cache do driver, o mesmo trecho tinha 0,15 s. A coleção
    /// Resources/Shaders/VariantesCidade (gerada no editor por tools/ue/varrer_variantes.sh + tools/ue/c/var_salvar.cs: todos os
    /// bairros, 8 direções, os 3 níveis de qualidade, dia e noite) é compilada aos poucos na tela de carregamento
    /// (<see cref="Passo"/> por quadro), e não mais no meio do jogo.
    /// 05/11/2026 (agente AA): a coleção foi gravada no projeto principal, que não tem a cidade em setores, e por isso NÃO tem o
    /// shader da versão distante (PipaVerse/SetorDistante, passes ForwardLit/DepthOnly/DepthNormals × névoa). Na build com setores
    /// cada célula distante aparecia pela 1ª vez no meio do jogo. Agora, depois da coleção, as variantes dele (todas as névoas,
    /// inclusive a de embaixo d'água) são montadas aqui e aquecidas também (<see cref="Extras"/>); sem o shader, não faz nada.
    /// </summary>
    public static class AquecerShaders
    {
        public const string RECURSO = "Shaders/VariantesCidade";
        /// <summary>Variantes compiladas por quadro na tela de carregamento (a barra continua andando).</summary>
        public const int POR_QUADRO = 24;
        /// <summary>Shaders que a coleção gravada não tem e que só existem na build com setores.</summary>
        public static readonly string[] EXTRAS = { "PipaVerse/SetorDistante" };
        static readonly string[][] NEVOAS = { new string[0], new[] { "FOG_LINEAR" }, new[] { "FOG_EXP" }, new[] { "FOG_EXP2" } };
        static readonly List<ShaderVariantCollection> colecoes = new List<ShaderVariantCollection>();
        static int indice, total, prontasAntes;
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
                var c = Resources.Load<ShaderVariantCollection>(RECURSO);
                if (c != null && c.variantCount > 0) colecoes.Add(c);
                var x = Extras();
                if (x != null) colecoes.Add(x);
                foreach (var k in colecoes) total += k.variantCount;
                if (total == 0) { feito = true; Progresso = 1f; return true; }
                Debug.Log($"[AquecerShaders] {colecoes.Count} coleções, {total} variantes (extras dos setores: {(x != null ? x.variantCount : 0)})");
            }
            while (indice < colecoes.Count)
            {
                var c = colecoes[indice];
                if (!c.WarmUpProgressively(POR_QUADRO)) break;
                prontasAntes += c.variantCount; indice++;
                if (indice < colecoes.Count) return false;   // a próxima coleção começa no próximo quadro
            }
            feito = indice >= colecoes.Count;
            int prontas = prontasAntes + (indice < colecoes.Count ? colecoes[indice].warmedUpVariantCount : 0);
            Progresso = feito ? 1f : Mathf.Clamp01(prontas / (float)Mathf.Max(1, total));
            if (feito) Debug.Log($"[AquecerShaders] pronto ({prontasAntes} variantes)");
            return feito;
        }

        /// <summary>
        /// Coleção montada em código com as variantes dos <see cref="EXTRAS"/> (passes do URP = PassType.ScriptableRenderPipeline;
        /// cada pass ignora a palavra de névoa que não declara). Null quando nenhum deles está carregado.
        /// </summary>
        public static ShaderVariantCollection Extras()
        {
            ShaderVariantCollection c = null;
            foreach (var nome in EXTRAS)
            {
                var sh = Shader.Find(nome);
                if (sh == null) continue;
                foreach (var kw in NEVOAS)
                {
                    try
                    {
                        var v = new ShaderVariantCollection.ShaderVariant(sh, PassType.ScriptableRenderPipeline, kw);
                        if (c == null) c = new ShaderVariantCollection { name = "VariantesSetores" };
                        c.Add(v);
                    }
                    catch (System.ArgumentException) { }   // variante que o shader não tem (só o editor confere)
                }
            }
            return c != null && c.variantCount > 0 ? c : null;
        }
    }
}

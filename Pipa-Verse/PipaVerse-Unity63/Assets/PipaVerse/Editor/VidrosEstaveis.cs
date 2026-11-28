using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// 03/11/2026 (vídeo "Brilho dos vidros": vidro de todos os prédios estourado e piscando).
    /// Causa medida nos .mat: vidro quase espelho (glTF roughness 0,05 + metallic 0,6 nos 45 prédios "Reais"; URP/Lit
    /// smoothness 0,95–1,0 nas lojas) refletindo o disco HDR do sol (×9) e o realce especular do sol num ponto menor que
    /// um pixel — o ponto acende/apaga de um quadro para o outro e o bloom espalha.
    /// Aqui, só materiais de vidro de construção (nome vidro/janela/glass/window/vitrine/cristal, fora veículos, espelhos e
    /// lã de vidro): metal 0 (vidro é dielétrico, F0 0,04), lisura limitada, realce especular do sol desligado no URP/Lit
    /// (o reflexo do céu continua — é ele que faz o vidro parecer vidro) e cor escurecida na mesma proporção do metal tirado,
    /// para o vidro não clarear. Idempotente: rodar de novo não muda nada.
    /// </summary>
    public static class VidrosEstaveis
    {
        /// <summary>Lisura máxima no URP/Lit (realce do sol desligado, só reflexo do céu borrado pelo mip).</summary>
        public const float LisuraMaxLit = 0.75f;
        /// <summary>Rugosidade mínima no glTF (o shader do glTFast não tem chave para desligar o realce do sol).</summary>
        public const float RugosidadeMinGltf = 0.40f;
        /// <summary>Quanto escurece a cor por unidade de metal tirado (metal 0,6 → cor × 0,67).</summary>
        public const float EscurecerPorMetal = 0.55f;
        /// <summary>Emissão máxima (HDR) aceita num vidro; acima disso vai para o bloom.</summary>
        public const float EmissaoMax = 0.9f;

        static readonly Regex Vidro = new Regex(@"vidr|janel|glass|window|vitrin|cristal|crystal", RegexOptions.IgnoreCase);
        static readonly Regex Fora = new Regex(@"fibra|aislamiento|abas_da|borda_|caixilho|moldura|int_ceu|espelho|mirror|lights_and", RegexOptions.IgnoreCase);

        [MenuItem("Pipa Verse/Vidros/Medir vidros dos prédios")]
        public static void MenuMedir() => Debug.Log(Rodar(false));

        [MenuItem("Pipa Verse/Vidros/Estabilizar vidros dos prédios (aplicar)")]
        public static void MenuAplicar() => Debug.Log(Rodar(true));

        /// <summary>Mede (aplicar=false) ou corrige (aplicar=true) todos os .mat de vidro em Assets/PipaVerse. Devolve o relatório.</summary>
        public static string Rodar(bool aplicar)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int vistos = 0, mudados = 0;
            var porPasta = new Dictionary<string, int>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse" }))
            {
                var caminho = AssetDatabase.GUIDToAssetPath(guid);
                if (!caminho.EndsWith(".mat") || caminho.Contains("/Veiculos/")) continue;
                var nome = System.IO.Path.GetFileNameWithoutExtension(caminho);
                if (!Vidro.IsMatch(nome) || Fora.IsMatch(nome)) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
                if (m == null || m.shader == null) continue;
                vistos++;
                string antes = Descrever(m, ci);
                bool mudou = aplicar ? Corrigir(m) : PrecisaCorrigir(m);
                if (!mudou) continue;
                mudados++;
                if (aplicar) EditorUtility.SetDirty(m);
                // agrupa os 45 "Vidro_janela_real_compr" iguais numa linha só
                string chave = nome + " | " + antes + (aplicar ? " -> " + Descrever(m, ci) : "");
                porPasta[chave] = porPasta.TryGetValue(chave, out var n) ? n + 1 : 1;
            }
            if (aplicar) AssetDatabase.SaveAssets();
            sb.Append(aplicar ? "VIDROS aplicado: " : "VIDROS medido: ").Append(mudados).Append(" de ").Append(vistos).Append(" vidros fora do limite. ");
            foreach (var kv in porPasta) sb.Append("[").Append(kv.Value).Append("x ").Append(kv.Key).Append("] ");
            return sb.ToString();
        }

        static bool EhGltf(Material m) => m.HasProperty("roughnessFactor") && m.HasProperty("metallicFactor");
        static bool EhLit(Material m) => m.HasProperty("_Smoothness") && m.HasProperty("_Metallic");

        static bool PrecisaCorrigir(Material m)
        {
            if (EhGltf(m)) return m.GetFloat("metallicFactor") > 0f || m.GetFloat("roughnessFactor") < RugosidadeMinGltf - 1e-4f || EmissaoAlta(m, "emissiveFactor");
            if (EhLit(m))
                return m.GetFloat("_Metallic") > 0f || m.GetFloat("_Smoothness") > LisuraMaxLit + 1e-4f
                    || (m.HasProperty("_SpecularHighlights") && m.GetFloat("_SpecularHighlights") > 0.5f)
                    || (m.HasProperty("_EnvironmentReflections") && m.GetFloat("_EnvironmentReflections") < 0.5f)
                    || EmissaoAlta(m, "_EmissionColor");
            return false;
        }

        static bool Corrigir(Material m)
        {
            if (!PrecisaCorrigir(m)) return false;
            Undo.RecordObject(m, "Vidros estáveis");
            if (EhGltf(m))
            {
                float metal = m.GetFloat("metallicFactor");
                if (metal > 0f && m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", Escurecer(m.GetColor("baseColorFactor"), metal));
                m.SetFloat("metallicFactor", 0f);
                m.SetFloat("roughnessFactor", Mathf.Max(m.GetFloat("roughnessFactor"), RugosidadeMinGltf));
                LimitarEmissao(m, "emissiveFactor");
                return true;
            }
            float metalLit = m.GetFloat("_Metallic");
            if (metalLit > 0f && m.HasProperty("_BaseColor"))
            {
                var c = Escurecer(m.GetColor("_BaseColor"), metalLit);
                m.SetColor("_BaseColor", c);
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), LisuraMaxLit));
            if (m.HasProperty("_WorkflowMode")) m.SetFloat("_WorkflowMode", 1f);
            // realce especular do sol: ponto sub-pixel que pisca; o reflexo do céu fica ligado
            if (m.HasProperty("_SpecularHighlights")) { m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            if (m.HasProperty("_EnvironmentReflections")) { m.SetFloat("_EnvironmentReflections", 1f); m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
            LimitarEmissao(m, "_EmissionColor");
            return true;
        }

        static Color Escurecer(Color c, float metal)
        {
            float k = 1f - EscurecerPorMetal * Mathf.Clamp01(metal);
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        static bool EmissaoAlta(Material m, string prop) => m.HasProperty(prop) && m.GetColor(prop).maxColorComponent > EmissaoMax + 1e-4f;

        static void LimitarEmissao(Material m, string prop)
        {
            if (!EmissaoAlta(m, prop)) return;
            var e = m.GetColor(prop); float k = EmissaoMax / e.maxColorComponent;
            m.SetColor(prop, new Color(e.r * k, e.g * k, e.b * k, e.a));
        }

        static string Descrever(Material m, CultureInfo ci)
        {
            if (EhGltf(m))
                return string.Format(ci, "glTF rough {0:0.##} metal {1:0.##} cor {2}", m.GetFloat("roughnessFactor"), m.GetFloat("metallicFactor"),
                    m.HasProperty("baseColorFactor") ? Cor(m.GetColor("baseColorFactor"), ci) : "-");
            if (EhLit(m))
                return string.Format(ci, "Lit liso {0:0.##} metal {1:0.##} realce {2} cor {3}", m.GetFloat("_Smoothness"), m.GetFloat("_Metallic"),
                    m.HasProperty("_SpecularHighlights") ? m.GetFloat("_SpecularHighlights").ToString("0", ci) : "-",
                    m.HasProperty("_BaseColor") ? Cor(m.GetColor("_BaseColor"), ci) : "-");
            return m.shader.name;
        }

        static string Cor(Color c, CultureInfo ci) => string.Format(ci, "({0:0.00},{1:0.00},{2:0.00})", c.r, c.g, c.b);
    }
}

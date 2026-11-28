using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Texturas escolhidas pelo Eduardo (Google Drive, 25/09/2026), uma por pasta
    /// de zip, com as CORES da imagem de identidade visual do mapa (26/09/2026:
    /// casas de reboco pintado amarelo, laranja, vermelho-alaranjado, azul-céu,
    /// turquesa e verde; pedra e calçada bege claro; portas de madeira verde;
    /// grades escuras). As texturas de parede/pedra/calçada/laje foram
    /// neutralizadas (só relevo e sujeira, em cinza claro) e a cor vem do _Cor.
    ///   chão das lajes            → laje
    ///   muros                     → muro (blocos de arrimo, escadarias, cantos)
    ///   muros amarelos / verdes   → muro_amarelo / muro_verde
    ///   muros azuis e branco      → muro_azul_branco (casas azul-claro)
    ///   muro casas azuis          → muro_casa_azul (casas azul-escuro)
    ///   grades e outros metais    → metal_pintado
    ///   telhados                  → telha_ceramica também nos telhados de zinco
    /// </summary>
    public static class TexturasDrive
    {
        // paleta medida na referência (parte iluminada), ajustada para albedo
        const string Amarelo = "f4c236", Laranja = "f29a45", Vermelho = "dc4a2c", Salmao = "ee7a52",
            Azul = "2f8fe8", AzulClaro = "46a9f2", Turquesa = "3cc5b4", Verde = "62b35a",
            Pedra = "e8d4ae", Calcada = "e6dac4", Laje = "e2d3b6",
            PortaVerde = "2f7a52", PortaVerde2 = "3b8a5e", MadeiraCrua = "a0714a",
            GradeEscura = "2c3a33", GradeVerde = "2f5a48";

        static readonly string[] Amarelos = { "fada75", "fec350", "fcb554" };
        static readonly string[] Verdes = { "96d94a" };
        static readonly string[] Turquesas = { "27caaf", "43d4c4" };

        public static JObject Ajustar(string nome, JObject spec)
        {
            if ((string)spec["tipo"] != "triplanar") return spec;
            var set = (string)spec["set"];
            var cor = ((string)spec["cor"] ?? "").TrimStart('#').ToLowerInvariant();
            string novo = null, novaCor = null;
            float? metros = null;

            if (set == "concreto" && cor == "f3e9d6") { novo = "laje"; novaCor = Laje; metros = 3f; }
            // pedra (base, cunhais, molduras, escadas, muros de arrimo): blocos de arenito bege,
            // como na referência (o tijolo do zip "muros" deixava as molduras com cara de tijolo)
            else if (set == "pedra") { novaCor = "ffffff"; }
            // calçadas e praças: placas de concreto claras (referência)
            else if (set == "pedra_calcada") { novo = "laje"; novaCor = Calcada; metros = 2.4f; }
            else if (set == "reboco" && System.Array.IndexOf(Amarelos, cor) >= 0) { novo = "reboco"; novaCor = cor == "fcb554" ? Laranja : Amarelo; metros = 2.5f; }
            else if (set == "reboco" && System.Array.IndexOf(Verdes, cor) >= 0) { novo = "reboco"; novaCor = Verde; metros = 3f; }
            else if (set == "reboco" && System.Array.IndexOf(Turquesas, cor) >= 0) { novo = "reboco"; novaCor = Turquesa; metros = 3f; }
            else if (set == "reboco" && cor == "2fa7f4") { novo = "reboco"; novaCor = AzulClaro; metros = 3f; }
            else if (set == "reboco" && cor == "1f74e9") { novo = "reboco"; novaCor = Azul; metros = 3f; }
            else if (set == "reboco" && (cor == "f14727" || cor == "fc7446")) { novaCor = Vermelho; }
            else if (set == "reboco" && (cor == "f9ac7c" || cor == "f48989")) { novaCor = Salmao; }
            // tijolo aparente não existe na referência: vira reboco laranja
            else if (set == "tijolo") { novo = "reboco"; novaCor = Laranja; metros = 3f; }
            else if (set == "telha_metal") { novo = "telha_ceramica"; novaCor = "ffffff"; metros = 2f; }
            else if (set == "metal_pintado") { metros = 1.5f; novaCor = CorMetal(cor); }
            else if (set == "madeira") { novaCor = CorMadeira(cor); }

            if (novo == null && novaCor == null && metros == null) return spec;
            var s = (JObject)spec.DeepClone();
            if (novo != null) s["set"] = novo;
            if (novaCor != null) s["cor"] = novaCor;
            if (metros.HasValue) { s["tileMeters"] = metros.Value; s["scale"] = 1f; }
            return s;
        }

        /// <summary>Portas e janelas de madeira: verdes como na referência; as creme viram madeira crua.</summary>
        static string CorMadeira(string cor)
        {
            switch (cor)
            {
                case "efe2c6": case "f3ead7": return MadeiraCrua;
                case "2f6fd8": return PortaVerde2;
                case "b8452f": return MadeiraCrua;
                default: return PortaVerde;
            }
        }

        /// <summary>Grades, portões e esquadrias: escuros/verde-escuro; os claros (toldos, caixas) ficam.</summary>
        static string CorMetal(string cor)
        {
            switch (cor)
            {
                case "d5d6d2": case "e9e4da": case "f3ead7": case "8a8f94": return null; // claros e zinco
                case "277a52": case "2f8a5c": case "3a9a6a": return GradeVerde;
                case "2f6fd8": case "3a9de3": return Azul; // caixas d'água e detalhes azuis
                default: return GradeEscura;
            }
        }

        /// <summary>
        /// Reaplica a tabela nos materiais já criados (sem remontar a cena):
        /// lê o manifesto e atualiza textura, cor e escala de cada tri_*.
        /// </summary>
        [MenuItem("Pipa Verse/Aplicar cores da referência nos materiais")]
        public static void AplicarNosMateriais()
        {
            var manifesto = JObject.Parse(File.ReadAllText("Assets/PipaVerse/Mundo/reelo_city.json"));
            var mats = (JObject)manifesto["materiais"];
            int n = 0;
            foreach (var p in mats.Properties())
            {
                var path = $"Assets/PipaVerse/Materiais/{p.Name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                var spec = Ajustar(p.Name, (JObject)p.Value);
                if ((string)spec["tipo"] != "triplanar") continue;
                var set = (string)spec["set"];
                ColorUtility.TryParseHtmlString("#" + ((string)spec["cor"]).TrimStart('#'), out var c);
                mat.SetColor("_Cor", c);
                mat.SetTexture("_MapaCor", Tex($"{set}_cor"));
                mat.SetTexture("_MapaNormal", Tex($"{set}_normal"));
                mat.SetTexture("_MapaRugosidade", Tex($"{set}_rugosidade"));
                mat.SetFloat("_Metros", (float)spec["tileMeters"] * (float)spec["scale"]);
                EditorUtility.SetDirty(mat);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Cores da referência aplicadas em {n} materiais");
        }

        static Texture2D Tex(string nome)
        {
            foreach (var ext in new[] { "jpg", "png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/PipaVerse/Texturas/{nome}.{ext}");
                if (t != null) return t;
            }
            return null;
        }
    }
}

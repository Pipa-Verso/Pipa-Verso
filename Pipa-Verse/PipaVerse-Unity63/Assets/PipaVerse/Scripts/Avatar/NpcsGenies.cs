#if GENIES_SDK
using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
#if GENIES_PACOTE
using Genies.Sdk;
#endif
using UnityEngine;

namespace PipaVerse.Avatares
{
#if !GENIES_PACOTE
    // 13/10/2026: sem o pacote Genies, as fichas de geração continuam com os mesmos nomes de gênero/corpo
    public enum GenderType { Male, Female, Androgynous }
    public enum BodySize { Skinny, Medium, Heavy }
#endif

    /// <summary>
    /// Moradores com avatar Genies (26/09/2026: o Eduardo trocou os modelos do
    /// Meshy, com textura estourada, pelos da Genies; só o Digo continua igual).
    ///
    /// Cada morador segue a imagem de referência dele (pasta Npcs/&lt;ref&gt;/Frente.jpg,
    /// enviadas pelo Eduardo em 26/09/2026): corpo, tom de pele, cabelo e cor
    /// de cabelo, barba, e cada peça de roupa pintada na cor da imagem. O que o
    /// catálogo padrão da Genies não tem (tiara, corrente, bolsa transversal,
    /// pulseira, relógio) é feito por <see cref="AderecosNpc"/>.
    ///
    /// Arquivos em Resources/GeniesNpcs: &lt;slug&gt;.json é a definição Genies
    /// (corpo, pele, cabelo, roupas); &lt;slug&gt;_visual.json guarda as cores das
    /// roupas, os adereços e a escala, aplicados no jogo depois de carregar.
    /// </summary>
    public class NpcsGenies : MonoBehaviour
    {
        /// <summary>Visual de um morador, montado a partir da imagem de referência.</summary>
        [Serializable]
        public class Spec
        {
            public string nome;          // nome do morador na cena
            public string referencia;    // pasta em Npcs/ com a imagem
            public GenderType genero;
            public BodySize corpo;
            public string pele;          // #hex tirado da imagem
            public int cabelo = -1;      // índice na lista de cabelos padrão (folha icones_cabelo.png)
            public string corCabelo;     // #hex
            public string barba;         // nome no catálogo de pelos faciais
            public string corBarba;      // #hex (vazio = cor do cabelo)
            public string[] roupas;      // nomes exatos do catálogo padrão
            public string[] tintas;      // "chave=#hex" ou "chave=#hex!" (! mantém partes brancas: sola, cadarço)
            public string[] aderecos;    // "tiara:#hex", "corrente:#hex", "bolsa:#hex", "pulseira:#hex", "relogio:#hex"
            public string[] corpoAjuste; // "Body_ShoulderBroadness=0.5"
            public float altura;         // metros, pela imagem (criança ~1,38; adulto ~1,75)
            public float escala = 1f;    // ajuste fino sobre a altura
        }

        /// <summary>Parte que vai para &lt;slug&gt;_visual.json (aplicada no jogo).</summary>
        [Serializable]
        public class Visual
        {
            public string[] tintas;
            public string[] aderecos;
            public float altura;
            public float escala = 1f;
        }

        // cabelos (índice da folha de ícones): 16 raspado, 18 cachos curtos, 25 duas tranças,
        // 27 cacheado curto, 28 raspado com degradê, 35 ondulado cheio, 41 penteado para trás,
        // 45 bagunçado, 56 crespo curto, 63 ondulado médio, 72 coque cacheado alto, 73 curto texturizado, 76 cachos
        // peças escolhidas pela folha de ícones do catálogo (icones_roupas_*.png), comparando com cada imagem;
        // "white button down" é a camisa aberta sobre camiseta: "!#cor2" pinta a camiseta de baixo
        // 05/10/2026: refeito a partir do modelo Meshy que cada morador usa HOJE na cena
        // (reelo_city.json -> model). Peças do catálogo padrão (tools/artforge/catalogo),
        // pintadas na cor da foto Npcs/<referencia>/Frente.jpg.
        public static readonly Spec[] Specs =
        {
            new Spec { nome = "Pedestre apressado", altura = 1.72f, referencia = "Rapaz", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#E8955A", cabelo = 63, corCabelo = "#5A3522",
                roupas = new[] { "white button down", "dark blue jeans", "black canvas sneakers" },
                tintas = new[] { "top=#DDA52E!#F2E9DA@lona", "baixo=#25365A@jeans", "pe=#2E5A40!" },
                aderecos = new[] { "relogio:#2B211A" } },

            new Spec { nome = "Seu Zé (idoso)", altura = 1.64f, referencia = "Seu Zé", genero = GenderType.Male, corpo = BodySize.Medium,
                pele = "#C9864E", cabelo = 79, corCabelo = "#C8C8C8", barba = "frosty beard", corBarba = "#BDBDBD",
                roupas = new[] { "navy knit sweater", "brown dress pants", "black canvas sneakers" },
                tintas = new[] { "top=#6E1F3A@trico", "baixo=#1F5A6A", "pe=#6B3F25@couro" },
                corpoAjuste = new[] { "Body_BellyFullness=0.4" } },

            new Spec { nome = "Jovem descolado", altura = 1.50f, referencia = "Menino 6", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#E8875A", cabelo = 28, corCabelo = "#141010",
                roupas = new[] { "white crew tee", "chill shorts", "chill slides", "Black Mesh Cap", "vibe shades" },
                tintas = new[] { "top=#232B45", "baixo=#262628", "pe=#1E1E1E", "cabeca=#151515" } },

            new Spec { nome = "Vendedor da loja de pipas", altura = 1.78f, referencia = "Seu Carlos", genero = GenderType.Male, corpo = BodySize.Medium,
                pele = "#B9713F", cabelo = 18, corCabelo = "#141010", barba = "light scruff", corBarba = "#141010",
                roupas = new[] { "white button down", "urban cargo pants", "fresh kicks" },
                tintas = new[] { "top=#1C44C8!#F2E2C6@lona", "baixo=#55552F@sarja", "pe=#E2B436!" },
                corpoAjuste = new[] { "Body_ShoulderBroadness=0.4", "Body_ArmsThickness=0.3" } },

            new Spec { nome = "Vendedora da loja de roupas", altura = 1.65f, referencia = "Dona da venda", genero = GenderType.Female, corpo = BodySize.Medium,
                pele = "#E8A57A", cabelo = 29, corCabelo = "#4A3022",
                roupas = new[] { "light gray polo", "blue flare jeans", "black canvas sneakers", "sparkle studs" },
                tintas = new[] { "top=#2C4A33", "baixo=#9DB4D2@jeans", "pe=#6E1E2C!" } },

            new Spec { nome = "Dono da oficina (ao telefone)", altura = 1.80f, referencia = "Mecanico", genero = GenderType.Male, corpo = BodySize.Heavy,
                pele = "#B9713F", cabelo = 18, corCabelo = "#1A1210",
                roupas = new[] { "light gray polo", "urban cargo pants", "Black Hiking Boots" },
                tintas = new[] { "top=#262E48@lona", "baixo=#262E48@lona" },
                corpoAjuste = new[] { "Body_ShoulderBroadness=0.6", "Body_ArmsThickness=0.6", "Body_BellyFullness=0.5", "Body_NeckThickness=0.5" } },

            new Spec { nome = "Adolescente no topo da escadaria", altura = 1.42f, referencia = "Menino 4", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#F0A570", cabelo = 63, corCabelo = "#3A2618",
                roupas = new[] { "chill hoodie", "white cargo shorts", "white red high-tops" },
                tintas = new[] { "top=#1E50D0@moletom", "baixo=#C9AC82@sarja", "pe=#EE7A2E!" } },

            new Spec { nome = "Moradora alegre", altura = 1.63f, referencia = "Dona Lucia", genero = GenderType.Female, corpo = BodySize.Medium,
                pele = "#C97A45", cabelo = 72, corCabelo = "#2B1B14",
                roupas = new[] { "white crew tee", "dark blue jeans", "white stripe sneakers", "chic rings" },
                tintas = new[] { "top=#F0B030", "baixo=#16687A@sarja", "pe=#DA4A42!" },
                aderecos = new[] { "tiara:#1E9AA8" },
                corpoAjuste = new[] { "Body_HipsThickness=0.4" } },

            new Spec { nome = "Criança na amarelinha 1", altura = 1.38f, referencia = "Menino 1", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#C97E48", cabelo = 76, corCabelo = "#151112",
                roupas = new[] { "white crew tee", "white cargo shorts", "white blue high-tops" },
                tintas = new[] { "top=#FB7A22", "baixo=#7FA2CC@jeans", "pe=#2F9AA8!" },
                aderecos = new[] { "pulseira:#293D77" } },

            new Spec { nome = "Criança na amarelinha 2", altura = 1.36f, referencia = "Menina 1", genero = GenderType.Female, corpo = BodySize.Skinny,
                pele = "#C47A45", cabelo = 25, corCabelo = "#3A2418",
                roupas = new[] { "white crew tee", "white cargo shorts", "white red high-tops" },
                tintas = new[] { "top=#FAD02E@moletom", "baixo=#7A3A80@sarja", "pe=#E86A5A!" } },

            new Spec { nome = "Adolescente do campinho", altura = 1.46f, referencia = "Menino 2", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#D88A50", cabelo = 27, corCabelo = "#1E1512",
                roupas = new[] { "white crew tee", "white cargo shorts", "white red high-tops" },
                tintas = new[] { "top=#18B2A2", "baixo=#B23A2C@sarja", "pe=#C83A30!" },
                aderecos = new[] { "pulseira:#293D77" } },

            new Spec { nome = "Passeante da praça", altura = 1.64f, referencia = "Tia Marcia", genero = GenderType.Female, corpo = BodySize.Medium,
                pele = "#F0B48A", cabelo = 88, corCabelo = "#2E2018",
                roupas = new[] { "white crew tee", "black dress pants", "black canvas sneakers" },
                tintas = new[] { "top=#B8A6E2", "baixo=#2A2A2C@sarja", "pe=#222222!" } },

            new Spec { nome = "Malandro da praça", altura = 1.80f, referencia = "Malandro da vila", genero = GenderType.Male, corpo = BodySize.Medium,
                pele = "#A8653A", cabelo = 16, corCabelo = "#141010", barba = "chin scruff", corBarba = "#141010",
                roupas = new[] { "white crew tee", "vibe shorts", "black white high-tops", "Black Mesh Cap", "vibe shades" },
                tintas = new[] { "top=#1E1E1E", "pe=#1F7A78!", "cabeca=#167070" },
                aderecos = new[] { "bolsa:#1E1E1E" },
                corpoAjuste = new[] { "Body_ShoulderBroadness=0.7", "Body_ArmsThickness=0.7", "Body_ChestBustline=0.5", "Body_WaistThickness=-0.3" } },

            new Spec { nome = "Gari varrendo", altura = 1.72f, referencia = "Noiado", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#D9A07A", cabelo = 45, corCabelo = "#2E2420", barba = "light scruff", corBarba = "#3A2E28",
                roupas = new[] { "chill hoodie", "white cargo shorts", "chill slides" },
                tintas = new[] { "top=#6E2A36@moletom", "baixo=#4A4846@sarja", "pe=#2A2A2A" } },

            new Spec { nome = "Rapaz bebendo refrigerante", altura = 1.42f, referencia = "Menino 5", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#F0A06A", cabelo = 28, corCabelo = "#141010",
                roupas = new[] { "white crew tee", "blue denim shorts", "chill slides" },
                tintas = new[] { "top=#D0222A", "baixo=#3D5C94@jeans", "pe=#25335C" } },

            new Spec { nome = "Morador sentado", altura = 1.40f, referencia = "Menino 3", genero = GenderType.Male, corpo = BodySize.Skinny,
                pele = "#F0A570", cabelo = 63, corCabelo = "#3A2618",
                roupas = new[] { "chill hoodie", "white cargo shorts", "white red high-tops" },
                tintas = new[] { "top=#1E50D0@moletom", "baixo=#C9AC82@sarja", "pe=#EE7A2E!" } },

            new Spec { nome = "Moça no mirante", altura = 1.48f, referencia = "Menina 3", genero = GenderType.Female, corpo = BodySize.Skinny,
                pele = "#C98050", cabelo = 30, corCabelo = "#3A2418",
                roupas = new[] { "chill hoodie", "urban cargo pants", "white blue high-tops" },
                tintas = new[] { "top=#6A2C70@moletom", "baixo=#3A3A3C@sarja", "pe=#9C88CC!" },
                aderecos = new[] { "tiara:#6A3A8A" } },

            new Spec { nome = "Empinadora Menina 2", altura = 1.34f, referencia = "Menina 2", genero = GenderType.Female, corpo = BodySize.Skinny,
                pele = "#C47A45", cabelo = 25, corCabelo = "#2A1A12",
                roupas = new[] { "white crew tee", "white cargo shorts", "white blue high-tops" },
                tintas = new[] { "top=#20C0D0", "baixo=#F07A5A@sarja", "pe=#9C88CC!" } },
        };

        // ------------------------------------------------------------ moradores extras
        /// <summary>Quantos moradores extras PovoarCidade espalha pela cidade.</summary>
        public const int QtdExtras = 136;   // 10/11 noite: +40 no miolo do Centro (PovoarCidade.CENTRO_NUCLEO);   // 36 de 05/10 + 40 de 09/10 + 20 de 10/11 no Centro (Eduardo: "no centro é o lugar onde mais deveria ter NPCs")

        /// <summary>Nome (e slug) do morador extra i, igual ao do GameObject criado em PovoarCidade.</summary>
        public static string NomeExtra(int i) => $"Morador da cidade {i + 1:00}";

        static Spec[] extras;
        /// <summary>
        /// 05/10/2026: gente variada para a cidade inteira (o Eduardo pediu mais NPCs pelo mapa).
        /// Sorteio fixo (semente 2026) sobre listas curadas do catálogo padrão: gênero,
        /// idade (criança/adulto/idoso), corpo, pele, cabelo e roupas pintadas.
        /// </summary>
        public static Spec[] Extras
        {
            get
            {
                if (extras != null) return extras;
                var r = new System.Random(2026);
                T Um<T>(T[] l) => l[r.Next(l.Length)];
                string[] peles = { "#F1C27D", "#E0AC69", "#C68642", "#8D5524", "#D9A07A", "#B9713F", "#A8653A", "#6B4226", "#F0B48A", "#C97E48" };
                string[] cabCor = { "#141010", "#2B1B14", "#3A2418", "#5A3522", "#7A5A3A" };
                int[] cabM = { 16, 18, 27, 28, 41, 45, 56, 63, 73, 76 };
                int[] cabF = { 9, 13, 25, 29, 30, 32, 64, 72, 88 };
                string[] topM = { "white crew tee", "white button down", "light gray polo", "white buttoned polo", "chill hoodie", "olive plaid shirt", "beige buttoned polo", "black pullover hoodie", "navy knit sweater" };
                string[] topF = { "white crew tee", "light gray polo", "chill hoodie", "white knit sweater", "green tie top", "lilac crop top" };
                string[] baixoM = { "dark blue jeans", "urban cargo pants", "chill joggers", "brown dress pants", "black dress pants", "white cargo shorts", "chill shorts", "blue denim shorts", "vibe shorts" };
                string[] baixoF = { "blue flare jeans", "dark blue jeans", "chic flare pants", "chill joggers", "blue denim shorts", "denim mini skirt", "chill skirt", "white cargo shorts" };
                string[] baixoKid = { "white cargo shorts", "chill shorts", "blue denim shorts", "chill joggers" };
                string[] pes = { "black canvas sneakers", "white red high-tops", "white blue high-tops", "white stripe sneakers", "fresh kicks", "chill slides", "vibe kicks", "black white high-tops" };
                string[] corTop = { "#D0222A", "#1E50D0", "#18B2A2", "#F0B030", "#2C4A33", "#6A2C70", "#F2F2EE", "#232B45", "#E86A2A", "#8A2A3A", "#7FA2CC", "#3A3A3C", "#E8C8D8" };
                string[] corBaixo = { "#25365A@jeans", "#3D5C94@jeans", "#55552F@sarja", "#2A2A2C@sarja", "#C9AC82@sarja", "#4A4846@sarja", "#7A3A80@sarja", "#1F5A6A" };
                string[] corPe = { "#222222!", "#C83A30!", "#2F9AA8!", "#E2B436!", "#F2F2F2!", "#2E5A40!" };
                var l = new Spec[QtdExtras];
                for (int i = 0; i < QtdExtras; i++)
                {
                    double faixa = r.NextDouble();                     // 0..0,3 criança, 0,3..0,85 adulto, 0,85.. idoso
                    bool crianca = faixa < 0.3, idoso = faixa > 0.85;
                    bool mulher = r.NextDouble() < 0.5;
                    var s = new Spec
                    {
                        nome = NomeExtra(i),
                        referencia = "",
                        genero = mulher ? GenderType.Female : GenderType.Male,
                        corpo = crianca ? BodySize.Skinny : Um(new[] { BodySize.Skinny, BodySize.Medium, BodySize.Medium, BodySize.Heavy }),
                        pele = Um(peles),
                        cabelo = mulher ? Um(cabF) : Um(cabM),
                        corCabelo = idoso ? "#BDBDBD" : Um(cabCor),
                        altura = crianca ? 1.30f + (float)r.NextDouble() * 0.18f
                               : mulher ? 1.56f + (float)r.NextDouble() * 0.14f
                               : 1.66f + (float)r.NextDouble() * 0.18f,
                    };
                    if (!mulher && !crianca && r.NextDouble() < 0.35) { s.barba = Um(new[] { "light scruff", "chin scruff" }); s.corBarba = idoso ? "#BDBDBD" : s.corCabelo; }
                    if (idoso && !mulher) { s.barba = "frosty beard"; s.corBarba = "#BDBDBD"; }
                    var top = mulher ? Um(topF) : Um(topM);
                    var baixo = crianca ? Um(baixoKid) : mulher ? Um(baixoF) : Um(baixoM);
                    if (idoso) baixo = mulher ? "chic flare pants" : Um(new[] { "brown dress pants", "black dress pants" });
                    var pe = idoso ? "black canvas sneakers" : Um(pes);
                    s.roupas = new[] { top, baixo, pe };
                    var tecTop = top.Contains("hoodie") ? "@moletom" : top.Contains("sweater") ? "@trico" : "";
                    var t1 = Um(corTop);
                    s.tintas = top == "white button down" || top == "olive plaid shirt"
                        ? new[] { $"top={t1}!#F2E9DA@lona", "baixo=" + Um(corBaixo), "pe=" + Um(corPe) }
                        : new[] { "top=" + t1 + tecTop, "baixo=" + Um(corBaixo), "pe=" + Um(corPe) };
                    l[i] = s;
                }
                return extras = l;
            }
        }

        /// <summary>Moradores fixos + extras (o que Gerar produz).</summary>
        public static Spec[] TodasSpecs
        {
            get { var t = new Spec[Specs.Length + Extras.Length]; Specs.CopyTo(t, 0); Extras.CopyTo(t, Specs.Length); return t; }
        }

        public static string Slug(string nome)
        {
            var n = nome.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var ch in n)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            }
            return sb.ToString().Trim('_');
        }

        public static Color Cor(string hex, Color padrao)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.Trim().TrimEnd('!'), out var c)) return c;
            return padrao;
        }

        // ------------------------------------------------------------ geração (editor, em Play)
        public static string RelatoGeracao = "";
        /// <summary>Gerar refaz também as fichas que já estão boas.</summary>
        public static bool RefazerTudo;
        /// <summary>Gerar mantém os avatares na fila (para fotos); senão libera cada um ao salvar.</summary>
        public static bool ManterFila;

        /// <summary>Ficha com corpo base e pelo menos 3 peças/cabelo (a quebrada só tem o olho).</summary>
        public static bool FichaBoa(string def) =>
            !string.IsNullOrEmpty(def) && def.Contains("AvatarBase/") && System.Text.RegularExpressions.Regex.Matches(def, "WardrobeGear/").Count >= 3;

        /// <summary>Corpo base que o CDN serve + olhos (sem roupa nem cabelo).</summary>
        const string Semente = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";

#if GENIES_PACOTE
        /// <summary>Cor de cabelo sob medida: segue o degradê da cor padrão mais próxima, com a cor da imagem.</summary>
        static Color[] Degrade(List<IAvatarColor> padrao, Color alvo)
        {
            Color[] melhor = null; float dist = float.MaxValue;
            foreach (var c in padrao)
            {
                var h = c is HairColor hc ? hc.Hexes : null;
                if (h == null || h.Length == 0) continue;
                float d = Mathf.Abs(h[0].r - alvo.r) + Mathf.Abs(h[0].g - alvo.g) + Mathf.Abs(h[0].b - alvo.b);
                if (d < dist) { dist = d; melhor = h; }
            }
            var r = new Color[4];
            for (int i = 0; i < 4; i++)
            {
                if (melhor == null || i >= melhor.Length) { r[i] = alvo; continue; }
                var b = melhor[0];
                float Canal(float v, float v0, float a) => Mathf.Clamp01(v0 > 0.02f ? a * v / v0 : a + (v - v0));
                r[i] = new Color(Canal(melhor[i].r, b.r, alvo.r), Canal(melhor[i].g, b.g, alvo.g), Canal(melhor[i].b, b.b, alvo.b), 1f);
            }
            return r;
        }

        /// <summary>Monta os visuais de todos os moradores e salva as definições (rodar no Editor, em Play).</summary>
        public static async UniTaskVoid Gerar(Vector3 fila)
        {
            RelatoGeracao = "";
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                var coresCabelo = await AvatarSdk.GetDefaultColorsAsync(ColorType.Hair);
                var cabelos = await AvatarSdk.GetDefaultHairAssets(HairType.Hair);
                var barbas = await AvatarSdk.GetDefaultHairAssets(HairType.FacialHair);
                IAvatarColor olhoCastanho = null;
                float melhorOlho = float.MaxValue;
                var alvoOlho = new Color(0.23f, 0.14f, 0.09f);
                foreach (var c in await AvatarSdk.GetDefaultColorsAsync(ColorType.Eyes))
                {
                    var h = c.Hexes;
                    if (h == null || h.Length == 0) continue;
                    float d = Mathf.Abs(h[0].r - alvoOlho.r) + Mathf.Abs(h[0].g - alvoOlho.g) + Mathf.Abs(h[0].b - alvoOlho.b);
                    if (d < melhorOlho) { melhorOlho = d; olhoCastanho = c; }
                }
                RelatoGeracao += "olhos: " + (olhoCastanho != null ? "#" + ColorUtility.ToHtmlStringRGB(olhoCastanho.Hexes[0]) : "nenhum") + "\n";
                var roupas = new Dictionary<string, WearableAssetInfo>(StringComparer.OrdinalIgnoreCase);
                foreach (WearablesCategory cat in Enum.GetValues(typeof(WearablesCategory)))
                {
                    if (cat == WearablesCategory.All) continue;
                    foreach (var w in await AvatarSdk.GetDefaultWearablesByCategoryAsync(cat))
                        if (!string.IsNullOrEmpty(w.Name) && !roupas.ContainsKey(w.Name)) roupas[w.Name] = w;
                }
#if UNITY_EDITOR
                var pasta = System.IO.Path.Combine(Application.dataPath, "PipaVerse/Resources/GeniesNpcs");
                System.IO.Directory.CreateDirectory(pasta);
#endif
                var todas = TodasSpecs;
                for (int i = 0; i < todas.Length; i++)
                {
                    var s = todas[i];
#if UNITY_EDITOR
                    // ficha boa já existe (corpo + roupas): não refaz (05/10: 54 avatares de uma vez esgotavam a memória)
                    var arqExistente = System.IO.Path.Combine(pasta, Slug(s.nome) + ".json");
                    if (!RefazerTudo && System.IO.File.Exists(arqExistente) && FichaBoa(System.IO.File.ReadAllText(arqExistente)))
                    { RelatoGeracao += s.nome + ": ja existe\n"; continue; }
#endif
                    ManagedAvatar av = null;
                    for (int tentativa = 0; tentativa < 3 && av == null; tentativa++)
                    {
                        if (tentativa > 0) await UniTask.Delay(3000);
                        try { av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = Semente, AvatarName = "Npc_" + Slug(s.nome), TargetLods = new[] { AvatarLods.Low } }); }
                        catch (Exception e) { RelatoGeracao += s.nome + ": tentativa " + (tentativa + 1) + " " + e.Message + "\n"; }
                    }
                    // 05/10/2026: o avatar padrão da Genies passou a usar o corpo base
                    // recmdZ4C4enmt630, que o CDN não serve (fica só o olho). Parte de
                    // uma semente com o corpo base que funciona (carga acima).
                    if (av == null) { RelatoGeracao += s.nome + ": falhou\n"; continue; }
                    await AvatarSdk.SetAvatarBodyTypeAsync(av, s.genero, s.corpo);
                    await AvatarSdk.SetSkinColorAsync(av, Cor(s.pele, new Color(0.7f, 0.47f, 0.32f)));
                    var faltou = "";
                    // a lista padrão já vem com roupa: tira tudo o que não é da imagem
                    foreach (var w in roupas.Values) { try { await AvatarSdk.UnEquipWearableAsync(av, w); } catch { } }
                    if (s.cabelo >= 0 && s.cabelo < cabelos.Count) await AvatarSdk.EquipHairAsync(av, cabelos[s.cabelo]);
                    var cc = Cor(s.corCabelo, Color.black);
                    var dg = Degrade(coresCabelo, cc);
                    await AvatarSdk.SetColorAsync(av, AvatarSdk.CreateHairColor(dg[0], dg[1], dg[2], dg[3]));
                    await AvatarSdk.SetColorAsync(av, AvatarSdk.CreateEyeBrowsColor(cc, cc * 0.85f));
                    if (!string.IsNullOrEmpty(s.barba))
                    {
                        var b = barbas.Find(x => string.Equals(x.Name, s.barba, StringComparison.OrdinalIgnoreCase));
                        if (b != null) await AvatarSdk.EquipHairAsync(av, b); else faltou += " barba:" + s.barba;
                        var cb = Cor(s.corBarba, cc);
                        var db = Degrade(coresCabelo, cb);
                        await AvatarSdk.SetColorAsync(av, AvatarSdk.CreateFacialHairColor(db[0], db[1], db[2], db[3]));
                    }
                    else await AvatarSdk.UnEquipHairAsync(av, HairType.FacialHair);
                    // olhos: a Genies só tem cores prontas; a castanha mais escura (o padrão é ciano)
                    if (olhoCastanho != null) await AvatarSdk.SetColorAsync(av, olhoCastanho);
                    foreach (var r in s.roupas)
                    {
                        if (roupas.TryGetValue(r, out var w)) await AvatarSdk.EquipWearableAsync(av, w);
                        else faltou += " " + r;
                    }
                    if (s.corpoAjuste != null && s.corpoAjuste.Length > 0)
                    {
                        var st = new Dictionary<AvatarFeatureStat, float>();
                        foreach (var a in s.corpoAjuste)
                        {
                            var p = a.Split('=');
                            if (p.Length == 2 && Enum.TryParse(p[0].Trim(), out AvatarFeatureStat k) && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) st[k] = v;
                            else faltou += " ajuste:" + a;
                        }
                        await AvatarSdk.ModifyAvatarFeatureStatsAsync(av, st);
                    }
                    var def = av.GetDefinition();
                    if (!FichaBoa(def)) { RelatoGeracao += s.nome + $": ficha incompleta ({def.Length} chars), nao gravada\n"; av.Dispose(); continue; }
#if UNITY_EDITOR
                    System.IO.File.WriteAllText(System.IO.Path.Combine(pasta, Slug(s.nome) + ".json"), def);
                    var vis = new Visual { tintas = s.tintas ?? new string[0], aderecos = s.aderecos ?? new string[0], altura = s.altura, escala = s.escala };
                    System.IO.File.WriteAllText(System.IO.Path.Combine(pasta, Slug(s.nome) + "_visual.json"), JsonUtility.ToJson(vis, true));
#endif
                    // fila para foto de conferência, já com as cores e adereços do jogo
                    av.Root.transform.position = fila + new Vector3(i * 1.1f, 0f, 0f);
                    av.Root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    AplicarVisual(av.Root.transform, av.Animator, new Visual { tintas = s.tintas, aderecos = s.aderecos, escala = s.escala });
                    // texturas das roupas: dizem qual chave de tinta pega cada peça
                    var tex = "";
                    foreach (var smr in av.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        foreach (var m in smr.sharedMaterials)
                            if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) tex += " " + TingirRoupas.Categoria(m.GetTexture("_BaseMap").name);
                    RelatoGeracao += $"{s.nome}: ok ({def.Length} chars) peças:{tex}{(faltou.Length > 0 ? " FALTOU:" + faltou : "")}\n";
                    if (!ManterFila) av.Dispose();
                }
                RelatoGeracao += "FIM\n";
            }
            catch (Exception e)
            {
                RelatoGeracao += "EXCEÇÃO: " + e.Message + "\n" + e.StackTrace + "\n";
            }
        }

#endif

        /// <summary>Cores das roupas e adereços sobre um avatar Genies já montado.</summary>
        public static void AplicarVisual(Transform raiz, Animator anim, Visual v)
        {
            if (raiz == null || v == null) return;
            raiz.gameObject.Garantir<ExpressaoFacial>(); // rosto vivo também na fila de conferência
            if (v.tintas != null && v.tintas.Length > 0)
                raiz.gameObject.Garantir<TingirRoupas>().Configurar(v.tintas);
            if (v.aderecos != null && v.aderecos.Length > 0)
                raiz.gameObject.Garantir<AderecosNpc>().Configurar(anim, v.aderecos);
        }

        // ------------------------------------------------------------ uso no jogo
        /// <summary>
        /// 05/10/2026: religado a pedido do Eduardo ("use as roupas do genies por enquanto"):
        /// todos os moradores (menos o Digo) com avatar Genies, peças do catálogo mais
        /// parecidas com as do Meshy. O modelo Meshy continua invisível como motor das
        /// animações (EspelhoHumanoide).
        /// </summary>
        public static bool Ativo = true;

        [Tooltip("Quantos avatares carregam ao mesmo tempo")]
        public int simultaneos = 2;

        /// <summary>O morador tem visual Genies próprio (então dispensa os adereços do modelo antigo).</summary>
        public static bool TemVisual(string nomeMorador) => Ativo && Resources.Load<TextAsset>("GeniesNpcs/" + Slug(nomeMorador)) != null;

        void OnEnable() { inst = this; PipaVerse.Jogador.AoTeleportar += AoTeleportar; }
        void OnDisable() { PipaVerse.Jogador.AoTeleportar -= AoTeleportar; if (inst == this) inst = null; }
        void AoTeleportar(Vector3 de, Vector3 para) => Preparar(para, RAIO_DESTINO_M);

        void Start()
        {
            if (PipaVerse.Mundo.OrcamentoVideo.AndroidLeve) simultaneos = 1;
            // 06/11/2026 (agente VV): A/B — com -sem-desmontar ninguém é desmontado (como antes)
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sem-desmontar") >= 0) Desmontar = false;
            RemoverMeshyDeTodos();
            if (Ativo) StartCoroutine(Carregar());
        }

        /// <summary>Fila inicial de moradores: total (−1 = ainda montando a fila) e quantos já terminaram (deu certo ou não).</summary>
        public static int Total = -1, Prontos;

        int rodando;

        static Visual LerVisual(string slug)
        {
            var tv = Resources.Load<TextAsset>("GeniesNpcs/" + slug + "_visual");
            if (tv == null) return null;
            try { return JsonUtility.FromJson<Visual>(tv.text); }
            catch (Exception e) { Debug.LogWarning("Genies NPC visual " + slug + ": " + e.Message); return null; }
        }

        /// <summary>Fichas boas de reserva para morador sem ficha própria (nunca mais o modelo Meshy no lugar).</summary>
        static List<string> reservas;
        static string FichaReserva(string nome)
        {
            if (reservas == null)
            {
                reservas = new List<string>();
                for (int i = 1; i <= 40; i++)
                {
                    var t = Resources.Load<TextAsset>($"GeniesNpcs/morador_da_cidade_{i:00}");
                    if (t != null && FichaBoa(t.text)) reservas.Add($"morador_da_cidade_{i:00}");
                }
            }
            if (reservas.Count == 0) return null;
            int h = 0; foreach (var c in nome) h = h * 31 + c;
            return reservas[(h & 0x7fffffff) % reservas.Count];
        }

        /// <summary>
        /// Tira o corpo do modelo antigo (Meshy) do personagem. 15/10/2026 (Eduardo: "os avatares do meshy estão carregando por baixo
        /// dos avatares que copiamos do genies, precisamos tirar os avatares do meshy, eles não vão mais existir no nosso jogo"):
        /// só esconder não bastava — ControleMorador.Soltar (POP-12) religava todos os renderizadores do morador e o corpo Meshy
        /// voltava por baixo do Genies. Agora as malhas do Meshy são DESTRUÍDAS (ninguém consegue religar); ossos e Animator ficam
        /// (Personagem, NavMesh, reações e varredor usam a posição deles). A altura do modelo é medida antes e guardada para a
        /// escala do Genies. O Digo não passa por aqui.
        /// </summary>
        public static void RemoverMeshy(GameObject go)
        {
            if (go == null || go.name.StartsWith("Digo")) return;
            var p = go.GetComponent<Personagem>();
            var modelo = p != null && p.Animator != null ? p.Animator.transform : null;
            if (modelo == null) return;
            var av = go.GetComponent<AvatarJogador>();
            var genies = av != null ? av.Raiz : null;
            var rs = modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (!alturaMeshy.ContainsKey(go))
            {
                float h = 0f;
                foreach (var r in rs)
                    if (r.sharedMesh != null && (genies == null || !r.transform.IsChildOf(genies))) h = Mathf.Max(h, r.bounds.max.y - go.transform.position.y);
                alturaMeshy[go] = h;
            }
            foreach (var r in rs)
            {
                if (r == null || (genies != null && r.transform.IsChildOf(genies))) continue;
                DestroyImmediate(r);   // imediato: PovoarCidade clona moradores no mesmo quadro e não pode copiar o corpo antigo
            }
        }

        static readonly Dictionary<GameObject, float> alturaMeshy = new Dictionary<GameObject, float>();

        /// <summary>Altura (m acima dos pés) que o modelo Meshy tinha antes de ser removido; 0 se nunca foi medida.</summary>
        static float AlturaMeshy(GameObject go) => go != null && alturaMeshy.TryGetValue(go, out var h) ? h : 0f;

        /// <summary>Todos os moradores da cena (menos o Digo) perdem o corpo Meshy logo no começo (cães também usam Personagem: ficam fora).</summary>
        static void RemoverMeshyDeTodos()
        {
            foreach (var m in FindObjectsByType<Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m.GetComponent<Jogador>() == null) RemoverMeshy(m.gameObject);
        }

        IEnumerator Carregar()
        {
            yield return new WaitForSeconds(1f);
            var fila = new List<(Morador m, string def, Visual vis)>();
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                var slug = Slug(m.name);
                var ta = Resources.Load<TextAsset>("GeniesNpcs/" + slug);
                if (ta == null || !FichaBoa(ta.text))
                {
                    // sem ficha boa: uma ficha Genies de reserva (08/10/2026: nada de Meshy)
                    var r = FichaReserva(m.name); if (r == null) continue;
                    ta = Resources.Load<TextAsset>("GeniesNpcs/" + r); slug = r;
                }
                RemoverMeshy(m.gameObject);
                fila.Add((m, ta.text, LerVisual(slug)));
            }
            Resources.UnloadUnusedAssets();   // malhas e texturas dos corpos Meshy removidos saem da memória
            // 12/10/2026 (desempenho; Eduardo: "carregar conforme vamos aos lugares, como os jogos de 2010 a 2018"): só monta quem
            // está a até RAIO m do jogador, do mais perto para o mais longe; o resto espera ele chegar perto. A tela de carregamento
            // espera só os de perto (Total/Prontos contam o raio inicial).
            // 06/11/2026 (agente VV): o crash nativo delete_AvatarController era do SDK Genies, que não é mais usado (o avatar é o
            // nosso, AvatarProprio): quem fica longe é desmontado (DesmontarLonge) e volta para a fila com a MESMA ficha.
            foreach (var f in fila) if (f.m != null) fichaDe[f.m] = (f.def, f.vis);
            pendentes = fila;
            while (true)
            {
                var olho = Referencia();
                int perto = 0, prontosPerto = 0;
                float RAIO = Raio;   // 06/11 (RR): perfil mínimo monta só até 70 m
                foreach (var m in montados) if (m != null && (m.transform.position - olho).sqrMagnitude < RAIO * RAIO) { perto++; prontosPerto++; }
                // 07/12/2026 (npcs_passos2): a fila escolhe pela Prioridade (na tela/à frente e no caminho do jogador primeiro; na tela até
                // RAIO + HISTERESE_M), não mais só o mais perto (que podia estar atrás da câmera). Total/Prontos contam o raio como antes.
                MedirReferencia(); var camFila = Camera.main;
                int melhor = -1; float pMelhor = float.MaxValue;
                for (int i = 0; i < pendentes.Count; i++)
                {
                    var m = pendentes[i].m; if (m == null) continue;
                    float d2 = (m.transform.position - olho).sqrMagnitude;
                    if (d2 < RAIO * RAIO) perto++;
                    float pr = PrioridadeFila(m.gameObject, m.transform.position, olho, camFila, RAIO);
                    if (pr < pMelhor) { pMelhor = pr; melhor = i; }
                }
                foreach (var m in montando) if (m != null && (m.transform.position - olho).sqrMagnitude < RAIO * RAIO) perto++;
                Total = perto; Prontos = prontosPerto;
                // 07/12/2026 (teleporte): as vagas a mais (VagasDestino) são só dos corpos em volta do destino (urgentes)
                if (melhor >= 0 && (rodando < simultaneos || (rodando < VagasDestinoAgora(simultaneos, VagasDestino) && UrgenteMorador(pendentes[melhor].m.gameObject))))
                {
                    IniciarMorador(melhor);
                    continue;   // o próximo na mesma volta (até o limite de simultâneos)
                }
                // 07/12/2026 (teleporte): com corpos do destino faltando, a fila anda a cada quadro (e não desmonta ninguém nesse instante)
                if (DestinoUrgente) { yield return null; continue; }
                DesmontarLonge(olho, RAIO);
                DesmontarEmpinadoresLonge(olho);   // 12/11/2026 (o12b): as crianças que empinam seguem a mesma regra
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>Tira o morador <paramref name="i"/> dos pendentes e começa a montagem dele.</summary>
        void IniciarMorador(int i)
        {
            var (m, def, vis) = pendentes[i]; pendentes.RemoveAt(i);
            var go = m.gameObject;
            rodando++; montando.Add(m);
            UmPersonagem(go, def, vis, () => { rodando--; montando.Remove(m); montados.Add(m); }).Forget();
        }

        // ------------------------------------------------------------ 07/12/2026 (teleporte): corpos do destino montam já
        // Medido no Play: levado de repente para outro lugar (loja, Hall, elevador, missão, renascer...), o jogador via moradores a 16–59 m
        // na tela aparecerem do nada — a fila (2 vagas, uma passada a cada 0,5 s, prioridade pela câmera que ainda estava no lugar
        // antigo) não tinha chegado neles. Agora o Jogador.Teleportar (salto > Jogador.SALTO_AVISO_M) avisa no mesmo quadro: os corpos
        // pendentes a até RAIO_DESTINO_M do destino passam na frente de todos, ganham vagas a mais (só eles) e a fila anda a cada quadro
        // até ficarem prontos. Quem tem escurecimento de tela (Jogo.Transicao, escuro do salto, tela de carregamento) segura a volta da
        // tela até DestinoPronto, no limite de cada tela.
        // 07/12/2026 (teleporte3, medido no Play: salto de 832 m para a Laje Nova, a tela clareou em ~2 s com DestinoPronto já true em 1,7 s,
        // mas 9 crianças "Empinador_* 2" a 19–34 m apareceram entre 2,4 e 4,5 s; o log dizia "33 corpos ... prontos em 9558 ms"):
        //  • DestinoPronto era uma foto tirada no quadro do salto (as crianças que entram na lista depois não contavam) e expirava pelo
        //    relógio (4 s de tempo real a partir do quadro do salto — com o editor a ~10 fps e o quadro do salto travado, já tinha
        //    passado). Agora é CONTADO AO VIVO, a cada quadro: moradores pendentes/montando e crianças de todas as praças sem corpo
        //    (lista refeita a cada 0,5 s enquanto o destino espera) a até o raio do destino. Só fica true com zero faltando (ou depois
        //    de DESTINO_MAX_S contando quadros travados como 0,1 s, segurança da prioridade).
        //  • Tempo: 33 corpos levaram 9,6 s com 6 + 4 vagas. As vagas do destino passam a 12 + 8 (perfil mínimo 4 + 3): as leituras de
        //    disco (NpcsGeniesPreCarga.Garantir, LoadAsync) correm juntas; a montagem continua UMA por quadro (NpcsGeniesPreCarga.Vez),
        //    então o custo de CPU de um quadro não muda — só deixa de haver quadros parados esperando o disco.
        // Conta do custo (o que o código já limita/mede):
        //  • CPU por quadro: uma montagem começando por quadro (Vez). O tempo de vestir cada peça sai no log "[Roupa] ... N ms"
        //    (AvatarMontado) e o total do destino em "[Moradores] teleporte: ... prontos em N ms".
        //  • Memória: nenhum corpo a mais — os do destino são os mesmos que a fila montaria segundos depois (dentro do Raio do jogador,
        //    que já está lá); RAIO_DESTINO_M ≤ Raio. O pico é o lugar antigo ainda montado + o novo durante ESPERA_DESMONTAR_S (10 s),
        //    igual a andar rápido de um bairro a outro; as peças repetidas já estão na PreCarga.
        /// <summary>Raio (m) em volta do destino do teleporte cujos corpos montam já (limitado ao <see cref="Raio"/>).</summary>
        public const float RAIO_DESTINO_M = 70f;
        /// <summary>Segurança: segundos (quadro travado conta no máximo 0,1 s) em que o destino mantém a prioridade sem ficar pronto.</summary>
        public const float DESTINO_MAX_S = 20f;
        /// <summary>Segundos, no máximo, que a tela escura de uma transição de loja/Hall/renascer espera os corpos do destino.</summary>
        public const float ESPERA_TELA_S = 1.5f;
        /// <summary>Montagens de moradores em andamento juntas enquanto há corpos do destino faltando (as acima de
        /// <see cref="simultaneos"/> só para eles).</summary>
        public static int VagasDestino => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 1 : PipaVerse.Mundo.OrcamentoVideo.Minimo ? 4 : 12;
        /// <summary>O mesmo para as crianças que empinam (acima de <see cref="SimultaneosEmpinadores"/> só para as do destino).</summary>
        public static int VagasDestinoEmp => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 1 : PipaVerse.Mundo.OrcamentoVideo.Minimo ? 3 : 8;

        static NpcsGenies inst;
        bool destinoAtivo;
        Vector3 destinoUrg;
        float raioUrgM, raioUrgEmpM, tUrg, tempoDestino, proximaListaDestino;
        int urgTotal, faltamCache, quadroFaltam = -1;
        /// <summary>Crianças sem ficha Genies (nunca montam): não contam como faltando nem voltam à fila a cada lista.</summary>
        readonly HashSet<GameObject> empSemFicha = new HashSet<GameObject>();

        /// <summary>Há corpos do destino de um teleporte faltando.</summary>
        bool DestinoUrgente => destinoAtivo;
        int VagasDestinoAgora(int normal, int destino) => destinoAtivo ? Mathf.Max(normal, destino) : normal;
        bool NoDestino(Vector3 pos, float raio) => destinoAtivo && (pos - destinoUrg).sqrMagnitude < raio * raio;
        bool UrgenteMorador(GameObject go) => go != null && NoDestino(go.transform.position, raioUrgM);
        bool UrgenteEmp(GameObject go) => go != null && NoDestino(go.transform.position, raioUrgEmpM);

        /// <summary>
        /// Teleporte para <paramref name="destino"/>: os corpos pendentes (moradores e crianças que empinam) a até <paramref name="raio"/> m
        /// montam já, na frente da fila e com vagas a mais. O <see cref="PipaVerse.Jogador.Teleportar"/> já chama sozinho (salto grande);
        /// chamar à mão só para preparar ANTES de levar o jogador (ex.: durante a viagem do elevador).
        /// </summary>
        public static void PrepararDestino(Vector3 destino, float raio = RAIO_DESTINO_M) { if (Ativo && inst != null) inst.Preparar(destino, raio); }

        /// <summary>true quando não falta NENHUM corpo a até o raio do último destino (contado ao vivo), ou se não houve teleporte.</summary>
        public static bool DestinoPronto => inst == null || inst.Faltando() == 0;

        /// <summary>Corpos do último destino ainda sem montar (diagnóstico, contado ao vivo).</summary>
        public static int FaltamNoDestino => inst == null ? 0 : inst.Faltando();

        /// <summary>Conta ao vivo (uma vez por quadro) os corpos sem montar a até o raio do destino; zero encerra o destino.</summary>
        int Faltando()
        {
            if (!destinoAtivo) return 0;
            if (quadroFaltam == Time.frameCount) return faltamCache;
            quadroFaltam = Time.frameCount;
            float r2 = raioUrgM * raioUrgM, rE2 = raioUrgEmpM * raioUrgEmpM;
            int n = 0;
            if (pendentes != null)
                foreach (var p in pendentes) if (p.m != null && (p.m.transform.position - destinoUrg).sqrMagnitude < r2) n++;
            foreach (var m in montando) if (m != null && (m.transform.position - destinoUrg).sqrMagnitude < r2) n++;
            // crianças de todas as praças: a lista é refeita a cada 0,5 s enquanto o destino espera (as que nascem ou voltam depois do salto contam)
            if (Time.unscaledTime >= proximaListaDestino) { ListarEmpinadores(); proximaListaDestino = Time.unscaledTime + 0.5f; }
            foreach (var p in empLista)
                if (p != null && p.Animator != null && p.gameObject.activeInHierarchy && EmpinadorPendente(p.gameObject)
                    && (p.transform.position - destinoUrg).sqrMagnitude < rE2) n++;
            foreach (var g in empMontando) if (g != null && (g.transform.position - destinoUrg).sqrMagnitude < rE2) n++;
            faltamCache = n;
            if (n == 0)
            {
                if (urgTotal > 0) Debug.Log($"[Moradores] teleporte: {urgTotal} corpos do destino prontos em {(Time.unscaledTime - tUrg) * 1000f:F0} ms");
                destinoAtivo = false; urgTotal = 0;
            }
            return n;
        }

        void Preparar(Vector3 destino, float raio)
        {
            if (pendentes == null) return;   // a fila ainda não existe (começo da cidade): a tela de carregamento já espera os de perto
            destinoUrg = destino; tUrg = Time.unscaledTime; tempoDestino = 0f;
            raioUrgM = Mathf.Min(raio, Raio); raioUrgEmpM = Mathf.Min(raio, RaioEmpinadores);
            destinoAtivo = true; urgTotal = 0; quadroFaltam = -1; proximaListaDestino = 0f;
            int total = Faltando();
            if (!destinoAtivo) return;
            urgTotal = total;
            // começa já, neste quadro (as peças vêm do disco em segundo plano; a montagem em si é uma por quadro, NpcsGeniesPreCarga.Vez)
            int ini = 0;
            while (rodando < VagasDestinoAgora(simultaneos, VagasDestino))
            {
                int melhor = -1; float pMelhor = float.MaxValue;
                for (int i = 0; i < pendentes.Count; i++)
                {
                    var m = pendentes[i].m; if (m == null || !UrgenteMorador(m.gameObject)) continue;
                    float d = (m.transform.position - destino).sqrMagnitude;
                    if (d < pMelhor) { pMelhor = d; melhor = i; }
                }
                if (melhor < 0) break;
                IniciarMorador(melhor); ini++;
            }
            ini += EncherEmpinadores(destino, Camera.main);
            quadroFaltam = -1;
            Debug.Log($"[Moradores] teleporte para {destino.ToString("F0")}: {urgTotal} corpos a até {raioUrgM:F0} m do destino a montar já ({ini} começaram neste quadro)");
        }

        /// <summary>Prioridade da fila: corpo do destino de um teleporte antes de todos (pela distância ao destino); senão <see cref="Prioridade"/>.</summary>
        float PrioridadeFila(GameObject go, Vector3 pos, Vector3 olho, Camera cam, float raio)
        {
            if (NoDestino(pos, Mathf.Max(raioUrgM, raioUrgEmpM))) return -1e6f + Vector3.Distance(pos, destinoUrg);
            return Prioridade(pos, olho, cam, raio);
        }

        // ------------------------------------------------------------ 07/12/2026 (teleporte3): garantia final — nada aparece do nada na tela
        // Com ou sem teleporte: um corpo que termina de montar NA TELA a até OCULTAR_NA_TELA_M m da câmera nasce escondido
        // (Renderer.forceRenderingOff, que nenhum outro sistema de NPC usa — o enabled continua com agenda/grupo/população) e só aparece
        // quando sai da tela ou passa dessa distância — o mesmo critério do ReguladorPedestres ("só volta fora da tela"). A decisão é
        // uma vez por corpo, no fim da montagem (antes disso ele não tinha nada desenhado, então ninguém que já estava visível some).
        // Não esconde com a tela coberta (escuro/carregando: TelaCoberta, dado pelo Jogo — aparece por trás dela) nem quem está em uso
        // (missão/conversa/briga/balão: EmUso). Se a tela escurecer, os escondidos aparecem por trás do escuro.
        /// <summary>Distância (m) da câmera até a qual um corpo que termina de montar na tela nasce escondido.</summary>
        public const float OCULTAR_NA_TELA_M = 60f;
        /// <summary>Folga (fração da tela) do "na tela" desta garantia (a mesma para esconder e para soltar: sem vaivém).</summary>
        public const float FOLGA_TELA = 0.1f;
        /// <summary>A tela está coberta (escuro de transição/salto, tela de carregamento): dado pelo Jogo.</summary>
        public static Func<bool> TelaCoberta;
        /// <summary>Corpos que nasceram escondidos por terminar de montar na tela (diagnóstico).</summary>
        public static int OcultadosNaTela;
        readonly List<(GameObject go, AvatarJogador av, List<Renderer> rs)> ocultosVista = new List<(GameObject, AvatarJogador, List<Renderer>)>();

        static bool Coberta() { try { return TelaCoberta != null && TelaCoberta(); } catch { return false; } }

        static bool NaTelaPerto(Camera cam, Vector3 pos)
        {
            if (cam == null) return false;
            var p = pos + Vector3.up;
            if ((p - cam.transform.position).sqrMagnitude > OCULTAR_NA_TELA_M * OCULTAR_NA_TELA_M) return false;
            var vp = cam.WorldToViewportPoint(p);
            return vp.z > 0f && vp.x > -FOLGA_TELA && vp.x < 1f + FOLGA_TELA && vp.y > -FOLGA_TELA && vp.y < 1f + FOLGA_TELA;
        }

        /// <summary>Fim da montagem: na tela e perto (tela clara, fora de uso) → nasce escondido até sair da tela ou passar de 60 m.</summary>
        void OcultarSeNaTela(GameObject go, AvatarJogador av)
        {
            if (go == null || av == null || av.Raiz == null || Coberta() || EmUso(go, null)) return;
            var cam = Camera.main;
            if (!NaTelaPerto(cam, go.transform.position)) return;
            var rs = new List<Renderer>();
            foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true))
                if (r != null && !r.forceRenderingOff) { r.forceRenderingOff = true; rs.Add(r); }
            if (rs.Count == 0) return;
            ocultosVista.Add((go, av, rs)); OcultadosNaTela++;
            if (OcultadosNaTela <= 10 || OcultadosNaTela % 25 == 0)
                Debug.Log($"[Moradores] {go.name} terminou de montar na tela a {Vector3.Distance(go.transform.position, cam.transform.position):F0} m: escondido até sair da tela (total {OcultadosNaTela})");
        }

        /// <summary>A cada quadro: quem saiu da tela, passou de 60 m, entrou em uso ou ficou atrás de tela coberta aparece.</summary>
        void SoltarOcultosVista()
        {
            if (ocultosVista.Count == 0) return;
            var cam = Camera.main; bool coberta = Coberta();
            for (int i = ocultosVista.Count - 1; i >= 0; i--)
            {
                var (go, av, rs) = ocultosVista[i];
                if (go != null && av != null && av.Raiz != null && !coberta && NaTelaPerto(cam, go.transform.position) && !EmUso(go, null)) continue;
                foreach (var r in rs) if (r != null) r.forceRenderingOff = false;
                ocultosVista.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------ desmontagem por distância (06/11/2026, agente VV)
        /// <summary>Liga a desmontagem dos moradores longe (false = ninguém desmonta, como antes; <c>-sem-desmontar</c> na linha de comando).</summary>
        public static bool Desmontar = true;
        /// <summary>Histerese (m): monta a <see cref="Raio"/>, desmonta só além de Raio + isto.</summary>
        public const float HISTERESE_M = 30f;
        static float MargemVisual => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 11f : HISTERESE_M;
        static float EsperaVisual => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 2f : ESPERA_DESMONTAR_S;
        /// <summary>Segundos seguidos além do raio de desmontagem antes de desmontar.</summary>
        public const float ESPERA_DESMONTAR_S = 10f;
        /// <summary>Era: quem está na tela a menos disto (m) da câmera nunca desmonta. 07/12/2026: sem uso — quem está na tela não desmonta
        /// a qualquer distância (<see cref="EmUso(GameObject, Camera)"/>); fica a constante para quem a lê.</summary>
        public const float PROTEGE_VISTO_M = 40f;
        /// <summary>No máximo esta quantidade de desmontagens por passada (uma passada a cada 0,5 s): sem pico.</summary>
        public const int DESMONTAR_POR_PASSADA = 1;
        /// <summary>Desmontagens e remontagens desde o começo (diagnóstico).</summary>
        public static int Desmontados, Remontados;

        static readonly HashSet<GameObject> protegidos = new HashSet<GameObject>();
        /// <summary>
        /// Missão, cena ou sistema que precisa do avatar montado (segue o jogador, é alvo de missão): <paramref name="sim"/> = true
        /// impede a desmontagem até chamar de novo com false. Morador destruído sai sozinho.
        /// </summary>
        public static void Proteger(GameObject go, bool sim) { if (go == null) return; if (sim) protegidos.Add(go); else protegidos.Remove(go); }

        readonly Dictionary<Morador, (string def, Visual vis)> fichaDe = new Dictionary<Morador, (string, Visual)>();
        readonly Dictionary<Morador, float> foraDesde = new Dictionary<Morador, float>();

        /// <summary>
        /// Morador em uso: protegido por missão, conversando, brigando/revidando, reagindo a golpe, com balão na tela, ou visível a
        /// menos de <see cref="PROTEGE_VISTO_M"/> m da câmera.
        /// </summary>
        static bool EmUso(Morador m, Camera cam) => EmUso(m.gameObject, cam);

        /// <summary>O mesmo <see cref="EmUso(Morador, Camera)"/> para qualquer personagem (12/11/2026, o12b: as crianças que empinam).</summary>
        static bool EmUso(GameObject go, Camera cam)
        {
            var m = go.transform;
            if (protegidos.Contains(go)) return true;
            if (go.TryGetComponent<VidaNpc>(out var vida) && vida.Conversando) return true;
            if (go.TryGetComponent<RevideNpc>(out var rv) && rv.Ativo) return true;
            if (go.TryGetComponent<ReacaoNpc>(out var re) && re.Ativo) return true;
            if (go.TryGetComponent<PipaVerse.GTA4.LutadorGTA>(out var lu) && lu.Estado != PipaVerse.GTA4.EstadoLuta.Neutro) return true;   // em briga (luta GTA)
            if (PipaVerse.UI.BalaoCartoon.Falando(go.transform)) return true;
            if (cam != null)
            {
                var pos = m.position + Vector3.up;
                // 07/12/2026 (Eduardo: "aparecendo e sumindo"): a proteção "na tela" só valia a menos de PROTEGE_VISTO_M (40 m), mas a
                // desmontagem só acontece além de raio + HISTERESE_M (210 m; 75 m no perfil mínimo; 130 m nas crianças em máquina fraca)
                // — 40 < 75, então ela nunca protegia ninguém e o corpo era destruído NA FRENTE do jogador. Agora quem está na tela não
                // desmonta, a qualquer distância; desmonta quando sai da tela (continua longe por ESPERA_DESMONTAR_S s seguidos).
                var vp = cam.WorldToViewportPoint(pos);
                if (vp.z > 0f && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f) return true;
            }
            return false;
        }

        /// <summary>
        /// Moradores com objeto ou corpo preso ao avatar visível por outro sistema (telefone, vassoura, lata, carretel, pipa, quadra,
        /// pelada, corpo ativo da briga) ficam sempre montados: esses sistemas guardam ossos/malhas do avatar e não remontam.
        /// </summary>
        static bool Desmontavel(GameObject go) =>
            !(go.TryGetComponent<Telefonando>(out _) || go.TryGetComponent<Varredor>(out _) || go.TryGetComponent<VarredorPraca>(out _)
              || go.TryGetComponent<Bebendo>(out _) || go.TryGetComponent<CarretelNaMao>(out _) || go.TryGetComponent<EmpinarComoJogador>(out _)
              || go.TryGetComponent<PipaVerse.Quadras.CorpoNpcBasquete>(out _) || go.TryGetComponent<PipaVerse.FutebolPES.TocadorPES>(out _)
              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _));

        /// <summary>
        /// Uma passada (a cada 0,5 s, no laço do <see cref="Carregar"/>): quem está montado além de Raio + <see cref="HISTERESE_M"/>
        /// há <see cref="ESPERA_DESMONTAR_S"/> s seguidos, e não está em uso, é desmontado (no máximo <see cref="DESMONTAR_POR_PASSADA"/>)
        /// e volta aos pendentes com a mesma ficha — monta de novo, igual, quando o jogador chegar a Raio.
        /// </summary>
        void DesmontarLonge(Vector3 olho, float raio)
        {
            if (!Desmontar || pendentes == null) return;
            protegidos.RemoveWhere(g => g == null);
            float sai = raio + MargemVisual, sai2 = sai * sai, agora = Time.time;
            var cam = Camera.main;
            int feitos = 0;
            for (int i = montados.Count - 1; i >= 0; i--)
            {
                var m = montados[i];
                if (m == null) { montados.RemoveAt(i); continue; }
                if ((m.transform.position - olho).sqrMagnitude < sai2 || EmUso(m, cam)) { foraDesde.Remove(m); continue; }
                if (!foraDesde.TryGetValue(m, out var t0)) { foraDesde[m] = agora; continue; }
                if (agora - t0 < EsperaVisual || feitos >= DESMONTAR_POR_PASSADA) continue;
                if (!fichaDe.TryGetValue(m, out var ficha) || !Desmontavel(m.gameObject)) continue;
                var av = m.GetComponent<AvatarJogador>();
                if (av == null || !av.DesmontarNpc()) continue;
                montados.RemoveAt(i); foraDesde.Remove(m);
                pendentes.Add((m, ficha.def, ficha.vis));
                feitos++; Desmontados++;
                if (Desmontados <= 10 || Desmontados % 25 == 0)
                    Debug.Log($"[Moradores] desmontado {m.name} a {Vector3.Distance(m.transform.position, olho):F0} m (desmontados {Desmontados}, remontados {Remontados}, montados agora {montados.Count})");
            }
        }

        // ------------------------------------------------------------ crianças que empinam (12/11/2026, agente o12b)
        // Antes, a montagem delas (Update) não guardava quem foi montado e a criança ficava com o corpo Genies até sair da cidade
        // (20–30 por praça, 4 praças e os soltos: dezenas de avatares completos depois de passar pelas praças). Agora seguem a mesma
        // regra dos moradores: montam a RaioEmpinadores, desmontam além de RaioEmpinadores + HISTERESE_M depois de ESPERA_DESMONTAR_S
        // seguidos, nunca em uso (EmUso) nem na tela perto; e montam de novo, com a mesma ficha, quando o jogador volta. Só o CORPO
        // desmonta: a pipa, a linha, o carretel, o Rival (IA de empinar), o corte de linha e a turma da Missao continuam (a linha sai
        // da mão do motor invisível, como antes da 1ª montagem).
        /// <summary>Crianças que empinam desmontadas / remontadas desde o começo (diagnóstico).</summary>
        public static int EmpDesmontados, EmpRemontados;
        /// <summary>Liga a desmontagem das crianças longe (false = como antes de 12/11: montada fica montada). A/B de medição.</summary>
        public static bool DesmontarEmpinadores = true;
        readonly Dictionary<GameObject, (string def, Visual vis)> empMontados = new Dictionary<GameObject, (string, Visual)>();
        readonly HashSet<GameObject> empDesmontados = new HashSet<GameObject>(), empMontando = new HashSet<GameObject>();
        readonly Dictionary<GameObject, float> empForaDesde = new Dictionary<GameObject, float>();
        readonly List<GameObject> empTmp = new List<GameObject>();

        /// <summary>Criança que empina pode desmontar: as mesmas exceções dos moradores, menos o carretel e o EmpinarComoJogador (que
        /// voltam à mão do motor na desmontagem: AvatarJogador.DesmontarNpc / CarretelNaMao.VoltarAoMotor).</summary>
        static bool EmpinadorDesmontavel(GameObject go) =>
            !(go.TryGetComponent<Telefonando>(out _) || go.TryGetComponent<Varredor>(out _) || go.TryGetComponent<VarredorPraca>(out _)
              || go.TryGetComponent<Bebendo>(out _)
              || go.TryGetComponent<PipaVerse.Quadras.CorpoNpcBasquete>(out _) || go.TryGetComponent<PipaVerse.FutebolPES.TocadorPES>(out _)
              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _));

        /// <summary>Uma passada (a cada 0,5 s, junto com <see cref="DesmontarLonge"/>): no máximo <see cref="DESMONTAR_POR_PASSADA"/>
        /// criança desmontada, com as mesmas esperas e proteções dos moradores.</summary>
        void DesmontarEmpinadoresLonge(Vector3 olho)
        {
            if (!Desmontar || !DesmontarEmpinadores || empMontados.Count == 0) return;
            float sai = RaioEmpinadores + MargemVisual, sai2 = sai * sai, agora = Time.time;
            var cam = Camera.main;
            int feitos = 0;
            empTmp.Clear(); empTmp.AddRange(empMontados.Keys);
            foreach (var go in empTmp)
            {
                if (go == null) { empMontados.Remove(go); empForaDesde.Remove(go); continue; }
                // escondida pela chuva (Missao: SetActive false) ou dentro do raio/em uso: espera
                if (!go.activeInHierarchy || (go.transform.position - olho).sqrMagnitude < sai2 || EmUso(go, cam)) { empForaDesde.Remove(go); continue; }
                if (!empForaDesde.TryGetValue(go, out var t0)) { empForaDesde[go] = agora; continue; }
                if (agora - t0 < EsperaVisual || feitos >= DESMONTAR_POR_PASSADA || !EmpinadorDesmontavel(go)) continue;
                var av = go.GetComponent<AvatarJogador>();
                if (av == null || !av.DesmontarNpc()) continue;
                empMontados.Remove(go); empForaDesde.Remove(go); empDesmontados.Add(go);
                feitos++; EmpDesmontados++;
                if (EmpDesmontados <= 10 || EmpDesmontados % 25 == 0)
                    Debug.Log($"[Empinadores] desmontado {go.name} a {Vector3.Distance(go.transform.position, olho):F0} m (desmontados {EmpDesmontados}, remontados {EmpRemontados}, montados agora {empMontados.Count})");
            }
            empTmp.Clear();
        }

        /// <summary>Raio (m) em volta do jogador em que os moradores Genies são montados.</summary>
        public const float RAIO = 180f;
        /// <summary>Crianças empinando montam o corpo Genies a esta distância (17/10: com 20–30 por lugar, PC fraco monta a 100 m).</summary>
        public static float RaioEmpinadores => PipaVerse.Mundo.OrcamentoVideo.RaioMoradores(PipaVerse.Demo.MenuInicial.MaquinaFraca ? 100f : RAIO);
        /// <summary>06/11/2026 (agente RR): <see cref="RAIO"/>, ou 70 m no perfil mínimo (OrcamentoVideo).</summary>
        public static float Raio => PipaVerse.Mundo.OrcamentoVideo.RaioMoradores(RAIO);
        List<(Morador m, string def, Visual vis)> pendentes;
        readonly List<Morador> montados = new List<Morador>(), montando = new List<Morador>();
        PipaVerse.Jogador jogadorRef;

        Vector3 Referencia()
        {
            if (jogadorRef == null) jogadorRef = PipaVerse.Jogador.Atual;
            if (jogadorRef != null) return jogadorRef.Posicao;
            var cam = Camera.main; return cam != null ? cam.transform.position : Vector3.zero;
        }

        // crianças que empinam na praça (Missao): o modelo jogável de cada uma → a criança das imagens
        // (só há uma menina nas imagens de referência: as meninas da praça usam a Menina 1)
        static readonly Dictionary<string, string> Empinadores = new Dictionary<string, string>
        {
            { "jogador_menino_1", "crianca_na_amarelinha_1" },   // Menino 1
            { "jogador_menino_2", "adolescente_do_campinho" },   // Menino 2
            { "jogador_menino_4", "adolescente_no_topo_da_escadaria" }, // Menino 4
            { "jogador_menina_1", "crianca_na_amarelinha_2" },   // Menina 1
            { "jogador_menina_2", "empinadora_menina_2" },
            { "jogador_menina_3", "moca_no_mirante" },
        };
        float proximaBusca, proximaLista;
        /// <summary>07/12/2026 (npcs_passos2): crianças que empinam conhecidas (a lista de FindObjectsByType, refeita a cada
        /// <see cref="LISTA_EMP_S"/> s; antes a busca inteira rodava a cada 1,5 s e era a própria passada de montagem).</summary>
        readonly List<Personagem> empLista = new List<Personagem>();
        public const float LISTA_EMP_S = 3f, PASSADA_EMP_S = 0.25f;

        void Update()
        {
            // 07/12/2026 (teleporte3): o destino conta ao vivo a cada quadro (encerra com zero faltando ou em DESTINO_MAX_S)
            if (destinoAtivo)
            {
                tempoDestino += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (tempoDestino > DESTINO_MAX_S) { Debug.Log($"[Moradores] teleporte: prioridade do destino encerrada em {DESTINO_MAX_S:F0} s com {Faltando()} corpos faltando"); destinoAtivo = false; urgTotal = 0; }
                else Faltando();
            }
            SoltarOcultosVista();   // 07/12/2026 (teleporte3): corpos que nasceram escondidos na tela
            // 07/12/2026 (teleporte): com corpos do destino faltando, a passada é a cada quadro
            if (!Ativo || (Time.time < proximaBusca && !DestinoUrgente)) return;
            proximaBusca = Time.time + PASSADA_EMP_S;
            MedirReferencia();
            if (Time.time >= proximaLista) ListarEmpinadores();
            EncherEmpinadores(Referencia(), Camera.main);
        }

        /// <summary>Refaz a lista das crianças que empinam (FindObjectsByType).</summary>
        void ListarEmpinadores()
        {
            proximaLista = Time.time + LISTA_EMP_S;
            empLista.Clear();
            foreach (var p in FindObjectsByType<Personagem>(FindObjectsSortMode.None))
                if (p.name.StartsWith("Empinador_")) empLista.Add(p);
        }

        /// <summary>Criança que empina sem corpo montado (nunca montada, ou desmontada longe) e que não está montando.</summary>
        bool EmpinadorPendente(GameObject g) => !empMontando.Contains(g) && !empSemFicha.Contains(g) && (!g.TryGetComponent<AvatarJogador>(out _) || empDesmontados.Contains(g));

        /// <summary>Enche as vagas das crianças que empinam pela prioridade (07/12: tirado do Update; devolve quantas começaram).</summary>
        int EncherEmpinadores(Vector3 olho, Camera cam)
        {
            int ini = 0;
            // 07/12/2026 (npcs_passos2, medido: 6 crianças aparecendo sem corpo a 27–53 m com o jogador a 8 m/s — Biel, Gael, Heitor, Arthur,
            // Lara 2, a Moça no mirante): a passada era a cada 1,5 s, na ordem do FindObjectsByType, e dividia as 2 vagas com os moradores (o
            // Carregar enche as 2 a cada 0,5 s) — a criança só achava vaga quando uma montagem de morador acabava bem antes da passada. Agora tem
            // vagas próprias (SimultaneosEmpinadores), passada a cada 0,25 s e escolhe a de melhor Prioridade (na tela/à frente e no caminho
            // do jogador primeiro; na tela monta até o raio + HISTERESE_M).
            while (rodandoEmp < VagasDestinoAgora(SimultaneosEmpinadores, VagasDestinoEmp))
            {
                Personagem melhor = null; float pMelhor = float.MaxValue;
                for (int i = empLista.Count - 1; i >= 0; i--)
                {
                    var p = empLista[i];
                    if (p == null) { empLista.RemoveAt(i); continue; }
                    if (p.Animator == null || !p.gameObject.activeInHierarchy) continue;
                    // 12/11/2026 (o12b): já montada ou montando não entra; desmontada longe (empDesmontados) monta de novo. Quem tem o
                    // AvatarJogador por outro caminho (ou cuja 1ª carga falhou) fica como antes: nunca é montado de novo aqui.
                    var g = p.gameObject;
                    if (!EmpinadorPendente(g)) continue;
                    // 07/12/2026 (teleporte): acima das vagas normais, só as crianças do destino
                    if (rodandoEmp >= SimultaneosEmpinadores && !UrgenteEmp(g)) continue;
                    // 13/10: empinadores dos bairros (Vila, Arena, Laje Nova, praça) montam o Genies quando o jogador chega a RAIO m, como os moradores
                    float pr = PrioridadeFila(g, p.transform.position, olho, cam, RaioEmpinadores);
                    if (pr < pMelhor) { pMelhor = pr; melhor = p; }
                }
                if (melhor == null) break;
                var go = melhor.gameObject;
                string slug = null;
                for (var t = melhor.Animator.transform; t != null && t != melhor.transform.parent && slug == null; t = t.parent)
                    foreach (var kv in Empinadores) if (t.name.StartsWith(kv.Key)) { slug = kv.Value; break; }
                var ta = slug != null ? Resources.Load<TextAsset>("GeniesNpcs/" + slug) : null;
                if (ta == null) { empLista.Remove(melhor); empSemFicha.Add(go); continue; }   // sem ficha: nunca monta (como antes); sai da lista até a próxima
                rodandoEmp++; ini++;
                var vis = LerVisual(slug); var def = ta.text;
                bool remonta = empDesmontados.Remove(go);
                empMontando.Add(go);
                UmPersonagem(go, def, vis, () =>
                {
                    rodandoEmp--; empMontando.Remove(go);
                    if (go == null) return;
                    var avE = go.GetComponent<AvatarJogador>();
                    if (avE != null && avE.Raiz != null) { empMontados[go] = (def, vis); if (remonta) EmpRemontados++; }
                }).Forget();
            }
            return ini;
        }

        // ------------------------------------------------------------ 07/12/2026 (npcs_passos2): ordem da fila de montagem
        // Conta do orçamento (o que o código já limita):
        //  • CPU por quadro: NpcsGeniesPreCarga.Vez() deixa começar UMA montagem por quadro, e as peças vêm do disco em segundo plano
        //    (Garantir, LoadAsync) — o número de montagens EM ANDAMENTO não muda o custo de um quadro, só quantas esperam o disco juntas.
        //  • Memória (RAM e placa): quantos corpos ficam montados é decidido pelo RAIO (180 m; 45 m no perfil mínimo, OrcamentoVideo
        //    .RaioMoradores) e pela desmontagem além de raio + 30 m; as texturas pelo teto do streaming (OrcamentoVideo.TetoMb). As peças
        //    carregadas ficam guardadas na PreCarga de qualquer jogo (prontas). Montar mais por vez só enche o MESMO raio mais cedo: o pico
        //    a mais são as peças de (vagas novas) avatares que seriam lidas segundos depois de qualquer jeito.
        //  Por isso: moradores continuam com 2 vagas (nenhum dos 6 que apareceram era morador) e as crianças ganham 2 vagas próprias
        //  (total 4 em andamento; no perfil mínimo 1 vaga para elas, total 3: lá o raio de 45 m é o limite da memória e a carga do disco é mais lenta).
        //  Tempo: o jogador a 20 m/s anda de 180 m (o raio) a 60 m em 6 s; a criança na tela à frente entra na fila antes de qualquer outra
        //  e, com a previsão de PREVER_S s, já conta pela distância de onde o jogador vai estar.
        /// <summary>Montagens de crianças que empinam em andamento ao mesmo tempo (vagas próprias, fora das dos moradores).</summary>
        public static int SimultaneosEmpinadores => PipaVerse.Mundo.OrcamentoVideo.Minimo ? 1 : 2;
        int rodandoEmp;
        /// <summary>Segundos à frente em que a posição do jogador é prevista (velocidade medida) para ordenar a fila.</summary>
        public const float PREVER_S = 3f;
        /// <summary>Peso da distância de quem está fora da tela/atrás da câmera (na tela = 1).</summary>
        public const float PESO_FORA_TELA = 2.5f;
        Vector3 velRef, refAnt; float tRefAnt = -1f;

        /// <summary>Velocidade horizontal do jogador (m/s) entre passadas, suavizada; saltos (teleporte, &gt; 40 m/s) contam 0.</summary>
        void MedirReferencia()
        {
            var o = Referencia(); float t = Time.time;
            if (tRefAnt < 0f) { refAnt = o; tRefAnt = t; return; }
            float dt = t - tRefAnt; if (dt < 0.05f) return;
            var v = (o - refAnt) / dt; v.y = 0f;
            if (v.sqrMagnitude > 40f * 40f) v = Vector3.zero;
            velRef = Vector3.Lerp(velRef, v, 0.6f); refAnt = o; tRefAnt = t;
        }

        /// <summary>
        /// Prioridade na fila de montagem (menor = antes): a menor distância entre a de agora e a da posição prevista do jogador daqui a
        /// <see cref="PREVER_S"/> s; fora da tela vale × <see cref="PESO_FORA_TELA"/>. Na tela (à frente da câmera, com folga nas bordas
        /// para quem vai entrar ao girar) monta até <paramref name="raio"/> + <see cref="HISTERESE_M"/> — a desmontagem só tira além disso
        /// e nunca quem está na tela (EmUso), então não há vaivém. float.MaxValue = fora do alcance.
        /// </summary>
        float Prioridade(Vector3 pos, Vector3 olho, Camera cam, float raio)
        {
            float d = Vector3.Distance(pos, olho);
            bool tela = false;
            if (cam != null)
            {
                var vp = cam.WorldToViewportPoint(pos + Vector3.up);
                tela = vp.z > 0f && vp.x > -0.3f && vp.x < 1.3f && vp.y > -0.3f && vp.y < 1.3f;
            }
            if (d > (tela ? raio + MargemVisual : raio)) return float.MaxValue;
            float dp = Vector3.Distance(pos, olho + velRef * PREVER_S);
            float m = Mathf.Min(d, dp);
            return tela ? m : m * PESO_FORA_TELA;
        }

        /// <summary>Põe o avatar Genies num personagem do jogo (morador ou criança da praça).</summary>
        async UniTaskVoid UmPersonagem(GameObject go, string def, Visual vis, Action fim)
        {
            try
            {
                if (go == null) return;
                var p = go.GetComponent<Personagem>();
                var modelo = p != null && p.Animator != null ? p.Animator.transform : null;
                if (modelo == null) return;
                // 06/11/2026 (agente VV): remontagem de morador desmontado longe — o mesmo componente (quem guardou a referência
                // continua com ela), a mesma ficha e o mesmo visual
                var av = go.GetComponent<AvatarJogador>();
                bool remontagem = av != null;
                if (av == null) av = go.AddComponent<AvatarJogador>();
                av.Configurar(go.layer);
                av.igualarAltura = true;
                if (vis != null && vis.escala > 0.3f) av.escala = vis.escala;
                if (vis != null && vis.altura > 0.5f) av.alturaAlvo = vis.altura;
                // altura do modelo antigo (medida quando o corpo Meshy foi removido) para a escala do Genies
                RemoverMeshy(go);
                float alturaModelo = AlturaMeshy(go);
                if (alturaModelo < 0.5f || alturaModelo > 2.5f) alturaModelo = 1.6f * go.transform.lossyScale.y;
                // sem motor o Carregar não dá "Pronto" (era o espelho): basta o Genies ter chegado
                // 13/10: arquivo que o servidor não entrega deixava o Carregar esperando para sempre e segurava a vaga da fila —
                // nenhum outro NPC montava. Depois de 60 s a vaga é liberada (o avatar ainda pode chegar depois)
                // 04/11/2026 (travadas): peças da ficha carregadas em segundo plano e uma montagem por quadro (NpcsGeniesPreCarga)
                await NpcsGeniesPreCarga.Garantir(def, go);
                await NpcsGeniesPreCarga.Vez();
                if (this == null || go == null || av == null) return;
                var carga = av.Carregar(def).Preserve();
                var (chegou, _) = await UniTask.WhenAny(carga, UniTask.Delay(60000, ignoreTimeScale: true));
                bool esgotou = !chegou;
                if (esgotou) { Debug.LogWarning("Genies NPC " + go.name + ": demorou mais de 60 s, liberando a fila"); fim(); fim = () => { }; await carga; }
                if (this == null || go == null || av == null || av.Raiz == null || av.AnimatorVisivel == null) return;
                // só Genies: o Personagem anima o esqueleto do Genies direto (animações aprovadas do jogador); o modelo antigo
                // não anima nem aparece mais, e a caminhada por cima (AndarGenies) não é mais necessária
                av.UsarRigProprioNpc(p, alturaModelo);
                var animAntigo = modelo.GetComponent<Animator>(); if (animAntigo != null && animAntigo != av.AnimatorVisivel) animAntigo.enabled = false;
                foreach (var r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = false;
                var ag = go.GetComponent<AndarGenies>(); if (ag != null) Destroy(ag);
                if (vis != null) AplicarVisual(av.Raiz, av.AnimatorVisivel, vis);
                go.Garantir<PesNoChaoNpc>().Usar(av.AnimatorVisivel); // pés colados no chão (05/10)
                // 08/10/2026: pedestre anda pelo NavMesh desviando de gente e objetos (design/gdd/npcs-reelo-city.md §3.4)
                var mor = go.GetComponent<Morador>();
                go.Garantir<GestosNpc>().HerdarObjetos(mor);   // gestos aprovados no Blender (antes da agenda/VidaNpc); celular/lata antigos viram gesto
                // remontagem: a navegação já existe e seguiu andando com o avatar desmontado — não recomeça a rota
                if (remontagem && go.GetComponent<NavegacaoNpc>() != null) { }
                else if (mor != null && mor.info != null && mor.info.kind == "pedestre" && mor.info.rota != null && mor.info.rota.Count >= 2)
                    if (go.Garantir<NavegacaoNpc>().Iniciar(mor.info.rota, mor.info.velocidade)) go.Garantir<AgendaNpc>();   // agenda: lugares e atividades
                // 08/10/2026: personalidade e convivência com o jogador (design/npcs/fichas-moradores.md)
                var fichaVida = mor != null ? VidaNpc.FichaDe(Slug(go.name)) : null;
                if (fichaVida != null) { go.Garantir<GestosNpc>(); go.Garantir<VidaNpc>().Configurar(fichaVida); }
                var rosto = av.Raiz.gameObject.Garantir<ExpressaoFacial>();
                if (av.sorrisoNpc < 0f) av.sorrisoNpc = UnityEngine.Random.Range(0.45f, 0.75f);   // 06/11 (VV): o mesmo na remontagem
                rosto.sorriso = av.sorrisoNpc;
                rosto.falando = go.GetComponent<Telefonando>() != null;
                // vassoura, celular, lata e carretel passam para as mãos que se vê
                foreach (var c in go.GetComponents<MonoBehaviour>())
                    if (c is IPoseVisual pv) pv.UsarVisual(av.Raiz);
                // boné/mochila do modelo antigo não são da imagem de referência
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("acessorio_")) t.gameObject.SetActive(false);
                if (remontagem)
                {
                    Remontados++;
                    // escondido (em casa pela agenda, no lugar do grupo, recolhido pela população) enquanto estava desmontado: o
                    // avatar novo nasce escondido também (quem o esconde mostra de novo pelo caminho de sempre)
                    bool oculto = (go.TryGetComponent<AgendaNpc>(out var agd) && agd.Escondido) || (go.TryGetComponent<GrupoNpc>(out var gru) && gru.Escondido)
                                  || PipaVerse.GTA4.ControleMorador.EstaRecolhido(go);
                    if (oculto) foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                }
                OcultarSeNaTela(go, av);   // 07/12/2026 (teleporte3): terminou de montar na tela a ≤ 60 m → só aparece fora da tela
            }
            catch (Exception e) { Debug.LogWarning("Genies NPC " + (go != null ? go.name : "?") + ": " + e.Message); }
            finally { fim(); }
        }
    }
}
#endif

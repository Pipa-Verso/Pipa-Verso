using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 18/11/2026 (T5, Eduardo: "esses carretéis ninguém usa, botar latinha, garrafa PET"): o carretel de cada nível é um tipo real de
    /// quebrada. Níveis 1–3 são carretilhas caseiras — o recipiente (latinha de 269 ml, garrafa PET cortada, lata de leite) no cabo de
    /// madeira com manivela, no MESMO eixo e manivela do carretel_manivela aprovado, então as poses aprovadas (empinar, recolher,
    /// segurar na loja) valem iguais. Nível 4 em diante é a carretilha de fábrica (o carretel_manivela aprovado em 05/10).
    /// Modelos: cenarios/Lojas/Carreteis_Quebrada_APROVAR_2026-11-18.blend → Resources/Lojas/Carreteis/carretel_*.prefab
    /// (raiz = corpo, filho "linha" = a linha enrolada, mesmo referencial do carretel_manivela).
    /// </summary>
    public static class CarreteisQuebrada
    {
        /// <summary>Nível a partir do qual o carretel é a carretilha de fábrica (modelo antigo aprovado).</summary>
        public const int NivelCarretilha = 4;

        static readonly string[] Ids = { "carretel_latinha", "carretel_pet", "carretel_lata" };
        static readonly string[] Nomes = { "Latinha", "Garrafa PET", "Lata de leite" };
        static readonly string[] Textos =
        {
            "Latinha de alumínio no cabo de madeira com manivela: o carretel de todo começo.",
            "Garrafa PET cortada, enfiada no cabo de madeira: leve e enrola mais linha.",
            "Lata de leite com tampa no cabo de madeira: mais linha e firme na mão.",
        };

        /// <summary>Carretilha de fábrica (nível 4+)?</summary>
        public static bool EhCarretilha(int nivel) => nivel >= NivelCarretilha;

        /// <summary>Nome do carretel do nível ("Latinha", "Garrafa PET", "Lata de leite", "Carretilha").</summary>
        public static string Nome(int nivel) => EhCarretilha(nivel) ? "Carretilha" : Nomes[Mathf.Clamp(nivel, 1, 3) - 1];

        /// <summary>Texto da loja para o carretel do nível.</summary>
        public static string Texto(int nivel) => EhCarretilha(nivel)
            ? "Carretilha de fábrica com manivela: recolhe rápido e aguenta muita linha."
            : Textos[Mathf.Clamp(nivel, 1, 3) - 1];

        /// <summary>Prefab do recipiente (null na carretilha de fábrica: quem chama usa o modelo aprovado de sempre).</summary>
        public static GameObject Prefab(int nivel) => EhCarretilha(nivel) ? null : Resources.Load<GameObject>("Lojas/Carreteis/" + Ids[Mathf.Clamp(nivel, 1, 3) - 1]);

        /// <summary>Instancia o carretel caseiro do nível (com ou sem a linha enrolada); null na carretilha de fábrica ou sem o prefab.</summary>
        public static GameObject Criar(int nivel, bool comLinha)
        {
            var p = Prefab(nivel);
            if (p == null) return null;
            var g = Object.Instantiate(p);
            g.name = p.name;
            var l = Linha(g);
            if (l != null && !comLinha) { l.gameObject.SetActive(false); }
            return g;
        }

        /// <summary>A linha enrolada do carretel caseiro (filho "linha").</summary>
        public static Renderer Linha(GameObject g)
        {
            if (g == null) return null;
            var t = g.transform.Find("linha");
            return t != null ? t.GetComponent<Renderer>() : null;
        }

        /// <summary>Linha na cor do nível dela (nível 1 = branca de fábrica), como o carretel antigo (Jogo.Acabamentos).</summary>
        public static void TingirLinha(GameObject g, int nivelLinha)
        {
            var r = Linha(g);
            int n = Mathf.Clamp(nivelLinha - 1, 0, PipaVerse.Jogo.Acabamentos.Length - 1);
            if (r == null || n <= 0) return;
            var a = PipaVerse.Jogo.Acabamentos[n];
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            b.SetColor("_BaseColor", a.cor); b.SetColor("baseColorFactor", a.cor);
            r.SetPropertyBlock(b);
        }
    }
}

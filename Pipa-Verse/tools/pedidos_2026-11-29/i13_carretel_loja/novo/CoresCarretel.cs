using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 29/11/2026 (item 13, Eduardo: "O carretel que criamos precisa estar na loja e precisa ter variações de cores dele"): cores do
    /// carretel novo (Resources/Pipa/Carretel_Novo, o da mão do jogador). Cada cor é um item da Reelo Pipas (aba Carretéis): compra uma
    /// vez, fica na coleção e equipa quando quiser; a equipada é a do carretel na mão (todos os níveis, que usam o mesmo modelo).
    /// A cor tinge SÓ a submalha do plástico (material "carretel_plastico*") por MaterialPropertyBlock: a malha e os materiais do
    /// modelo não são duplicados; a borda preta, o rótulo, o furo e a linha enrolada ficam como no modelo aprovado.
    /// Preço: 100 Reelo Coins cada (cor comprada é sua para sempre, troca grátis): 2× a troca de cor da bike (Bike.PRECO_COR_QUADRO
    /// = 50, paga a cada troca), igual à estampa do skate (SkateLoja.PRECO_ESTAMPA = 100) e às mochilas (90–100).
    /// </summary>
    public static class CoresCarretel
    {
        /// <summary>Uma cor do carretel: id gravado no save, nome na loja e a cor do plástico (sRGB).</summary>
        public class Cor { public string id, nome; public Color cor; }

        /// <summary>A cor de fábrica (o plástico branco do modelo aprovado): grátis, todo jogador tem.</summary>
        public const string Original = "branco";
        /// <summary>Preço de cada cor (Reelo Coins).</summary>
        public const int Preco = 100;
        /// <summary>Oferta da Reelo Pipas (Catalogo.Item.oferta) e prefixo do id do cartão.</summary>
        public const string Oferta = "cor_carretel";
        /// <summary>Nível do cartão: a carretilha (4) é o carretel novo na vitrine e na pose aprovada "carretel_novo" da loja.</summary>
        public const int NivelCartao = 4;

        /// <summary>As 8 cores (a paleta do jogo: as cores da bike/skate e da UI Pipaverso).</summary>
        public static readonly List<Cor> Todas = new List<Cor>
        {
            C(Original, "Branco", new Color32(235, 235, 230, 255)),   // (só o cartão; o carretel fica com a cor do próprio material)
            C("preto", "Preto", new Color32(34, 34, 38, 255)),
            C("vermelho", "Vermelho", new Color32(200, 35, 30, 255)),
            C("azul", "Azul", new Color32(30, 90, 200, 255)),
            C("amarelo", "Amarelo", new Color32(245, 194, 27, 255)),
            C("verde", "Verde", new Color32(46, 158, 72, 255)),
            C("laranja", "Laranja", new Color32(255, 138, 42, 255)),   // o laranja Pipaverso (#ff9d45) um pouco mais forte no plástico
            C("rosa", "Rosa", new Color32(240, 106, 168, 255)),
        };

        static Cor C(string id, string nome, Color c) => new Cor { id = id, nome = nome, cor = c };

        public static Cor De(string id) => Todas.Find(c => c.id == (string.IsNullOrEmpty(id) ? Original : id));

        /// <summary>Cor equipada (nunca vazia: save antigo ou id desconhecido = a de fábrica).</summary>
        public static string Equipada(EstadoEquipamento e) => e == null || De(e.corCarretel) == null ? Original : e.corCarretel;

        /// <summary>O jogador tem a cor? A de fábrica sempre.</summary>
        public static bool Tem(EstadoEquipamento e, string id) =>
            id == Original || (e != null && e.coresCarretel != null && e.coresCarretel.Contains(id));

        /// <summary>Já comprou alguma cor (a bag mostra as cores só a partir daí).</summary>
        public static bool TemAlguma(EstadoEquipamento e) => e != null && e.coresCarretel != null && e.coresCarretel.Count > 0;

        /// <summary>Compra a cor (desconta de <paramref name="coins"/>) e já equipa. Falso com o motivo em <paramref name="msg"/>.</summary>
        public static bool Comprar(EstadoEquipamento e, string id, ref int coins, out string msg)
        {
            var c = De(id);
            if (e == null || c == null) { msg = "Cor desconhecida."; return false; }
            if (Tem(e, id)) { msg = $"O carretel {c.nome.ToLower()} já é seu."; return false; }
            if (coins < Preco) { msg = $"Faltam {Preco - coins} Reelo Coins."; return false; }
            coins -= Preco;
            e.coresCarretel ??= new List<string>();
            e.coresCarretel.Add(id);
            e.corCarretel = id;
            msg = $"Carretel {c.nome.ToLower()} comprado e equipado: é ele que vai na sua mão.";
            return true;
        }

        /// <summary>Equipa uma cor que o jogador tem.</summary>
        public static bool Equipar(EstadoEquipamento e, string id, out string msg)
        {
            var c = De(id);
            if (e == null || c == null) { msg = "Cor desconhecida."; return false; }
            if (!Tem(e, id)) { msg = $"Compre o carretel {c.nome.ToLower()} primeiro."; return false; }
            e.corCarretel = id;
            msg = $"Carretel {c.nome.ToLower()} equipado.";
            return true;
        }

        /// <summary>Submalha do plástico do carretel novo (material "carretel_plastico_branco" do FBX aprovado).</summary>
        static bool EhPlastico(Material m) => m != null && m.name.StartsWith("carretel_plastico");

        /// <summary>
        /// Pinta o plástico do carretel novo na cor <paramref name="id"/> (a de fábrica volta à cor do próprio material). Só mexe no
        /// bloco de propriedades da submalha do plástico: as outras submalhas (linha tingida pelo nível, borda, rótulo) ficam intactas.
        /// </summary>
        public static void Pintar(GameObject g, string id)
        {
            if (g == null) return;
            var c = De(id);
            bool original = c == null || c.id == Original;
            var bloco = new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!EhPlastico(mats[i])) continue;
                    var cor = original ? (mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color) : c.cor;
                    r.GetPropertyBlock(bloco, i);
                    bloco.SetColor("_BaseColor", cor); bloco.SetColor("baseColorFactor", cor);
                    r.SetPropertyBlock(bloco, i);
                }
            }
        }
    }
}

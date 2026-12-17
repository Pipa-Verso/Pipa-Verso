using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// BAÚ DO QUARTO = INVENTÁRIO COMPLETO (02/12/2026, lote 01/12, item 4). Eduardo: "No quarto dele precisa ter um baú também que vai
    /// ser o inventário completo onde ele vai poder guardar itens lá quando o inventário da mochila estiver cheio ou simplesmente ele
    /// querer guardar qualquer item lá" e, sobre o espaço, "Inventário completo" (sem limite: <see cref="Equip.BauSemLimite"/>).
    /// <list type="bullet">
    /// <item>A mesma tela da bag/lojas (Inventario modo "bau"), com abas por categoria como na loja: Pipas · Peças e linhas · Roupas ·
    ///   Bonés · Mochilas. Cada cartão diz "no baú" ou "na bag" e o botão "Para o baú" / "Para a bag" vale para todos.</item>
    /// <item>Equipamento de pipa: <see cref="ItemEq.local"/> (como antes). Roupas, peças do avatar, bonés e mochilas:
    ///   <see cref="EstadoEquipamento.objetosNoBau"/> — o que está no baú some da bag; o que está vestido não vai para o baú.</item>
    /// <item>Não entram (não são objeto que ocupa espaço, o jogo já trata como coleção): manobras, skins de pipa, cores do carretel,
    ///   visual da barbearia; bike e skate têm a garagem.</item>
    /// </list>
    /// </summary>
    public partial class Inventario
    {
        static readonly string[] AbasBau = { "b_pipas", "b_pecas", "b_roupas", "b_bones", "b_bags" };
        static readonly string[] NomesAbasBau = { "Pipas", "Peças e linhas", "Roupas", "Bonés", "Mochilas" };
        readonly List<Button> botoesAbaBau = new List<Button>();

        const string TituloBau = "Baú do quarto";
        const string MensagemBau = "Guarde aqui qualquer item, o baú não tem limite. O que está vestido ou equipado fica com você.";

        void CriarAbasBau()
        {
            for (int i = 0; i < AbasBau.Length; i++)
            {
                string a = AbasBau[i];
                var b = Pv.Botao(painel, "abaBau_" + a, NomesAbasBau[i], Pv.Papel, () =>
                {
                    aba = a; selecionado = null; ultimaMsg = null;
                    Redesenhar(); rolar.verticalNormalizedPosition = 1f;
                }, 140, 34, 15);
                b.gameObject.SetActive(false);
                botoesAbaBau.Add(b);
            }
        }

        /// <summary>Abas do baú logo abaixo do título (só no baú). Devolve se apareceram.</summary>
        bool PosicionarAbasBau(float topo)
        {
            bool bau = modoLoja == "bau";
            for (int i = 0; i < botoesAbaBau.Count; i++)
            {
                var b = botoesAbaBau[i];
                b.gameObject.SetActive(bau);
                if (!bau) continue;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 148, topo - 2), new Vector2(140, 34));   // 08/12/2026 (pente fino de design): vão 6 → 8, como nas abas das lojas
                ((Image)b.targetGraphic).color = AbasBau[i] == aba ? Pv.Amarelo : Pv.Papel;
            }
            return bau;
        }

        void AtualizarAbasBau()
        {
            for (int i = 0; i < botoesAbaBau.Count; i++) ((Image)botoesAbaBau[i].targetGraphic).color = AbasBau[i] == aba ? Pv.Amarelo : Pv.Papel;
        }

        /// <summary>Objeto do catálogo que pode ir para o baú (roupa, peça do avatar, boné/chapéu, mochila).</summary>
        static bool ObjetoGuardavel(Catalogo.Item it) => it != null && (it.tipo == "roupa" || it.tipo == "peca" || it.tipo == "bone" || it.tipo == "bag");

        static bool EhChapeu(Catalogo.Item it) => it.tipo == "bone" || (it.tipo == "peca" && it.parte == "Hat");

        /// <summary>Cartões da aba atual do baú: o que está na bag e o que está no baú, juntos.</summary>
        List<Catalogo.Item> ItensDoBau()
        {
            var l = new List<Catalogo.Item>();
            if (aba == "b_pipas" || aba == "b_pecas")
            {
                bool pipas = aba == "b_pipas";
                foreach (var local in new[] { "bag", "bau" })
                    foreach (var e in OrdenarEq(Equip.Soltos(Eq, local)))
                        if ((e.tipo == "pipa") == pipas) l.Add(CartaoEq(e));
                return l;
            }
            foreach (var it in Catalogo.Itens)
            {
                if (!ObjetoGuardavel(it) || !estado.Tem(it.id)) continue;
                bool chapeu = EhChapeu(it);
                bool naAba = aba == "b_bones" ? chapeu : aba == "b_bags" ? it.tipo == "bag" : (it.tipo == "roupa" || it.tipo == "peca") && !chapeu;
                if (naAba) l.Add(it);
            }
            return l;
        }

        /// <summary>Detalhe de um objeto (roupa, boné, mochila) no baú: passar entre a bag e o baú.</summary>
        void DetalheObjetoBau(Catalogo.Item it)
        {
            bool noBau = Equip.ObjetoNoBau(Eq, it.id);
            bool emUso = Equipado(it);
            estadoSel.text = emUso ? "Vestido: fica com você" : noBau ? "No baú do quarto" : "Na sua bag";
            estadoSel.color = emUso ? Pv.VerdeTexto : Pv.Tinta;
            if (!ObjetoGuardavel(it)) { acao.gameObject.SetActive(false); return; }
            Botao1(noBau ? "Para a bag" : "Para o baú", Pv.Verde, noBau || !emUso, () => Fazer(() =>
                Equip.MoverObjeto(Eq, it.id, noBau ? "bag" : "bau", emUso, out var m)
                    ? (true, noBau ? $"{it.nome} foi para a bag." : $"{it.nome} guardado no baú.")
                    : (false, m)));
        }
    }
}

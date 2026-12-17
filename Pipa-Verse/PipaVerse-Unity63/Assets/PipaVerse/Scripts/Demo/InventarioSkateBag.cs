using System.Collections.Generic;
using PipaVerse.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Skate na bag (02/12/2026, item 14, Eduardo: "depois q pega o skate quero q ele fique na bag ou ficar ali tipo na rodinha de
    /// skil quando to a pé pra eu selecionar ele pra poder equipar"). Pegou o skate do jogador (Z) = ele vai para a bag: aparece um
    /// cartão "Meu skate" nos Itens, com a estampa, as cores e as peças dele na prévia, e o botão "Equipar" tira o skate da bag e o
    /// jogador já sobe (o Jogo faz: JogoSkate.EquiparSkateDaBag). O mesmo skate também fica na roda a pé (JogoManobras, modo "ape").
    /// </summary>
    public partial class Inventario
    {
        /// <summary>Oferta do cartão do skate guardado na bag.</summary>
        const string OfertaSkateBag = "sk_bag";
        /// <summary>O skate do jogador está na bag (o Jogo responde).</summary>
        public System.Func<bool> skateNaBag;
        /// <summary>Equipar o skate da bag: sai da bag e o jogador sobe nele (o Jogo faz).</summary>
        public System.Func<(bool ok, string msg)> equiparSkate;

        /// <summary>Cartão "Meu skate" nos Itens da bag, só enquanto ele está guardado nela.</summary>
        void CartaoSkateNaBag(List<Catalogo.Item> l)
        {
            if (skateNaBag == null || !skateNaBag()) return;
            l.Add(new Catalogo.Item { id = OfertaSkateBag + "_" + VisualSkate(), oferta = OfertaSkateBag, tipo = "skate", eqTipo = VisualSkate(), nome = "Meu skate",
                descricao = "Seu skate, com a estampa, as cores e as peças dele. Equipar: ele sai da bag e você já sobe." + (Entrada.ModoToque ? "" : " Também dá para equipar a pé pela tecla dele na roda em cima do minimapa.") });
        }

        /// <summary>Detalhe do cartão: "Equipar" (fecha a bag e o jogador sobe no skate).</summary>
        void DetalheSkateBag(Catalogo.Item it)
        {
            estadoSel.text = "Na sua bag"; estadoSel.color = Pv.Tinta;
            Botao1("Equipar", Pv.Verde, equiparSkate != null, () =>
            {
                var (ok, msg) = equiparSkate();
                mensagem.text = msg; ultimaMsg = msg;
                if (ok) Fechar(); else Redesenhar();
            });
        }
    }
}

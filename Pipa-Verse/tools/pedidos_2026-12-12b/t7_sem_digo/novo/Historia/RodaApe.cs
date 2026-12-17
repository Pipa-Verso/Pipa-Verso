using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// O que vai na roda a pé (02/12/2026; a roda é a MESMA barra das manobras no modo "ape", JogoManobras.cs; vagas em
    /// estado.vagasApe). Item 14: "skate" = equipar o skate guardado na bag. Item 08 (Eduardo: "cade as habilidade de quando ta ape?
    /// tinha q ter as cenas de provocaçao e nao tem nehuma, como as dancinhas, mostrar lingua e tal que nem tem em outros jogos"):
    /// as 8 provocações do lote 1, de graça. Cada uma toca o clipe <c>Resources/AnimacoesJogadorGenies/&lt;id&gt;</c> (o mesmo nome do
    /// id, feito à mão no Blender e aprovado pelo Eduardo), carregado no avatar do jogador junto com os outros clipes aprovados
    /// (AvatarJogador → Personagem). Enquanto o clipe não existir, a provocação NÃO aparece na roda nem na bag (<see cref="Disponivel"/>).
    /// Ícone: Resources/Manobras/ape_&lt;id&gt;.png (BarraManobras.Icone("ape", id)).
    /// </summary>
    public static class RodaApe
    {
        /// <summary>Id do skate guardado na bag (item 14).</summary>
        public const string SKATE = "skate";
        /// <summary>Prefixo dos ids e dos clipes das provocações.</summary>
        public const string PREFIXO_PROV = "prov_";
        /// <summary>Pasta (Resources) dos clipes do avatar do jogador.</summary>
        public const string PASTA_CLIPES = "AnimacoesJogadorGenies/";

        public static readonly Manobra SkateNaRoda = new Manobra { id = SKATE, nome = "Equipar skate", descricao = "Seu skate guardado na bag." };

        /// <summary>Lote 1 das provocações (02/12/2026), na ordem da proposta. id = nome do clipe.</summary>
        public static readonly List<Manobra> Provocacoes = new List<Manobra>
        {
            P("prov_lingua", "Língua de fora", "Polegares nas têmporas, dedos abanando (orelhas de burro), tronco para a frente e a língua para fora."),
            P("prov_passinho", "Passinho", "Passinho de favela: pés alternando ponta e calcanhar, joelhos soltos, braços e ombros no ritmo."),
            P("prov_vem", "Vem!", "Chama para o desafio: palma para cima, dedos puxando duas vezes, queixo levantado."),
            P("prov_rir_apontando", "Rir apontando", "Aponta com o braço direito, a outra mão na barriga, tronco curvando de tanto rir."),
            P("prov_bater_peito", "Bater no peito", "Dois tapas no peito e os braços abertos: \"e aí?\"."),
            P("prov_nem_ai", "Tô nem aí", "Dá de ombros com as mãos abertas, cabeça de lado, vira o rosto."),
            P("prov_sambinha", "Sambinha", "Samba no pé curto, os braços acompanhando."),
            P("prov_cade", "Cadê?", "Mão em pala na testa procurando longe, depois olha para o outro e ri."),
        };

        static Manobra P(string id, string nome, string desc) =>
            new Manobra { id = id, nome = nome, apelido = "Provocação", terreno = "a pé", categoria = "gratuita", descricao = desc, animacao = id };

        public static bool EhProvocacao(string id) => !string.IsNullOrEmpty(id) && id.StartsWith(PREFIXO_PROV) && Provocacoes.Exists(m => m.id == id);

        static readonly Dictionary<string, bool> temClipe = new Dictionary<string, bool>();

        /// <summary>A provocação tem o clipe aprovado no projeto (Resources/AnimacoesJogadorGenies/&lt;id&gt;). Sem ele, fica escondida.</summary>
        public static bool Disponivel(string id)
        {
            if (!EhProvocacao(id)) return false;
            if (!temClipe.TryGetValue(id, out bool tem))
            {
                tem = Resources.Load<AnimationClip>(PASTA_CLIPES + id) != null;
                temClipe[id] = tem;
            }
            return tem;
        }

        /// <summary>Provocações com clipe, na ordem do catálogo (a lista é preenchida, não recriada).</summary>
        public static void Disponiveis(List<string> destino)
        {
            foreach (var m in Provocacoes) if (Disponivel(m.id)) destino.Add(m.id);
        }

        /// <summary>Há pelo menos uma provocação com clipe.</summary>
        public static bool AlgumaDisponivel()
        {
            foreach (var m in Provocacoes) if (Disponivel(m.id)) return true;
            return false;
        }

        /// <summary>Dados do item da roda a pé (skate ou provocação com clipe); null se não serve.</summary>
        public static Manobra De(string id)
        {
            if (id == SKATE) return SkateNaRoda;
            return Disponivel(id) ? Provocacoes.Find(m => m.id == id) : null;
        }

        /// <summary>Põe uma provocação numa tecla da roda a pé (tira de outra tecla, se estava). Grátis.</summary>
        public static bool Equipar(List<string> vagas, string id, int vaga, out string msg)
        {
            while (vagas.Count < PipaVerse.UI.BarraManobras.VAGAS) vagas.Add("");
            if (!Disponivel(id)) { msg = "Essa provocação ainda não está pronta."; return false; }
            if (vaga < 0 || vaga >= vagas.Count) { msg = "Tecla inválida."; return false; }
            int ja = vagas.IndexOf(id); if (ja >= 0) vagas[ja] = "";
            vagas[vaga] = id;
            msg = "";
            return true;
        }

        /// <summary>Tira um item da roda a pé (continua disponível).</summary>
        public static bool Desequipar(List<string> vagas, string id, out string msg)
        {
            int v = vagas.IndexOf(id);
            if (v < 0) { msg = "Não está em nenhuma tecla."; return false; }
            vagas[v] = "";
            msg = "";
            return true;
        }
    }
}

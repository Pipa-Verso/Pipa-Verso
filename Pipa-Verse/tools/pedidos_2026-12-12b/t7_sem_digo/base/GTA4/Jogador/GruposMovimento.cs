using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-01 — Grupos de movimento com "fallback". Origem: GTA IV common\data\moveblend.dat: cada MOVEMENT_GROUP aponta para
    // um FALLBACK_GROUP (1 nível só). Ex.: move_m@* e move_gng@* → move_m@generic; move_crouch → move_combat_strafe_c;
    // move_combat_strafe → move_player; armas brancas → move_melee. Sem reserva completa o personagem "não inclina nas curvas".
    // JOG-02 — Variedade automática: blocos SIMILAR_ANIMS (10 blocos de 3–5 estilos) sorteados ao criar o pedestre.
    // Aqui o "clipe" é o NOME do clipe/pose do sistema de poses do Pipa (Personagem/PoseCalculada), não um Animator.
    [Serializable]
    public class GrupoMovimento
    {
        public string nome = "move_generico";
        [Tooltip("Grupo reserva (1 nível, como no moveblend.dat). Vazio = sem reserva.")]
        public string reserva = "";
        [Tooltip("Ação → clipe (ex.: parado, andar, trotar, correr, sprint, virar_esq, virar_dir, inclinar_esq, inclinar_dir).")]
        public List<AcaoClipe> clipes = new List<AcaoClipe>();
    }

    [Serializable]
    public struct AcaoClipe { public string acao; public string clipe; public AcaoClipe(string a, string c) { acao = a; clipe = c; } }

    [Serializable]
    public class FamiliaEstilo
    {
        [Tooltip("Nome do bloco SIMILAR_ANIMS (ex.: jovem, idoso, trabalhador, mulher_casual).")]
        public string nome;
        [Tooltip("Grupos intercambiáveis (3–5 no GTA IV).")]
        public List<string> grupos = new List<string>();
    }

    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Grupos de Movimento", fileName = "GruposMovimento")]
    public class GruposMovimento : ScriptableObject
    {
        public List<GrupoMovimento> grupos = new List<GrupoMovimento>
        {
            // base (equivale ao move_m@generic / move_player): os clipes que o Pipa já tem aprovados entram aqui no Inspector
            new GrupoMovimento { nome = "move_generico", reserva = "" },
            new GrupoMovimento { nome = "move_malandro", reserva = "move_generico" },
            new GrupoMovimento { nome = "move_idoso", reserva = "move_generico" },
            new GrupoMovimento { nome = "move_crianca", reserva = "move_generico" },
            new GrupoMovimento { nome = "move_policial", reserva = "move_generico" },
            new GrupoMovimento { nome = "move_agachado", reserva = "move_generico" },   // move_crouch → strafe → player
            new GrupoMovimento { nome = "move_briga", reserva = "move_generico" },      // armas brancas → move_melee
        };

        [Tooltip("JOG-02: blocos SIMILAR_ANIMS (estilos que podem ser trocados entre si).")]
        public List<FamiliaEstilo> familias = new List<FamiliaEstilo>
        {
            new FamiliaEstilo { nome = "jovem", grupos = new List<string> { "move_malandro" } },
            new FamiliaEstilo { nome = "idoso", grupos = new List<string> { "move_idoso" } },
            new FamiliaEstilo { nome = "trabalhador", grupos = new List<string> { "move_generico" } },
        };

        [Tooltip("JOG-02: chance de trocar pelo outro estilo da mesma família (o GTA só troca se o outro já está carregado).")]
        [Range(0, 1)] public float chanceVariar = 0.5f;

        Dictionary<string, GrupoMovimento> indice;

        GrupoMovimento Grupo(string nome)
        {
            if (indice == null || indice.Count != grupos.Count) { indice = new Dictionary<string, GrupoMovimento>(); foreach (var g in grupos) indice[g.nome] = g; }
            return nome != null && indice.TryGetValue(nome, out var r) ? r : null;
        }

        static string Procurar(GrupoMovimento g, string acao)
        {
            if (g == null) return null;
            foreach (var c in g.clipes) if (c.acao == acao && !string.IsNullOrEmpty(c.clipe)) return c.clipe;
            return null;
        }

        /// <summary>
        /// JOG-01 — Clipe para a ação no grupo; se faltar, pega do grupo reserva (1 nível, como o moveblend.dat).
        /// Último recurso: o grupo "move_generico". Devolve null se ninguém tiver.
        /// </summary>
        public string Resolver(string grupo, string acao)
        {
            var g = Grupo(grupo);
            return Procurar(g, acao) ?? Procurar(Grupo(g != null ? g.reserva : null), acao) ?? Procurar(Grupo("move_generico"), acao);
        }

        /// <summary>
        /// JOG-02 — Sorteia o estilo do morador dentro da família, de forma DETERMINÍSTICA pela ficha (id): o mesmo morador anda
        /// sempre do mesmo jeito ao reaparecer. Guarde o resultado na ficha do VidaNpc.
        /// </summary>
        public string SortearEstilo(string familia, int idMorador)
        {
            FamiliaEstilo f = null;
            foreach (var x in familias) if (x.nome == familia) { f = x; break; }
            if (f == null || f.grupos.Count == 0) return "move_generico";
            var rnd = new System.Random(unchecked(idMorador * 7919 + familia.GetHashCode()));
            if (f.grupos.Count == 1 || rnd.NextDouble() > chanceVariar) return f.grupos[0];
            return f.grupos[rnd.Next(f.grupos.Count)];
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Exceções à mão por morador (ex.: o gari é comerciante/trabalhador, a turma da laje é gangue). Asset em Resources/GTA4/TabelaPersonalidades.
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Tabela de personalidades", fileName = "TabelaPersonalidades")]
    public class TabelaPersonalidades : ScriptableObject
    {
        [Serializable] public class Excecao
        {
            public string slug;
            public bool trocarArquetipo; public ArquetipoNpc arquetipo;
            public bool trocarGrupo; public GrupoPed grupo;
            public Habitos habitosExtras; public ReacaoCrime reacaoExtra;
        }
        public List<Excecao> excecoes = new List<Excecao>();

        static TabelaPersonalidades atual; static bool procurou;
        public static void Aplicar(Personalidade p)
        {
            if (!procurou) { procurou = true; atual = Resources.Load<TabelaPersonalidades>("GTA4/TabelaPersonalidades"); }
            if (atual == null || p == null) return;
            foreach (var e in atual.excecoes)
            {
                if (e == null || e.slug != p.slug) continue;
                if (e.trocarArquetipo) p.arquetipo = e.arquetipo;
                if (e.trocarGrupo) p.grupo = e.grupo;
                p.habitos |= e.habitosExtras; p.reacaoCrime |= e.reacaoExtra;
            }
        }
    }
}

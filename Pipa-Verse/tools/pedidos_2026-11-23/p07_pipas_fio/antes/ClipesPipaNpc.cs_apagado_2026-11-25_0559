using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 25/11/2026 (P04_PELE_BRACO, lei 4 do CLAUDE.md: nenhum membro entra no corpo): os NPCs que empinam usam CÓPIAS dos clipes e
    /// da pose de empinar com o braço esquerdo mais aberto ("pipa_parado_npc", "puxar_linha_npc", "pose_empinar_lados_npc"); o
    /// jogador (Jogador.cs, DigoNovoVisual) continua com os originais aprovados, intactos. Medido: com o braço do clipe original
    /// (abdução 14°) a pele do braço entrava até 11,6 mm no tronco na entrada da puxada e 4,1 mm com o clipe puro.
    /// <see cref="Ativo"/> desligado volta aos originais (para a foto antes × depois na mesma rodada).
    /// </summary>
    public static class ClipesPipaNpc
    {
        /// <summary>Liga as cópias de NPC (padrão: ligado).</summary>
        public static bool Ativo = true;
        public const string Sufixo = "_npc";
        static readonly Dictionary<string, bool> temPose = new Dictionary<string, bool>();

        /// <summary>Nome da pose calculada para um NPC: a cópia "_npc" quando existe em Resources, senão a original.</summary>
        public static string Pose(string nome)
        {
            if (!Ativo || string.IsNullOrEmpty(nome)) return nome;
            if (!temPose.TryGetValue(nome, out var t)) { t = Resources.Load<TextAsset>(nome + Sufixo) != null; temPose[nome] = t; }
            return t ? nome + Sufixo : nome;
        }
    }
}

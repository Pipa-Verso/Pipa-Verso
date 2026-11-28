using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 26/11/2026 (P04 SOLA DO APOIO, LEI "nada entra em nada"): último passo do quadro para a sola dos NPCs humanos.
    /// O PesNoChaoNpc (10050) põe o pé de apoio no chão, mas há quem escreva a pose DEPOIS dele: o TocadorPES da pelada (20500, põe o
    /// quadril do clipe do PES) e o limitador de juntas LimitePernasNpc (20600). Medido em 26/11 (sola_apoio_v3antes_vila*.csv): os 6 da
    /// pelada com o pé de apoio a −12…−30 mm, com e sem o limitador. Aqui, depois de todos, o PesNoChaoNpc confere os pontos da sola na pose
    /// final e, se algum ficou abaixo do chão, SOBE o quadril o que falta (nunca desce; nenhuma junta gira). Quem cria: PesNoChaoNpc.Usar.
    /// </summary>
    [DefaultExecutionOrder(20700)]
    public class SolaDepoisDeTudo : MonoBehaviour
    {
        /// <summary>O ajuste de pés deste morador.</summary>
        [System.NonSerialized] public PesNoChaoNpc pes;

        void LateUpdate()
        {
            if (pes != null && pes.isActiveAndEnabled) pes.SubirSeEntrou();
        }
    }
}

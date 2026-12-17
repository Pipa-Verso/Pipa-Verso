using UnityEngine;

namespace PipaVerse
{
    /// <summary>25/11/2026 (P04 FIX4): LEI do tornozelo (−35…+20°) no JOGADOR DEPOIS da pose calculada (PoseCalculadaGenies, 20000), que reescreve
    /// os ossos depois do PesNoChao (10001) e apagava o limite. Só chama PesNoChao.LimitarTornozelos (gira só o pé, o mínimo).</summary>
    [DefaultExecutionOrder(20100)]
    public class LimiteTornozeloJogador : MonoBehaviour
    {
        public PesNoChao pes;
        void LateUpdate() { if (pes != null && pes.isActiveAndEnabled) pes.LimitarTornozelos(); }
    }
}

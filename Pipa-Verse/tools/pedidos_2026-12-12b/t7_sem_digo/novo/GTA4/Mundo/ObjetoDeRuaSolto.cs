using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Passo de física de um <see cref="ObjetoDeRua"/> JÁ SOLTO (06/11/2026, agente KK, 60 fps). Antes o FixedUpdate ficava no próprio
    /// ObjetoDeRua: os ~990 objetos da rua (quase todos parados, cinemáticos) eram chamados a cada passo de física só para sair na primeira
    /// linha — 0,55 ms por quadro de chamadas vazias. Agora este componente é colocado no objeto no instante em que ele solta (Soltar ou
    /// dobradiça) e faz exatamente o mesmo passo (obstáculo do NavMesh ao parar, flutuação na água). Parado, ninguém é chamado.
    /// </summary>
    [DisallowMultipleComponent]
    public class ObjetoDeRuaSolto : MonoBehaviour
    {
        /// <summary>O objeto de rua deste GameObject.</summary>
        [System.NonSerialized] public ObjetoDeRua dono;

        void FixedUpdate()
        {
            if (dono == null) { dono = GetComponent<ObjetoDeRua>(); if (dono == null) { enabled = false; return; } }
            if (dono.enabled) dono.PassoFisico();   // como antes: o FixedUpdate só rodava com o ObjetoDeRua ligado
        }
    }
}

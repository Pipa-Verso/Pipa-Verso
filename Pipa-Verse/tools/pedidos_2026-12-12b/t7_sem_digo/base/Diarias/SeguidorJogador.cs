using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse.Diarias
{
    /// <summary>
    /// Missão diária (sábado, o Lucas): personagem que acompanha o jogador pela malha de navegação até a casa da Dona Cida.
    /// Anda atrás dele, corre se ficou longe, espera parado quando o jogador para e, se ficar preso (longe demais, sem caminho),
    /// reaparece perto do jogador — a Bíblia pede que o acompanhamento possa ser retomado sem perder a missão.
    /// </summary>
    [RequireComponent(typeof(PersonagemMovel))]
    public class SeguidorJogador : MonoBehaviour
    {
        public Transform alvo;
        const float PERTO = 1.8f, ANDAR_ATE = 6f, PERDIDO = 30f;
        PersonagemMovel movel;
        float proxima;

        void Awake() => movel = GetComponent<PersonagemMovel>();

        void Update()
        {
            if (alvo == null || movel == null || movel.agente == null) return;
            if (Time.time < proxima) return;
            proxima = Time.time + 0.3f;
            var a = alvo.position;
            float d = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(transform.position.x, 0f, transform.position.z));
            if (d > PERDIDO || (!movel.agente.isOnNavMesh && d > PERTO))
            {
                // ficou preso: volta para perto do jogador, atrás dele
                var atras = a - alvo.forward * 1.6f;
                if (UnityEngine.AI.NavMesh.SamplePosition(atras, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    if (movel.agente.isOnNavMesh) movel.agente.Warp(h.position); else transform.position = h.position;
                }
                return;
            }
            if (d <= PERTO) { if (movel.Andando) movel.Parar(); movel.OlharPara(a); return; }
            movel.Ir(a - (a - transform.position).normalized * 1.2f, d > ANDAR_ATE ? 4.5f : 1.6f);
        }
    }
}

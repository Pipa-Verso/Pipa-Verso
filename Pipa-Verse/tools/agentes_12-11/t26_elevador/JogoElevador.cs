using UnityEngine;

namespace PipaVerse
{
    public partial class Jogo
    {
        /// <summary>
        /// 12/11/2026 (Eduardo, vídeo Elevador.mp4: "aperto E, não precisa ter que entrar… já aparece em cima lá no prédio, saindo
        /// aqui, aí libera… não precisa de toda uma animação, corta pra cima do prédio"): corte rápido do elevador das torres.
        /// Usa a mesma transição das lojas (escurece 0,28 s, dois quadros no escuro, clareia 0,32 s ≈ 0,65 s no total): no escuro o
        /// jogador vai para <paramref name="pes"/>, virado para <paramref name="olhar"/>, com a câmera atrás dele olhando para lá.
        /// Montado na bike/skate: o Teleportar desce antes e a bike fica estacionada onde estava (porta do elevador no térreo).
        /// Devolve false se já houver uma transição em andamento (E apertado duas vezes).
        /// </summary>
        public bool CortarPara(Vector3 pes, Vector3 olhar, System.Action depois = null)
        {
            if (emTransicao || jogador == null) return false;
            StartCoroutine(Transicao(() =>
            {
                olhar.y = 0f; olhar = olhar.sqrMagnitude > 1e-6f ? olhar.normalized : Vector3.forward;
                jogador.Teleportar(pes);
                jogador.Virar(Tri.YawDe(olhar));
                if (rig != null) { rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = 0.12f; }
                Physics.SyncTransforms();
                depois?.Invoke();
            }));
            return true;
        }
    }
}

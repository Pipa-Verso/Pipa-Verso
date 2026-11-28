using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// Mantém as juntas na forma do menino/menina durante a animação (29/10/2026). O Animator humanoide devolve os ossos
    /// humanoides à posição do Avatar a cada avaliação (medido no editor: o ombro do menino voltava 3 cm), então depois dele
    /// as juntas que a <see cref="FormaCorpo"/> mexe voltam para a posição certa. Só posição local, só esses ossos; o quadril
    /// (movimento da raiz) e os ossos do rosto não entram.
    /// 05/11/2026 (agente EE, CPU do quadro): o trabalho passou para <see cref="FormaCorpoOssosLote"/>, que repõe os ossos de
    /// TODOS os personagens num job só (Burst) no mesmo ponto do quadro (LateUpdate, ordem −1000). Era um LateUpdate por
    /// personagem (112 na cidade) com ~20 leituras de localPosition cada: 2,2 ms/quadro no editor. A regra é a mesma: o osso
    /// só é regravado quando o Animator o mexeu.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class FormaCorpoOssos : MonoBehaviour
    {
        readonly List<Transform> ossos = new List<Transform>();
        readonly List<Vector3> posicoes = new List<Vector3>();

        /// <summary>Ossos e posições locais a manter (lidos pelo <see cref="FormaCorpoOssosLote"/>).</summary>
        internal List<Transform> Ossos => ossos;
        internal List<Vector3> Posicoes => posicoes;

        /// <summary>Troca a lista (chamado pelo <see cref="AvatarMontado.AplicarCorpo"/> depois de montar o corpo).</summary>
        public void Definir(List<Transform> t, List<Vector3> p)
        {
            ossos.Clear(); posicoes.Clear();
            ossos.AddRange(t); posicoes.AddRange(p);
            enabled = ossos.Count > 0;
            FormaCorpoOssosLote.Mudou();
        }

        void OnEnable() => FormaCorpoOssosLote.Registrar(this);
        void OnDisable() => FormaCorpoOssosLote.Tirar(this);
    }
}

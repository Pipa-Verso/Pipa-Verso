using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// Mantém as juntas na forma do menino/menina durante a animação (29/10/2026). O Animator humanoide devolve os ossos
    /// humanoides à posição do Avatar a cada avaliação (medido no editor: o ombro do menino voltava 3 cm), então depois dele
    /// as juntas que a <see cref="FormaCorpo"/> mexe voltam para a posição certa. Só posição local, só esses ossos; o quadril
    /// (movimento da raiz) e os ossos do rosto não entram.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class FormaCorpoOssos : MonoBehaviour
    {
        readonly List<Transform> ossos = new List<Transform>();
        readonly List<Vector3> posicoes = new List<Vector3>();

        /// <summary>Troca a lista (chamado pelo <see cref="AvatarMontado.AplicarCorpo"/> depois de montar o corpo).</summary>
        public void Definir(List<Transform> t, List<Vector3> p)
        {
            ossos.Clear(); posicoes.Clear();
            ossos.AddRange(t); posicoes.AddRange(p);
            enabled = ossos.Count > 0;
        }

        void LateUpdate()
        {
            // 31/10/2026 (60 fps): só grava quando o Animator mexeu no osso. Os personagens longe são animados a cada 2–4 quadros
            // (LodPersonagens); regravar a mesma posição marcava a hierarquia toda como mudada a cada quadro
            for (int i = 0; i < ossos.Count; i++)
            {
                var o = ossos[i];
                if (o && o.localPosition != posicoes[i]) o.localPosition = posicoes[i];
            }
        }
    }
}

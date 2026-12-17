using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 06/11/2026 (agente WW): relógio do <see cref="ObjetosSetor"/> — varre, no quadro seguinte, as cenas de setor perto que
    /// entraram (o StreamingSetores.CenaMudou chega do OnEnable da cena, ainda integrando). Criado sozinho na primeira cena de
    /// setor; não fica na cena e não tem nada para configurar.
    /// </summary>
    public class ObjetosSetorRelogio : MonoBehaviour
    {
        void Update()
        {
            ObjetosSetor.Processar();
            PecasDaSala.Processar();   // 18/11/2026 (T14): peças das salas Interior_* seguem a sala (liga/desliga)
        }
    }
}

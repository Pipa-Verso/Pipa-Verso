using UnityEngine;
namespace PipaVerse.Demo
{
    /// <summary>
    /// A capa é filha de um suporte. O FBX guarda a rotação de importação (-90 X);
    /// o suporte só encosta no quadril e estica a altura até o pescoço.
    /// Medir a caixa do renderer e forçar escala X/Z apagava esse eixo e virava um bloco preto.
    /// </summary>
    [DefaultExecutionOrder(21010)]
    public class CapaSentada : MonoBehaviour
    {
        Transform quadril, corpo, pescoco;
        public void Configurar(Transform hips, Transform facing, Transform neck)
        {
            quadril = hips; corpo = facing; pescoco = neck;
            LateUpdate();
        }
        void LateUpdate()
        {
            if (quadril == null || corpo == null) return;
            transform.SetPositionAndRotation(quadril.position, Quaternion.LookRotation(corpo.forward, Vector3.up));
            if (pescoco != null)
                transform.localScale = new Vector3(1f, Mathf.Clamp((pescoco.position.y - quadril.position.y + 0.015f) / 0.53f, 0.6f, 1.2f), 1f);
        }
    }
}

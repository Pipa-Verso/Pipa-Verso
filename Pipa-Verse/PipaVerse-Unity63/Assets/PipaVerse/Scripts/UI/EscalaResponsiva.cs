using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Interface que cabe em qualquer tela (navegador em janela estreita,
    /// celular deitado): abaixo de 16:9 a escala segue a largura, acima segue a altura.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class EscalaResponsiva : MonoBehaviour
    {
        CanvasScaler cs;
        void Awake() => cs = GetComponent<CanvasScaler>();
        void Update()
        {
            float aspecto = Screen.width / Mathf.Max(1f, (float)Screen.height);
            cs.matchWidthOrHeight = aspecto < 16f / 9f ? 0f : 1f;
        }
    }
}

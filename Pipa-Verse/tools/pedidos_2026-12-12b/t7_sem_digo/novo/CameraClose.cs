using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Câmera de perto num objeto da cena (missão 2.4: a Bia regulando o nó do cabresto da pipa no chão). Enquanto <see cref="alvo"/>
    /// existe, a câmera do jogo vai em 0,4 s para <see cref="de"/> olhando <see cref="olharPara"/>; com uma fala aberta (<see cref="pausa"/>)
    /// ela solta para a câmera de conversa. Roda no LateUpdate, depois da câmera do jogo.
    /// </summary>
    public class CameraClose : MonoBehaviour
    {
        public Transform alvo;
        public Vector3 de, olharPara;
        public System.Func<bool> pausa;
        float t;
        Vector3 iniPos; Quaternion iniRot;
        Transform ultimo;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (alvo == null || cam == null || (pausa != null && pausa())) { ultimo = null; return; }
            if (ultimo != alvo) { ultimo = alvo; t = 0f; iniPos = cam.transform.position; iniRot = cam.transform.rotation; }
            t = Mathf.Min(1f, t + Time.deltaTime / 0.4f);
            float k = t * t * (3f - 2f * t);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(iniPos, de, k), Quaternion.Slerp(iniRot, Quaternion.LookRotation(olharPara - de, Vector3.up), k));
        }
    }
}

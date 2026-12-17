using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Anel com a foto da cidade no horizonte (mesma lógica de buildSkyline no
    /// jogo Three.js): acompanha a câmera no plano do chão, sem névoa, e é
    /// desenhado antes de tudo (fica sempre atrás do cenário).
    /// </summary>
    [ExecuteAlways]
    public class Panorama : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            transform.position = new Vector3(p.x, transform.position.y, p.z);
        }

        void OnEnable()
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    m.renderQueue = 2450; // logo antes dos opacos terminarem, atrás de tudo que tem profundidade
                    m.DisableKeyword("FOG_LINEAR");
                    m.DisableKeyword("FOG_EXP");
                    m.DisableKeyword("FOG_EXP2");
                }
            }
        }
    }
}

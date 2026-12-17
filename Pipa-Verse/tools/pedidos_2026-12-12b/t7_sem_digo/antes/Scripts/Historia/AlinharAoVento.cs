using UnityEngine;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Pistas do vento da Pracinha da Vila (Capítulo 1, Missão 1.3 da Bíblia Mestra): o varal e a sacola foram modelados
    /// soprando para o +y do Blender (= −z local no Unity); aqui a peça gira para o vento do jogo soprar do mesmo lado.
    /// Vento.direcao: 0 = sopra para −Z, 90 = para leste (+X).
    /// </summary>
    public class AlinharAoVento : MonoBehaviour
    {
        void Start()
        {
            var jogo = FindFirstObjectByType<Jogo>();
            var v = jogo != null ? jogo.VentoAtual : null;
            if (v == null) return;
            var e = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(e.x, v.direcao, e.z);
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace PipaVerse.GTA4.Editor
{
    /// <summary>15/10/2026 (trânsito v2): mede o fluxo do trânsito em Play e grava em Logs/transito_fluxo_*.txt (MedidorFluxoTransito).</summary>
    public static class MenuFluxoTransito
    {
        [MenuItem("Pipa Verse/GTA4/Trânsito/Medir fluxo 60 s")]
        static void Medir60()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Trafego] Medir fluxo: entre em Play na ReeloCity primeiro (a medição roda no jogo)."); return; }
            PipaVerse.MedidorFluxoTransito.Iniciar(60f);
        }

        [MenuItem("Pipa Verse/GTA4/Trânsito/Medir fluxo 5 min")]
        static void Medir300()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Trafego] Medir fluxo: entre em Play na ReeloCity primeiro (a medição roda no jogo)."); return; }
            PipaVerse.MedidorFluxoTransito.Iniciar(300f);
        }
    }
}

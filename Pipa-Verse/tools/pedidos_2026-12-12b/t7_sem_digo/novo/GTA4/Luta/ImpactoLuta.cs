using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// LUT-25: impacto sensorial da luta. Tremor pelo TremorCamera da frente de câmera (CAM-02, stockshake.txt):
    /// soco → "golpe" (0,2 · 6 Hz · 500 ms), uppercut/circular/KO → "pesado" (0,3 · 5 Hz · 1100 ms),
    /// golpe na guarda → "leve" (0,08 · 1 Hz · 400 ms). Vibração do controle pelo rumble do WeaponInfo.xml
    /// (punho/taco 60 ms · 0,23; faca 60 ms · 0,1). Hit-stop: PonteLuta.ParadaNoImpacto.
    /// </summary>
    public static class ImpactoLuta
    {
        public static string perfilSoco = "golpe", perfilForte = "pesado", perfilGuarda = "leve";
        public static bool vibrar = true;

        public static void Tocar(ResultadoLuta r, bool bloqueado, DadosArma arma, float mult = 1f)
        {
            TremorCamera.Disparar(bloqueado ? perfilGuarda : r != null && r.forte ? perfilForte : perfilSoco, mult);
            if (vibrar) VibracaoControle.Vibrar(arma != null ? arma.vibracaoMs : 60f, arma != null ? arma.vibracaoForca : 0.23f);
        }
    }

    /// <summary>LUT-25: rumble do controle por 'ms' (desliga sozinho). Sem controle conectado não faz nada.</summary>
    public class VibracaoControle : MonoBehaviour
    {
        static VibracaoControle inst; float fim = -1f;

        public static void Vibrar(float ms, float forca)
        {
            var pad = Gamepad.current; if (pad == null) return;
            if (inst == null) { var g = new GameObject("VibracaoControle"); g.hideFlags = HideFlags.HideInHierarchy; DontDestroyOnLoad(g); inst = g.AddComponent<VibracaoControle>(); }
            pad.SetMotorSpeeds(forca, forca);
            inst.fim = Time.unscaledTime + ms / 1000f;
        }

        void Update() { if (fim > 0f && Time.unscaledTime > fim) { Gamepad.current?.SetMotorSpeeds(0f, 0f); fim = -1f; } }
        void OnDisable() { Gamepad.current?.SetMotorSpeeds(0f, 0f); }
    }
}

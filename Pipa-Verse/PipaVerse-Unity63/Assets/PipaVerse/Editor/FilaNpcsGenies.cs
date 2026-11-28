#if UNITY_EDITOR && GENIES_PACOTE
using System.IO;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Em Play: gera os moradores Genies (NpcsGenies.Gerar, que salva as definições)
    /// numa fila longe do bairro e fotografa cada um de frente e de costas.
    /// Fotos em tools/artforge/fila/.
    /// </summary>
    public static class FilaNpcsGenies
    {
        public static readonly Vector3 Fila = new Vector3(0f, -400f, 0f); // embaixo do mapa: ninguém vê a fila no céu
        static string Pasta => Path.Combine(ArtForgeNpcs.Pasta, "fila");

        public static void Gerar()
        {
            Directory.CreateDirectory(Pasta);
            // chão neutro para a fila (no alto, fora do mapa)
            if (GameObject.Find("_fila_chao") == null)
            {
                var chao = GameObject.CreatePrimitive(PrimitiveType.Plane);
                chao.name = "_fila_chao"; chao.transform.position = Fila + new Vector3(12f, 0f, 0f); chao.transform.localScale = new Vector3(4f, 1f, 1f);
                var luz = new GameObject("_fila_luz").AddComponent<Light>();
                luz.type = LightType.Directional; luz.intensity = 1.2f; luz.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
            }
            NpcsGenies.Gerar(Fila).Forget();
        }

        public static string Relato() => NpcsGenies.RelatoGeracao;

        /// <summary>
        /// Foto pela câmera do próprio jogo (ScreenCapture): nada de câmera extra nem
        /// RenderTexture em Play — no Vulkan isso deixa o editor preto (LEI de 05/10).
        /// </summary>
        public static void Foto(string nome) =>
            ScreenCapture.CaptureScreenshot(Path.Combine(Pasta, nome + ".png"));

        /// <summary>Põe a fila de avatares já gerados de frente para a câmera do jogo, a ~4 m.</summary>
        public static void FilaNaFrenteDaCamera(int de, int ate)
        {
            var cam = Camera.main; if (cam == null) return;
            var fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var dir = Vector3.Cross(Vector3.up, fwd);
            var centro = cam.transform.position + fwd * 4.5f;
            int n = ate - de;
            for (int i = de; i < ate; i++)
            {
                var go = GameObject.Find("Npc_" + NpcsGenies.Slug(NpcsGenies.Specs[i].nome));
                if (go == null) continue;
                var p = centro + dir * ((i - de) - (n - 1) / 2f) * 0.85f;
                p.y = cam.transform.position.y - 1.5f;
                go.transform.position = p;
                go.transform.rotation = Quaternion.LookRotation(-fwd);
            }
        }
    }
}
#endif

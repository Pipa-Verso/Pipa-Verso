using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Memória de vídeo (09/10/2026): cada avatar Genies guarda a camada de TATUAGENS da pele (_Tattoos do MegaSkin) numa
    /// RenderTexture 512×512×8 com mipmaps — 10,7 MB por avatar, ~1,2 GB com ~118 avatares, e a placa (8 GB, dividida com o editor e
    /// o Blender) passou a avisar "low memory". Nos NPCs essa camada é sempre vazia (lido de volta da GPU: alfa 0 em todos), então
    /// eles passam a usar UMA camada vazia compartilhada de 4×4×8 e a RenderTexture deles é liberada (Release: se o Genies voltar a
    /// usá-la, ela se recria sozinha). O avatar do jogador fica como está (pode ganhar tatuagem na criação de personagem).
    /// </summary>
    public class TatuagensVazias : MonoBehaviour
    {
        static Texture2DArray vazia;
        public static int Liberadas;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("TatuagensVazias.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("TatuagensVazias").AddComponent<TatuagensVazias>();
        }

        static Texture2DArray Vazia()
        {
            if (vazia != null) return vazia;
            vazia = new Texture2DArray(4, 4, 8, TextureFormat.RGBA32, false) { name = "TatuagensVazias", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[16];                       // tudo transparente
            for (int s = 0; s < 8; s++) vazia.SetPixels32(px, s);
            vazia.Apply(false, true);                       // sem cópia na CPU
            return vazia;
        }

        System.Collections.IEnumerator Start()
        {
            var espera = new WaitForSeconds(4f);
            while (true)
            {
                yield return espera;
                foreach (var av in FindObjectsByType<Avatares.AvatarJogador>(FindObjectsSortMode.None))
                {
                    if (av == null || !av.Pronto || av.Raiz == null) continue;
                    if (av.GetComponentInParent<Jogador>() != null || av.Raiz.GetComponentInParent<Jogador>() != null) continue;   // o jogador fica como está
                    foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials)
                        {
                            if (m == null || !m.HasProperty("_Tattoos") || !(m.GetTexture("_Tattoos") is RenderTexture rt)) continue;
                            m.SetTexture("_Tattoos", Vazia());
                            if (rt.IsCreated()) { rt.Release(); Liberadas++; }
                        }
                }
            }
        }
    }
}

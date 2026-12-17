using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Corte por tamanho na tela (12/10/2026, desempenho; o que os jogos grandes fazem): olhando a avenida, a câmera desenhava
    /// 38 milhões de triângulos porque cada porta, janela, arbusto e móvel no fim da rua ia com o detalhe todo, mesmo ocupando
    /// 2 pixels. Cada objeto do cenário sem LOD próprio ganha um LODGroup de um nível só: quando ele fica menor que
    /// <see cref="Altura"/> da altura da tela (≈ 6 px em 1080p; ≈ 20 px em placa fraca) deixa de ser desenhado. Prédios e casas
    /// continuam até longe (são grandes na tela); nada é apagado. Objetos que já têm LOD (árvores, aberturas instanciadas) ficam como estão.
    /// </summary>
    public static class CortePorTamanho
    {
        static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario" };

        public static float Altura => PipaVerse.Demo.MenuInicial.MaquinaFraca ? 0.02f : 0.006f;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Aplicar() => CargaCidade.Sempre("CortePorTamanho.Aplicar", AplicarNaCarga);
        static void AplicarNaCarga()
        {
            var cena = SceneManager.GetActiveScene();
            if (cena.name != "ReeloCity") return;
            float t0 = Time.realtimeSinceStartup, h = Altura;
            int n = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                if (System.Array.IndexOf(Raizes, raiz.name) < 0) continue;
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.GetComponentInParent<LODGroup>(true) != null) continue;
                    var go = r.gameObject;
                    var g = go.AddComponent<LODGroup>();
                    g.fadeMode = LODFadeMode.None;
                    g.SetLODs(new[] { new LOD(h, new Renderer[] { r }) });
                    g.RecalculateBounds();
                    n++;
                }
            }
            Debug.Log($"[CortePorTamanho] {n} objetos com corte abaixo de {h * 100f:F1}% da tela ({(Time.realtimeSinceStartup - t0) * 1000f:F0} ms)");
        }
    }
}

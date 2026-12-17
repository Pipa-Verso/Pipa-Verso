using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 04/11/2026 (agente F, memória): só com o argumento <c>-memoria</c> na linha de comando. Grava o
    /// <see cref="MemoriaRelatorio"/> em pontos fixos: menu (1ª vez e depois de voltar da cidade, 8 s depois de abrir), cidade
    /// 60 s depois de carregar e a cada 240 s enquanto nela. Cada fotografia trava ~1 s (percorre todos os objetos): não ligar
    /// junto com a medição de quadros.
    /// </summary>
    public class MemoriaVigia : MonoBehaviour
    {
        float proxima = -1f;
        int nCidade, nMenu;
        string rotuloProximo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-memoria") < 0) return;
            if (FindFirstObjectByType<MemoriaVigia>() != null) return;
            var go = new GameObject("MemoriaVigia") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<MemoriaVigia>();
        }

        void Awake()
        {
            MemoriaRelatorio.Ligar();
            SceneManager.sceneLoaded += AoCarregar;
            AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() => SceneManager.sceneLoaded -= AoCarregar;

        void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (cena.name == CargaCidade.CENA) { rotuloProximo = "cidade_" + (++nCidade) + "_60s"; proxima = Time.realtimeSinceStartup + 60f; }
            else { rotuloProximo = "menu_" + (++nMenu); proxima = Time.realtimeSinceStartup + 8f; }
        }

        void Update()
        {
            if (proxima < 0f || Time.realtimeSinceStartup < proxima) return;
            MemoriaRelatorio.Gravar(rotuloProximo);
            if (SceneManager.GetActiveScene().name == CargaCidade.CENA)
            {
                rotuloProximo = "cidade_" + nCidade + "_" + Mathf.RoundToInt(Time.realtimeSinceStartup) + "s";
                proxima = Time.realtimeSinceStartup + 240f;
            }
            else proxima = -1f;
        }
    }
}

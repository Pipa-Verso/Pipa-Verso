using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (TAREFA 3): roda a dica da pipa ao olhar para o céu (<see cref="Jogo.PassoDicaPipaCeu"/>) a cada quadro, no
    /// LateUpdate (depois do Jogo.Update, com a câmera e o estado da pipa já do quadro). Prende-se sozinho ao objeto do Jogo quando
    /// a cena carrega — assim nenhum arquivo existente (Jogo.cs, Pipa.cs, HudUI.cs) precisou ser editado.
    /// </summary>
    public class DicaPipaCeuGancho : MonoBehaviour
    {
        Jogo jogo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            Prender();
            SceneManager.sceneLoaded -= AoCarregarCena;
            SceneManager.sceneLoaded += AoCarregarCena;
        }

        static void AoCarregarCena(Scene cena, LoadSceneMode modo) => Prender();

        static void Prender()
        {
            var j = FindFirstObjectByType<Jogo>();
            if (j != null && j.GetComponent<DicaPipaCeuGancho>() == null) j.gameObject.AddComponent<DicaPipaCeuGancho>();
        }

        void Awake() => jogo = GetComponent<Jogo>();

        void LateUpdate()
        {
            if (jogo != null && jogo.isActiveAndEnabled) jogo.PassoDicaPipaCeu();
        }
    }
}

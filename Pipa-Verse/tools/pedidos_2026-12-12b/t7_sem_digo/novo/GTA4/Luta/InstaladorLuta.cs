using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Põe o <see cref="MontagemLuta"/> (04_luta_armas.md, seção 3) na cena ReeloCity em tempo de jogo, sem salvar a cena.
    /// Só cria se ainda não houver um MontagemLuta (um posto à mão na cena tem prioridade). Desligar: InstaladorLuta.Ativo = false.
    /// </summary>
    public static class InstaladorLuta
    {
        /// <summary>Interruptor geral da montagem automática da luta GTA IV.</summary>
        public static bool Ativo = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar;
            SceneManager.sceneLoaded += AoCarregar;
            Criar();
        }

        static void AoCarregar(Scene s, LoadSceneMode m) { if (!PipaVerse.Mundo.CenasSetores.EhSetor(s.name)) Criar(); }   // 06/11 (QQ): cena de setor (streaming) não reinstala

        static void Criar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || Object.FindFirstObjectByType<MontagemLuta>() != null) return;
            new GameObject("LutaGTA4").AddComponent<MontagemLuta>();
        }
    }
}

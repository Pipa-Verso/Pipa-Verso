using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Iniciadores da ReeloCity que rodam UMA vez a cada carga da cidade (04/11/2026, plano de otimização: "recriar sistemas ao
    /// voltar sem duplicar objetos, recompensas ou eventos").
    ///
    /// O [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] da Unity só dispara na 1ª cena aberta: se o jogo abre pelo menu (cena
    /// leve) ou se a cidade é recarregada ("Começar de novo", teste), quem só confia nele não roda de novo — ou roda duas vezes,
    /// quando alguém chama os AfterSceneLoad por reflexão e o sistema também se inscreveu no sceneLoaded.
    /// <see cref="Sempre"/> resolve os dois casos: guarda a ação, roda na carga ativa (se for a cidade) e em toda carga seguinte
    /// da ReeloCity, sempre na mesma ordem em que os sistemas se registraram e no máximo uma vez por carga (pelo handle da cena).
    /// Chamar de novo (reflexão, outro sceneLoaded) não duplica nada.
    /// </summary>
    public static class CargaCidade
    {
        /// <summary>Nome da cena da cidade.</summary>
        public const string CENA = "ReeloCity";

        static readonly Dictionary<string, int> feitoNaCarga = new Dictionary<string, int>();   // chave → handle da carga em que rodou
        static readonly List<KeyValuePair<string, System.Action>> registro = new List<KeyValuePair<string, System.Action>>();
        static bool inscrito;

        /// <summary>Quantas vezes cada chave já rodou nesta sessão (conferência em teste).</summary>
        public static readonly Dictionary<string, int> Rodadas = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            feitoNaCarga.Clear(); registro.Clear(); Rodadas.Clear();
            SceneManager.sceneLoaded -= AoCarregar;
            inscrito = false;
        }

        /// <summary>A cidade é a cena ativa agora?</summary>
        public static bool NaCidade => SceneManager.GetActiveScene().name == CENA;

        /// <summary>
        /// true só na 1ª chamada com esta <paramref name="chave"/> nesta carga da ReeloCity (false fora da cidade ou se já rodou).
        /// </summary>
        public static bool Primeira(string chave)
        {
            var cena = SceneManager.GetActiveScene();
            if (cena.name != CENA) return false;
            if (feitoNaCarga.TryGetValue(chave, out var h) && h == cena.handle) return false;
            feitoNaCarga[chave] = cena.handle;
            Rodadas.TryGetValue(chave, out var n); Rodadas[chave] = n + 1;
            return true;
        }

        /// <summary>
        /// Registra <paramref name="criar"/> para rodar uma vez em cada carga da ReeloCity — já agora, se a cidade estiver ativa.
        /// Chamar de novo com a mesma chave só troca a ação (não duplica nem muda a ordem).
        /// </summary>
        public static void Sempre(string chave, System.Action criar)
        {
            int i = registro.FindIndex(kv => kv.Key == chave);
            if (i >= 0) registro[i] = new KeyValuePair<string, System.Action>(chave, criar);
            else registro.Add(new KeyValuePair<string, System.Action>(chave, criar));
            if (!inscrito) { SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar; inscrito = true; }
            Rodar(chave, criar);
        }

        static void Rodar(string chave, System.Action criar)
        {
            if (!Primeira(chave)) return;
            try { criar(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        static void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (cena.name != CENA) return;
            if (SceneManager.GetActiveScene() != cena) SceneManager.SetActiveScene(cena);
            var copia = registro.ToArray();   // uma ação pode registrar outra
            foreach (var kv in copia) Rodar(kv.Key, kv.Value);
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Monta a frente JOGADOR/CÂMERA/MUNDO (05_jogador_mundo.md) em tempo de jogo na ReeloCity, sem mexer na cena nem em prefab:
    /// põe os componentes na Camera.main (a MESMA câmera — nunca cria outra) e no Jogador quando ele aparecer.
    /// Cada peça tem um interruptor aqui; o que já estiver na cena não é duplicado.
    /// </summary>
    public class MontagemJogadorMundo : MonoBehaviour
    {
        public static bool Ligado = true;
        // câmera
        public static bool Tremor = true, Desfoque = true, Reage = true, Altura = true, Cinema = true, Atravessa = true;
        // mundo
        public static bool Clima = true;
        // jogador (lógica sem pose: seguro ligar; o que muda a velocidade fica desligado no ParametrosMovimento)
        public static bool Movimento = true, Atrib = true, Pegadas = true, Toque = true, Queda = true;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("MontagemJogadorMundo.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (!Ligado || SceneManager.GetActiveScene().name != "ReeloCity" || FindFirstObjectByType<MontagemJogadorMundo>() != null) return;
            new GameObject("GTA4_JogadorMundo").AddComponent<MontagemJogadorMundo>();
        }

        bool camOk, jogOk;

        static T Por<T>(GameObject g) where T : Component => g.GetComponent<T>() ?? g.AddComponent<T>();

        void Update()
        {
            if (!camOk && Camera.main != null)
            {
                var c = Camera.main.gameObject;
                if (Tremor) Por<TremorCamera>(c);
                if (Desfoque) Por<DesfoqueSituacao>(c);
                if (Reage) Por<CameraReage>(c);
                if (Altura) Por<VisaoPorAltura>(c);
                if (Cinema) Por<CameraCinema>(c);
                if (Atravessa && FindFirstObjectByType<MarcadorCameraAtravessa>() == null) gameObject.AddComponent<MarcadorCameraAtravessa>();
                if (Clima && FindFirstObjectByType<ClimaHorario>() == null) gameObject.AddComponent<ClimaHorario>();
                camOk = true;
            }
            if (!jogOk)
            {
                var j = PipaVerse.Jogador.Atual;
                if (j != null)
                {
                    var g = j.gameObject;
                    if (Movimento) Por<AplicadorMovimento>(g);
                    if (Atrib) Por<Atributos>(g);
                    if (Pegadas) Por<PegadasMaterial>(g);
                    if (Toque) Por<ToqueJogadorObjetos>(g);
                    if (Queda) Por<QuedaAltura>(g);
                    jogOk = true;
                }
            }
            if (camOk && jogOk) enabled = false;
        }
    }
}

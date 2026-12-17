using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Percurso de teste do quarto do Prólogo (06/11/2026, agente PP). Com <c>-teste-quarto</c> na linha de comando: no menu leve
    /// aperta "Começar" (sem gravar o save), pula as cutscenes, fica <see cref="NO_QUARTO"/> s no quarto, sai pela porta (a cidade
    /// carrega e o Prólogo continua na calçada), fica <see cref="NA_CIDADE"/> s na cidade e volta ao menu pela pausa (na build
    /// Windows o processo reinicia; o processo novo só registra que chegou ao menu e fecha). Cada fase vira uma linha em
    /// <c>teste_quarto.txt</c> ao lado do executável (cena ativa, hora, memória do Unity), para casar com a medição de fora
    /// (working set, commit e memória de vídeo do processo). Só mede; o jogo é o mesmo.
    /// </summary>
    public class TesteQuarto : MonoBehaviour
    {
        const float NO_QUARTO = 40f, NA_CIDADE = 40f;
        string arquivo;

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            if (!Arg("-teste-quarto")) return;
            Demo.EstadoDemo.SemGravar = true;   // o teste nunca grava o save do jogador
            var go = new GameObject("TesteQuarto");
            DontDestroyOnLoad(go);
            go.AddComponent<TesteQuarto>();
        }

        void Awake()
        {
            arquivo = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "teste_quarto.txt");
            Application.runInBackground = true;
        }

        void Linha(string fase)
        {
            var j = FindFirstObjectByType<Jogo>();
            var jog = FindFirstObjectByType<Jogador>();
            var s = $"{System.DateTime.Now:HH:mm:ss} | {fase} | cena ativa {SceneManager.GetActiveScene().name} (cenas {SceneManager.sceneCount}) | " +
                    $"Unity alocado {Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB, reservado {Profiler.GetTotalReservedMemoryLong() / 1048576} MB, " +
                    $"texturas {Texture.currentTextureMemory / 1048576} MB, heap {Profiler.GetMonoUsedSizeLong() / 1048576} MB | " +
                    $"prólogo={(j != null && j.EmPrologo)} jogador={(jog != null ? jog.Posicao.ToString("F2") : "-")}";
            Debug.Log("[TesteQuarto] " + s);
            try { File.AppendAllText(arquivo, s + "\n", Encoding.UTF8); } catch { }
        }

        IEnumerator Start()
        {
            if (Demo.ReinicioMenu.DepoisDoReinicio)
            {
                yield return new WaitForSecondsRealtime(8f);
                Linha("menu leve depois da volta pela pausa (processo novo)");
                Application.Quit();
                yield break;
            }
            Jogo.PularCutscenesTeste = true;
            float t = 0f;
            while (!Demo.TelaAbertura.MenuAberto && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(3f);
            Linha("menu leve");
            Demo.TelaAbertura.PercursoComecar();
            // até o quarto: cena Quarto ativa e o jogador dentro da sala do Prólogo (a da criança, quarto único)
            t = 0f;
            Jogo j = null;
            while (t < 120f)
            {
                j = FindFirstObjectByType<Jogo>();
                if (j != null && j.EmPrologo && j.TesteNoQuarto) break;
                t += Time.unscaledDeltaTime; yield return null;
            }
            Linha($"entrou no quarto ({t:F1} s depois do Começar)");
            // 02/12/2026 (lote 01/12, item 5): um quarto só desde a 1ª cena — se o quarto do adulto voltar, o teste acusa
            Linha(j != null && j.TesteQuartoUnico ? "quarto único: ok (Interior_prologo_crianca)" : "FALHA: não é o quarto único (sala do adulto existe ou a sala não é a da criança)");
            yield return new WaitForSecondsRealtime(NO_QUARTO / 2f);
            Linha("no quarto (meio)");
            yield return new WaitForSecondsRealtime(NO_QUARTO / 2f);
            Linha("no quarto (fim)");
            j = FindFirstObjectByType<Jogo>();
            if (j != null) j.TesteSairDoQuarto();
            // até a calçada da cidade
            t = 0f;
            while (t < 180f)
            {
                j = FindFirstObjectByType<Jogo>();
                if (j != null && SceneManager.GetActiveScene().name == Demo.TelaAbertura.CIDADE && j.EmPrologo && j.TesteNaRua) break;
                t += Time.unscaledDeltaTime; yield return null;
            }
            Linha($"na calçada da cidade ({t:F1} s depois de sair do quarto)");
            yield return new WaitForSecondsRealtime(NA_CIDADE);
            Linha("na cidade (fim)");
            j = FindFirstObjectByType<Jogo>();
            if (j != null) j.TesteVoltarAoMenu();
            yield return new WaitForSecondsRealtime(20f);
            Linha("ainda aqui 20 s depois da volta ao menu (sem reinício?)");
            Application.Quit();
        }
    }
}

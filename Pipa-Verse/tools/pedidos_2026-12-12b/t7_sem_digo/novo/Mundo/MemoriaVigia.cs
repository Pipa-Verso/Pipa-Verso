using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 04/11/2026 (agente F, memória) e 05/11/2026 (agente H, RAM do menu depois do reinício).
    /// <para>Sempre (build e editor, custo de uma linha): a cada cena carregada e 3 s depois, escreve no Player.log
    /// <c>[Memoria] &lt;cena&gt; ...</c> com <see cref="MemoriaRelatorio.Resumo"/> — processo (privada/residente) x Unity alocado x
    /// reservado x heap gerenciado — e acrescenta a mesma linha em <c>memoria_resumo.txt</c> ao lado do executável. É a prova de
    /// onde fica a RAM do menu depois de voltar da cidade.</para>
    /// <para>Só com <c>-memoria</c> na linha de comando: grava também o <see cref="MemoriaRelatorio"/> completo (por tipo de objeto) no
    /// menu (3 s depois de abrir — antes do "Continuar" automático do percurso, que vem aos 5 s), na cidade 60 s depois de carregar
    /// e a cada 240 s nela. Cada fotografia completa trava ~1 s: não usar junto com a medição de quadros.</para>
    /// </summary>
    public class MemoriaVigia : MonoBehaviour
    {
        const float ATRASO_MENU = 3f;
        float proxima = -1f, proximoResumo = -1f;
        int nCidade, nMenu;
        string rotuloProximo, cenaResumo;
        bool completo;
        string arqResumo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<MemoriaVigia>() != null) return;
            var go = new GameObject("MemoriaVigia") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<MemoriaVigia>();
        }

        void Awake()
        {
            completo = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-memoria") >= 0;
            if (completo) MemoriaRelatorio.Ligar();
            var pasta = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer
                ? Application.persistentDataPath : System.IO.Path.GetDirectoryName(Application.dataPath) ?? ".";
            arqResumo = System.IO.Path.Combine(pasta, "memoria_resumo.txt");
            try { System.IO.File.WriteAllText(arqResumo, "momento | " + MemoriaRelatorio.CabecalhoResumo + "\n"); } catch { arqResumo = null; }
            SceneManager.sceneLoaded += AoCarregar;
            AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() => SceneManager.sceneLoaded -= AoCarregar;

        void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (PipaVerse.Mundo.CenasSetores.EhSetor(cena.name)) return;   // 06/11 (QQ): centenas de cenas de setor por partida
            Resumir(cena.name + " carregada");
            cenaResumo = cena.name; proximoResumo = Time.realtimeSinceStartup + ATRASO_MENU;
            if (!completo) return;
            if (cena.name == CargaCidade.CENA) { rotuloProximo = "cidade_" + (++nCidade) + "_60s"; proxima = Time.realtimeSinceStartup + 60f; }
            else { rotuloProximo = "menu_" + (++nMenu); proxima = Time.realtimeSinceStartup + ATRASO_MENU; }
        }

        void Resumir(string momento)
        {
            string l = momento + " t=" + Time.realtimeSinceStartup.ToString("F0") + " s | " + MemoriaRelatorio.Resumo();
            Debug.Log("[Memoria] " + l);
            if (arqResumo != null) try { System.IO.File.AppendAllText(arqResumo, l + "\n"); } catch { }
        }

        void Update()
        {
            if (proximoResumo >= 0f && Time.realtimeSinceStartup >= proximoResumo) { proximoResumo = -1f; Resumir(cenaResumo + " +" + ATRASO_MENU.ToString("F0") + " s"); }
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

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Volta ao menu reiniciando o processo (05/11/2026, agente N; aprovado pelo Eduardo: "o menu com menos de 300 MB").
    /// Medido: o menu leve abre com ~300 MB, mas ao voltar da cidade fica em 3168–3568 MB — o heap do IL2CPP (Boehm) e os
    /// alocadores nativos da Unity não devolvem a memória ao Windows, mesmo com a cidade descarregada. Na build Windows a
    /// volta ao menu escurece a tela, grava as preferências, abre o próprio .exe de novo com os MESMOS argumentos
    /// (+ <c>-direto-menu</c>) e fecha este processo; o novo espera este sair e abre no menu leve (1–2 s de tela preta).
    /// <para>No editor, fora do Windows ou com <c>-sem-reinicio</c> (diagnóstico) continua o caminho antigo: carregar a
    /// cena Abertura no mesmo processo.</para>
    /// <para>O save (<c>save/jogador.json</c> + .bak) é gravado de uma vez (ArmazenamentoLocal: .tmp + File.Replace) e sempre
    /// na thread principal, então quando a volta ao menu roda não há gravação pela metade nem arquivo aberto; esta classe
    /// não grava o save por conta própria — fechar e reabrir aqui é o mesmo que "Sair" e abrir o jogo de novo.</para>
    /// <example>
    /// <code>
    /// // pausa → "Menu inicial" (quando existir), fim de percurso etc.
    /// ReinicioMenu.VoltarAoMenu();
    /// // percurso de teste: argumentos a mais só para o processo novo
    /// ReinicioMenu.VoltarAoMenu("-percurso-retomar", "-percurso-inicio-ms", "1730800000000");
    /// </code>
    /// </example>
    /// Não é thread-safe: chamar só da thread principal.
    /// </summary>
    public class ReinicioMenu : MonoBehaviour
    {
        /// <summary>Argumento do processo novo: abre direto no menu leve (clareia a tela preta e não entra sozinho na cidade).</summary>
        public const string ARG_DIRETO = "-direto-menu";
        /// <summary>Diagnóstico: volta ao menu no mesmo processo, como antes (a memória da cidade fica).</summary>
        public const string ARG_SEM = "-sem-reinicio";
        /// <summary>Processo novo: PID do anterior, que ele espera fechar antes de seguir.</summary>
        public const string ARG_PID = "-reinicio-de";
        const string ARG_LOG = "-logFile";
        /// <summary>Espera máxima pelo processo anterior (s). Passou disso, o novo segue assim mesmo.</summary>
        const float ESPERA_MAX = 8f;
        const float ESCURECER = 0.35f, CLAREAR = 0.45f;

        /// <summary>Argumentos que não passam do processo antigo para o novo (os com valor contam o seguinte também).</summary>
        static readonly string[] SoDesteProcesso = { ARG_DIRETO, ARG_PID, ARG_LOG, "-percurso-retomar", "-percurso-inicio-ms", "-percurso-reinicio-ms" };
        static readonly string[] ComValor = { ARG_PID, ARG_LOG, "-percurso-inicio-ms", "-percurso-reinicio-ms" };

        static bool indo, clareou;
        Image veu;
        float volume0 = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AoIniciarProcesso()
        {
            indo = false; clareou = false;   // Play sem recarregar o domínio
            EsperarAnterior();
        }

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        /// <summary>Valor do argumento <paramref name="a"/> (o seguinte na linha de comando) ou null.</summary>
        public static string Valor(string a)
        {
            var v = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(v, a);
            return i >= 0 && i + 1 < v.Length ? v[i + 1] : null;
        }

        /// <summary>Este processo foi aberto pela volta ao menu (veio de outro processo do jogo).</summary>
        public static bool DepoisDoReinicio => Arg(ARG_DIRETO);

        /// <summary>A volta ao menu vai reiniciar o processo (build Windows, cena Abertura no build, sem <c>-sem-reinicio</c>).</summary>
        public static bool Disponivel =>
            !Application.isEditor && Application.platform == RuntimePlatform.WindowsPlayer && !Arg(ARG_SEM)
            && SceneUtility.GetBuildIndexByScenePath(TelaAbertura.CAMINHO) >= 0 && File.Exists(Executavel());

        /// <summary>
        /// Volta ao menu inicial leve. Com <see cref="Disponivel"/>: escurece, reinicia o processo e fecha este (não volta).
        /// Senão (editor, <c>-sem-reinicio</c>, celular/Web): carrega a cena Abertura neste processo, como antes.
        /// <paramref name="argsExtras"/> vão só para o processo novo. Devolve true se o reinício foi pedido.
        /// </summary>
        public static bool VoltarAoMenu(params string[] argsExtras)
        {
            if (indo) return true;
            if (!Disponivel)
            {
                Debug.Log($"[Reinicio] volta ao menu no mesmo processo ({(Application.isEditor ? "editor" : Arg(ARG_SEM) ? ARG_SEM : "sem reinício nesta plataforma")})");
                SceneManager.LoadScene(TelaAbertura.CENA);
                return false;
            }
            indo = true;
            var go = new GameObject("ReinicioMenu");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<ReinicioMenu>();
            r.StartCoroutine(r.Reiniciar(argsExtras ?? new string[0]));
            return true;
        }

        /// <summary>Chamado pelo menu leve ao abrir: se veio de um reinício, tira a tela preta devagar (uma vez por processo).</summary>
        public static void ClarearSeReiniciou()
        {
            if (clareou || !DepoisDoReinicio) return;
            clareou = true;
            var go = new GameObject("ReinicioMenu_clarear");
            var r = go.AddComponent<ReinicioMenu>();
            r.CriarVeu(1f);
            r.StartCoroutine(r.Clarear());
            Debug.Log($"[Reinicio] processo novo no menu leve ({Time.realtimeSinceStartup:F1} s desde a abertura do processo)");
        }

        // ------------------------------------------------------------------ processo antigo

        IEnumerator Reiniciar(string[] extras)
        {
            CriarVeu(0f);
            volume0 = AudioListener.volume;
            for (float t = 0f; t < ESCURECER; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / ESCURECER);
                veu.color = new Color(0f, 0f, 0f, k);
                AudioListener.volume = volume0 * (1f - k);
                yield return null;
            }
            veu.color = Color.black; AudioListener.volume = 0f;
            yield return null; yield return new WaitForEndOfFrame();   // a tela preta chega à tela antes de travar no fechamento

            // preferências gravadas antes do processo novo ler; o "abrindo" do QualidadeAuto desmarcado agora (o OnApplicationQuit
            // deste processo chega depois de o novo já ter aberto — sem isto o novo achava que o jogo tinha caído e entrava na Baixa)
            QualidadeAuto.Confirmar();
            PlayerPrefs.Save();
            ConferirSave();

            string exe = Executavel(), args = Argumentos(extras);
            System.Exception erro = null;
            try
            {
                // 05/11/2026: Process.Start falhou nas 4 medições da build IL2CPP (Win32Exception, "Native error= Success");
                // CreateProcessW direto do kernel32 não passa pela camada de processos do IL2CPP
                int pid = AbrirProcesso(exe, args, Path.GetDirectoryName(exe) ?? ".");
                Debug.Log($"[Reinicio] processo novo {pid}: \"{exe}\" {args} — fechando este ({System.Diagnostics.Process.GetCurrentProcess().Id})");
            }
            catch (System.Exception e) { erro = e; }
            if (erro != null)
            {
                // não deu para abrir o processo novo: volta ao menu aqui mesmo (o jogo nunca fecha sem abrir de novo)
                Debug.LogWarning($"[Reinicio] não abriu o processo novo ({erro.GetType().Name}: {erro.Message}); volta ao menu no mesmo processo");
                indo = false;
                SceneManager.LoadScene(TelaAbertura.CENA);
                yield return null;
                AudioListener.volume = volume0;
                yield return Clarear();
                yield break;
            }
            // 05/11/2026: Application.Quit levava ~12 s descarregando a cidade com 6 GB ainda alocados, junto com o processo novo
            // (PC de 4 GB). Preferências e save já estão gravados (acima); nada mais grava ao fechar, então este processo termina na hora
            TerminateProcess(GetCurrentProcess(), 0);
            Application.Quit();   // só se o TerminateProcess falhar
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb; public string lpReserved, lpDesktop, lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2; public System.IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct PROCESS_INFORMATION { public System.IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool CreateProcessW(string lpApplicationName, StringBuilder lpCommandLine, System.IntPtr lpProcessAttributes,
            System.IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags, System.IntPtr lpEnvironment,
            string lpCurrentDirectory, ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(System.IntPtr h);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        static extern System.IntPtr OpenProcess(uint acesso, bool herdar, int pid);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern uint WaitForSingleObject(System.IntPtr h, uint ms);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern System.IntPtr GetCurrentProcess();
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool TerminateProcess(System.IntPtr h, uint codigo);
        const uint SYNCHRONIZE = 0x00100000;

        /// <summary>Abre <paramref name="exe"/> com <paramref name="args"/> pelo CreateProcessW (linha de comando = "exe" + args,
        /// como o Windows espera) e devolve o PID; erro do Windows vira Win32Exception com o código real.</summary>
        static int AbrirProcesso(string exe, string args, string pasta)
        {
            var si = new STARTUPINFO { cb = System.Runtime.InteropServices.Marshal.SizeOf(typeof(STARTUPINFO)) };
            var linha = new StringBuilder("\"" + exe + "\" " + args);
            if (!CreateProcessW(exe, linha, System.IntPtr.Zero, System.IntPtr.Zero, false, 0, System.IntPtr.Zero, pasta, ref si, out var pi))
                throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            CloseHandle(pi.hThread); CloseHandle(pi.hProcess);
            return pi.dwProcessId;
        }

        /// <summary>Só registra: o save é gravado sempre inteiro (.tmp → File.Replace), na thread principal.</summary>
        static void ConferirSave()
        {
            try
            {
                var pasta = Path.Combine(Application.persistentDataPath, "save");
                var tmp = Path.Combine(pasta, "jogador.json.tmp");   // EstadoDemo.ChaveSave = "jogador"
                if (File.Exists(tmp)) Debug.LogWarning("[Reinicio] sobrou " + tmp + " de uma gravação antiga interrompida (o jogo lê o .json/.bak, não o .tmp)");
            }
            catch (System.Exception e) { Debug.LogWarning("[Reinicio] conferência do save: " + e.Message); }
        }

        /// <summary>O .exe deste jogo: <c>&lt;pasta&gt;/&lt;nome&gt;_Data</c> → <c>&lt;pasta&gt;/&lt;nome&gt;.exe</c>.</summary>
        static string Executavel()
        {
            var dados = Application.dataPath;
            if (!string.IsNullOrEmpty(dados) && dados.EndsWith("_Data"))
            {
                var exe = dados.Substring(0, dados.Length - "_Data".Length) + ".exe";
                if (File.Exists(exe)) return Path.GetFullPath(exe);
            }
            var a0 = System.Environment.GetCommandLineArgs()[0];
            try { return Path.GetFullPath(a0); } catch { return a0; }
        }

        /// <summary>
        /// Os mesmos argumentos deste processo (<c>-qualidade</c>, <c>-pc-fraco</c>, <c>-vsync</c>, <c>-lodbias</c>, <c>-percurso</c>,
        /// <c>-screen-*</c>…), sem os que são só deste (<see cref="SoDesteProcesso"/>), mais <c>-direto-menu</c>, o PID deste,
        /// o log alternado (<see cref="LogSeguinte"/>) e <paramref name="extras"/>. Aspas pelas regras do Windows (CommandLineToArgvW).
        /// </summary>
        static string Argumentos(string[] extras)
        {
            var v = System.Environment.GetCommandLineArgs();
            var lista = new List<string>();
            for (int i = 1; i < v.Length; i++)
            {
                if (System.Array.IndexOf(SoDesteProcesso, v[i]) >= 0) { if (System.Array.IndexOf(ComValor, v[i]) >= 0) i++; continue; }
                lista.Add(v[i]);
            }
            lista.Add(ARG_DIRETO);
            lista.Add(ARG_PID); lista.Add(System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
            var log = LogSeguinte();
            if (log != null) { lista.Add(ARG_LOG); lista.Add(log); }
            lista.AddRange(extras);
            var sb = new StringBuilder();
            foreach (var a in lista) { if (sb.Length > 0) sb.Append(' '); sb.Append(Aspas(a)); }
            return sb.ToString();
        }

        /// <summary>
        /// Log do processo novo: o deste ainda está aberto quando o novo começa, então alterna entre <c>X.log</c> e
        /// <c>X-reinicio.log</c> (Player.log ↔ Player-reinicio.log; com <c>-logFile Y.log</c>, Y.log ↔ Y-reinicio.log).
        /// null = este processo não tem log em arquivo (o novo fica com o padrão da Unity).
        /// </summary>
        static string LogSeguinte()
        {
            var atual = Application.consoleLogPath;
            if (string.IsNullOrEmpty(atual) || atual == "-") return null;
            var dir = Path.GetDirectoryName(atual) ?? ".";
            var nome = Path.GetFileNameWithoutExtension(atual);
            var ext = Path.GetExtension(atual);
            const string SUF = "-reinicio";
            nome = nome.EndsWith(SUF) ? nome.Substring(0, nome.Length - SUF.Length) : nome + SUF;
            return Path.Combine(dir, nome + ext);
        }

        /// <summary>Um argumento com aspas quando precisa (espaço, tab, aspas), barras antes de aspas dobradas.</summary>
        static string Aspas(string a)
        {
            if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return a;
            var sb = new StringBuilder("\"");
            int barras = 0;
            foreach (char c in a)
            {
                if (c == '\\') { barras++; continue; }
                if (c == '"') { sb.Append('\\', barras * 2 + 1).Append('"'); barras = 0; continue; }
                sb.Append('\\', barras).Append(c); barras = 0;
            }
            sb.Append('\\', barras * 2).Append('"');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ processo novo

        /// <summary>
        /// Processo novo (<c>-reinicio-de PID</c>): espera o anterior fechar (até <see cref="ESPERA_MAX"/> s) antes da 1ª cena,
        /// para não ter os dois na memória ao mesmo tempo (PC de 4 GB) e o menu medir só o dele.
        /// </summary>
        static void EsperarAnterior()
        {
            if (Application.isEditor) return;
            var s = Valor(ARG_PID);
            if (string.IsNullOrEmpty(s) || !int.TryParse(s, out int pid)) return;
            float t0 = Time.realtimeSinceStartup;
            bool fechou = true;
            try
            {
                // 05/11/2026: Process.GetProcessById não existe no IL2CPP ("Operation is not supported on this platform") e o
                // novo seguia sem esperar; OpenProcess + WaitForSingleObject direto do kernel32
                var h = OpenProcess(SYNCHRONIZE, false, pid);
                if (h != System.IntPtr.Zero)   // zero = já tinha fechado
                {
                    fechou = WaitForSingleObject(h, (uint)(ESPERA_MAX * 1000f)) == 0;
                    CloseHandle(h);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Reinicio] não deu para esperar o processo anterior: " + e.Message); }
            Debug.Log($"[Reinicio] processo anterior {pid} {(fechou ? "fechado" : "AINDA ABERTO (seguindo assim mesmo)")} — esperou {Time.realtimeSinceStartup - t0:F1} s");
        }

        // ------------------------------------------------------------------ véu preto

        void CriarVeu(float alfa)
        {
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;   // por cima de tudo (menus 30/35, cutscene 40)
            var img = new GameObject("veu", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            veu = img.GetComponent<Image>();
            veu.color = new Color(0f, 0f, 0f, alfa);
            veu.raycastTarget = alfa > 0.5f || indo;   // durante o escurecer segura os cliques
        }

        IEnumerator Clarear()
        {
            veu.raycastTarget = false;
            yield return null;   // o menu monta no quadro em que abriu
            for (float t = 0f; t < CLAREAR; t += Time.unscaledDeltaTime)
            {
                veu.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / CLAREAR));
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}

using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Teste automático do avatar Genies no executável (sem editor): rode
    /// <c>PipaVerse.exe -testeGenies</c>. Abre a criação de personagem, espera
    /// o avatar carregar, tira fotos (criação e jogo), grava um relatório em
    /// <c>TesteGenies/relatorio.txt</c> ao lado do executável e fecha o jogo.
    /// Sem o argumento, não faz nada.
    /// </summary>
    public class TesteGenies : MonoBehaviour
    {
        string pasta;
        readonly System.Text.StringBuilder rel = new System.Text.StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Talvez()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-testeGenies")
                {
                    var go = new GameObject("TesteGenies");
                    DontDestroyOnLoad(go);
                    go.AddComponent<TesteGenies>();
                    return;
                }
        }

        void Log(string s)
        {
            var linha = $"[{Time.realtimeSinceStartup:F1}s] {s}";
            rel.AppendLine(linha);
            Debug.Log("TesteGenies " + linha);
            try { File.WriteAllText(Path.Combine(pasta, "relatorio.txt"), rel.ToString()); } catch { }
        }

        IEnumerator Start()
        {
            pasta = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "TesteGenies");
            Directory.CreateDirectory(pasta);
            PlayerPrefs.DeleteKey("pipaverse.demo"); // começa do zero
            Log($"GPU {SystemInfo.graphicsDeviceName} · API {SystemInfo.graphicsDeviceType} · {Screen.width}x{Screen.height} · GENIES_SDK={AvatarJogador.Disponivel}");
            yield return new WaitForSeconds(6f);
            var jogo = FindFirstObjectByType<Jogo>();
            if (jogo == null) { Log("ERRO: Jogo não encontrado"); yield return Sair(); yield break; }
            Chamar(jogo, "AbrirCriacao");
            Log("criação aberta");
            var av = FindFirstObjectByType<AvatarJogador>();
            float t0 = Time.realtimeSinceStartup;
            while (av != null && !av.Pronto && Time.realtimeSinceStartup - t0 < 120f) yield return new WaitForSeconds(1f);
            Log(av == null ? "ERRO: sem AvatarJogador" : $"avatar pronto={av.Pronto} em {Time.realtimeSinceStartup - t0:F1}s");
            Descrever(av);
            yield return new WaitForSeconds(4f);
            yield return Foto("1_criacao.png");
            yield return new WaitForSeconds(3f);
            yield return Foto("2_criacao_girada.png");

#if GENIES_SDK
            var cg = FindFirstObjectByType<Demo.CriacaoGenies>();
            if (cg != null && cg.aoConfirmar != null)
            {
                cg.aoConfirmar("Teste", av != null ? av.Definicao() : "");
                Log("criação confirmada; definição " + (av != null ? av.Definicao().Length : 0) + " caracteres");
            }
#endif
            yield return new WaitForSeconds(8f);
            Descrever(av);
            yield return Foto("3_jogo.png");
            // FPS médio em 10 s de jogo
            int quadros = 0; float ini = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - ini < 10f) { quadros++; yield return null; }
            Log($"FPS médio no jogo: {quadros / (Time.realtimeSinceStartup - ini):F1}");
            yield return Foto("4_jogo.png");
            yield return Sair();
        }

        void Descrever(AvatarJogador av)
        {
            if (av == null || av.Raiz == null) { Log("sem avatar visível (motor à mostra)"); return; }
            var an = av.AnimatorVisivel;
            var s = $"raiz={av.Raiz.name} human={(an != null && an.isHuman)}";
            if (an != null && an.isHuman)
                foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.RightHand })
                {
                    var t = an.GetBoneTransform(b);
                    s += $" {b}={(t != null ? t.name + t.position.ToString("F2") : "null")}";
                }
            int tris = 0, n = 0;
            foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                n++;
                if (r.sharedMesh != null) tris += r.sharedMesh.triangles.Length / 3;
            }
            Log(s + $" malhas={n} tris={tris}");
        }

        static void Chamar(object o, string metodo)
        {
            var m = o.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            m?.Invoke(o, null);
        }

        IEnumerator Foto(string nome)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(pasta, nome), tex.EncodeToPNG());
            Destroy(tex);
            Log("foto " + nome);
        }

        IEnumerator Sair()
        {
            Log("fim");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}

using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using PipaVerse;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Testes acionados pela fila de arquivos (RevisaoFila), independentes do servidor da CLI do Unity:
    ///   sentar  -> entra na barbearia, abre o painel (o jogador senta) e, 18 s depois, mede e fotografa.
    ///   inicio  -> exploração livre (como runtime_inicio).
    /// Resultado em ../tools/revisao_resultado.txt; fotos em ../production/qa/evidence/cena-2026-09-30/.
    /// </summary>
    public static class TestesRevisao
    {
        static readonly string Result = Path.GetFullPath("../tools/revisao_resultado.txt");
        static readonly string Dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");

        static Jogo J => Object.FindFirstObjectByType<Jogo>();
        static void Chamar(object o, string m, params object[] a) => o.GetType().GetMethod(m, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(o, a);
        static object Campo(object o, string f) => o.GetType().GetField(f, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(o);

        static void Depois(double segundos, System.Action acao)
        {
            double alvo = EditorApplication.timeSinceStartup + segundos;
            void Tick() { if (EditorApplication.timeSinceStartup < alvo) return; EditorApplication.update -= Tick; try { acao(); } catch (System.Exception e) { File.WriteAllText(Result, "ERRO " + e); } }
            EditorApplication.update += Tick;
        }

        public static void Inicio()
        {
            var j = J; var est = Campo(j, "estado"); est.GetType().GetField("introConcluida").SetValue(est, true);
            Chamar(j, "ContinuarExplorando");
            File.WriteAllText(Result, "INICIO_OK");
        }

        public static void Sentar()
        {
            if (!EditorApplication.isPlaying) { File.WriteAllText(Result, "ERRO sem Play"); return; }
            var j = J;
            Chamar(j, "EntrarInterior", "barbearia");
            Depois(8, () => Chamar(J, "AbrirLoja", "barbearia"));
            Depois(26, MedirSentado);
        }

        static void MedirSentado()
        {
            var sb = new StringBuilder();
            var j = J; var jog = Object.FindFirstObjectByType<Jogador>();
            var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
            var cena = Campo(j, "cenaPonto") as Transform;
            sb.AppendLine($"cenaLoja={Campo(j, "cenaLoja")} poseCena={jog.PoseCenaAtiva} clipe={jog.PoseClipe} anim={jog.personagem?.Animacao}");
            if (cena == null || av == null || av.AnimatorVisivel == null) { File.WriteAllText(Result, sb + "SEM CENA"); return; }
            var an = av.AnimatorVisivel;
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            var assento = cena.parent.Find("assento");
            float assentoY = float.NaN;
            if (assento != null && Physics.Raycast(assento.position + Vector3.up * 1.6f, Vector3.down, out var ha, 2f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) assentoY = ha.point.y;
            sb.AppendLine($"quadril y={hips.position.y:F3} assento y={assentoY:F3} dif={(hips.position.y - assentoY) * 100:F1}cm");
            var capa = GameObject.Find("CapaBarbeiro");
            if (capa != null)
            {
                var smr = capa.GetComponent<SkinnedMeshRenderer>(); var cloth = capa.GetComponent<Cloth>();
                sb.AppendLine($"capa: bounds={smr.bounds.min - cena.position:F2}..{smr.bounds.max - cena.position:F2} capsulas={(cloth != null ? cloth.capsuleColliders.Length : -1)} verts={(cloth != null ? cloth.vertices.Length : -1)}");
                // parte do tecido à frente e atrás do quadril
                int frente = 0, tras = 0; var f = cena.forward;
                foreach (var v in cloth.vertices) { var w = capa.transform.TransformPoint(v); if (Vector3.Dot(w - hips.position, f) > 0.05f) frente++; else if (Vector3.Dot(w - hips.position, f) < -0.05f) tras++; }
                sb.AppendLine($"capa: vertices à frente={frente} atrás={tras}");
            }
            else sb.AppendLine("sem CapaBarbeiro");
            var fr = cena.forward; var lado = Vector3.Cross(Vector3.up, fr); var alvo = hips.position + Vector3.up * 0.05f;
            Foto("sentado_lado.png", alvo + lado * 2.2f + Vector3.up * 0.2f, alvo);
            Foto("sentado_frente.png", alvo + fr * 2.4f + Vector3.up * 0.3f, alvo);
            Foto("sentado_diag.png", alvo + (fr + lado).normalized * 2.2f + Vector3.up * 0.6f, alvo);
            Foto("sentado_baixo.png", alvo + (fr - lado).normalized * 1.6f - Vector3.up * 0.2f, alvo - Vector3.up * 0.2f);
            File.WriteAllText(Path.Combine(Dir, "sentado.txt"), sb.ToString());
            File.WriteAllText(Result, "SENTAR_OK\n" + sb);
        }

        public static void Foto(string nome, Vector3 pos, Vector3 alvo)
        {
            Directory.CreateDirectory(Dir);
            var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
            cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 45; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(0);
            var rt = new RenderTexture(1000, 800, 24); cam.targetTexture = rt; var prev = RenderTexture.active;
            try
            {
                cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(1000, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(Dir, nome), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            finally { RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go); }
        }
    }
}

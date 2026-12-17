// 02/12/2026 (lote 02/12, item 10 — soco no skate): PRINTS do editor FORA do Play. Monta o avatar do jogador (Digo_genies2) numa
// cena de prévia isolada (não mexe na cena aberta) e aplica a pose pelo CÓDIGO DO JOGO: PoseCalculadaGenies.LateUpdate com uma fonte
// que dá a pose do skate (pose de cena) + o soco só no tronco (IFontePoseTronco), exatamente o caminho do Play. Para cada soco
// (jab, direto, gancho, uppercut): início, meio e auge; de frente, de lado e de cima, com o quadro fechado do peito às coxas.
// Salva PNG em tools/pedidos_2026-12-02/10_soco_skate/prints/. Apaga tudo o que criou no fim. Não grava nada no projeto.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Reflection;
using PipaVerse;

public class FonteSkateSoco : IFontePose, IFontePoseTronco
{
    public string clipe = "pose_skate_andar"; public float quadro;
    public string golpe; public float qGolpe; public float pesoGolpe;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => quadro;
    public Vector3 PoseOrigem => Vector3.zero; public Quaternion PoseRot => Quaternion.identity;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false;
    public Quaternion PoseGiro => Quaternion.identity; public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero;
    public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => 1f;
    public string TroncoClipe => golpe; public float TroncoQuadro => qGolpe; public float TroncoPeso => pesoGolpe;
}

public static class Script
{
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/10_soco_skate/prints/";
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "EM PLAY: nada feito";
        Directory.CreateDirectory(PASTA);
        var sb = new StringBuilder();
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
        var cena = EditorSceneManager.NewPreviewScene();
        GameObject av = null, camGo = null, luzGo = null, luz2 = null; RenderTexture rt = null; Texture2D tex = null;
        var malhas = new System.Collections.Generic.List<Mesh>();
        try
        {
            av = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena);
            av.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var an in av.GetComponentsInChildren<Animator>(true)) an.enabled = false;
            var pc = av.GetComponent<PoseCalculadaGenies>() ?? av.AddComponent<PoseCalculadaGenies>();
            var fonte = new FonteSkateSoco();
            pc.Configurar(fonte, av.transform);
            var late = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

            luzGo = new GameObject("luz"); SceneManager_Move(luzGo, cena);
            var l = luzGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; luzGo.transform.rotation = Quaternion.Euler(40, 30, 0);
            luz2 = new GameObject("luz2"); SceneManager_Move(luz2, cena);
            var l2 = luz2.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = 0.7f; luz2.transform.rotation = Quaternion.Euler(30, 210, 0);
            camGo = new GameObject("cam"); SceneManager_Move(camGo, cena);
            var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.82f, 0.85f, 0.9f);
            cam.orthographic = true; cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f;
            rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt; tex = new Texture2D(900, 900, TextureFormat.RGB24, false);

            // no editor fora do Play a pele não re-deforma a cada Render: a malha posada é ASSADA (BakeMesh) a cada print e
            // desenhada por cópias com MeshRenderer (mesmos materiais); as SkinnedMeshRenderer ficam desligadas na prévia
            var smrs = av.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var assadas = new System.Collections.Generic.List<(SkinnedMeshRenderer s, Mesh m, GameObject g)>();
            foreach (var s in smrs)
            {
                if (!s.gameObject.activeInHierarchy || s.sharedMesh == null) continue;
                var g2 = new GameObject("assada_" + s.name); SceneManager_Move(g2, cena);
                var m = new Mesh(); malhas.Add(m); g2.AddComponent<MeshFilter>().sharedMesh = m;
                g2.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                assadas.Add((s, m, g2)); s.enabled = false;
            }
            void Assar() { foreach (var a in assadas) { a.s.BakeMesh(a.m, true); a.g.transform.SetPositionAndRotation(a.s.transform.position, a.s.transform.rotation); } }
            Transform Osso(string n) { foreach (var t in av.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            var hips = Osso("Hips"); var peito = Osso("Spine2"); var maoE = Osso("LeftHand"); var maoD = Osso("RightHand"); var cabeca = Osso("Head");
            fonte.golpe = null; fonte.pesoGolpe = 0f; late.Invoke(pc, null); Assar();
            camGo.transform.position = Vector3.forward * 3f + Vector3.up; camGo.transform.rotation = Quaternion.LookRotation(Vector3.back); cam.Render(); cam.Render();   // aquece (o 1º Render da prévia sai vazio)

            string[] golpes = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut", "pose_kb_guarda" };
            float[] auge = { 6f, 6f, 6f, 7f, 30f };
            foreach (var modo in new[] { "skate", "ape" })
            for (int g = 0; g < golpes.Length; g++)
            {
                if (modo == "skate" && golpes[g] == "pose_kb_guarda") continue;   // no skate não há guarda viva
                float[] qs = golpes[g] == "pose_kb_guarda" ? new[] { 0f, 15f, 30f } : new[] { 1f, Mathf.Round(auge[g] / 2f), auge[g] };
                string[] fase = golpes[g] == "pose_kb_guarda" ? new[] { "q0", "q15", "q30" } : new[] { "inicio", "meio", "auge" };
                for (int k = 0; k < 3; k++)
                {
                    if (modo == "skate") { fonte.clipe = "pose_skate_andar"; fonte.quadro = 0f; fonte.golpe = golpes[g]; fonte.qGolpe = qs[k]; fonte.pesoGolpe = 1f; }
                    else { fonte.clipe = golpes[g]; fonte.quadro = qs[k]; fonte.golpe = null; fonte.pesoGolpe = 0f; }   // a pé: o golpe é a pose inteira
                    late.Invoke(pc, null); Assar();
                    var centro = (hips.position + peito.position) * 0.5f;
                    (string nome, Vector3 dir, Vector3 up)[] vistas = { ("frente", Vector3.forward, Vector3.up), ("lado", Vector3.right, Vector3.up), ("cima", Vector3.up, Vector3.forward) };
                    foreach (var v in vistas)
                    {
                        cam.orthographicSize = 0.72f;
                        camGo.transform.position = centro + v.dir * 3f + (v.nome == "cima" ? Vector3.zero : Vector3.down * 0.05f);
                        camGo.transform.rotation = Quaternion.LookRotation(-v.dir, v.up);
                        cam.Render();
                        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                        var arq = $"{modo}_{golpes[g].Replace("pose_kb_", "")}_{fase[k]}_q{qs[k]:0}_{v.nome}.png";
                        File.WriteAllBytes(PASTA + arq, tex.EncodeToPNG());
                        sb.Append(arq).Append(' ');
                    }
                    // zoom em cada mão: de lado e de frente, 30 cm de quadro (mão × rosto/peito/quadril/coxa)
                    foreach (var (mn, mao) in new[] { ("maoE", maoE), ("maoD", maoD) })
                        foreach (var v in new[] { ("frente", Vector3.forward), ("lado", Vector3.right), ("cima", Vector3.up) })
                        {
                            cam.orthographicSize = 0.16f;
                            camGo.transform.position = mao.position + v.Item2 * 3f; camGo.transform.rotation = Quaternion.LookRotation(-v.Item2, v.Item1 == "cima" ? Vector3.forward : Vector3.up);
                            cam.Render();
                            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                            var arq = $"zoom_{modo}_{golpes[g].Replace("pose_kb_", "")}_{fase[k]}_q{qs[k]:0}_{mn}_{v.Item1}.png";
                            File.WriteAllBytes(PASTA + arq, tex.EncodeToPNG()); sb.Append(arq).Append(' ');
                        }
                    // vistas pelo referencial da CABEÇA (perfil do lado da mão, de frente para o rosto e de cima da cabeça), quadro entre a mão
                    // e o queixo: é onde a folga punho × rosto aparece sem ser escondida pela linha da câmera
                    foreach (var (mn, mao) in new[] { ("maoE", maoE), ("maoD", maoD) })
                    {
                        var queixo = cabeca.TransformPoint(new Vector3(0.001f, -0.06f, 0.12f)); var meio = (mao.position + queixo) * 0.5f;
                        var lateral = mn == "maoE" ? -cabeca.right : cabeca.right;
                        foreach (var v in new[] { ("perfil", lateral, cabeca.up), ("rosto", cabeca.forward, cabeca.up), ("cimacab", cabeca.up, cabeca.forward) })
                        {
                            cam.orthographicSize = 0.2f;
                            camGo.transform.position = meio + v.Item2 * 3f; camGo.transform.rotation = Quaternion.LookRotation(-v.Item2, v.Item3);
                            cam.Render();
                            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                            var arq = $"cab_{modo}_{golpes[g].Replace("pose_kb_", "")}_{fase[k]}_q{qs[k]:0}_{mn}_{v.Item1}.png";
                            File.WriteAllBytes(PASTA + arq, tex.EncodeToPNG()); sb.Append(arq).Append(' ');
                        }
                    }
                }
            }
            // referência: skate parado sem soco
            fonte.clipe = "pose_skate_andar"; fonte.quadro = 0f; fonte.golpe = null; fonte.pesoGolpe = 0f; late.Invoke(pc, null); Assar();
            {
                var centro = (hips.position + peito.position) * 0.5f;
                camGo.transform.position = centro + Vector3.forward * 3f + Vector3.down * 0.12f; camGo.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(PASTA + "skate_sem_soco_frente.png", tex.EncodeToPNG()); sb.Append("skate_sem_soco_frente.png");
            }
        }
        catch (System.Exception e) { sb.Append(" ERRO ").Append(e.GetType().Name).Append(": ").Append(e.InnerException?.Message ?? e.Message); }
        finally
        {
            if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
            if (tex != null) Object.DestroyImmediate(tex);
            foreach (var m in malhas) if (m != null) Object.DestroyImmediate(m);   // malhas assadas
            EditorSceneManager.ClosePreviewScene(cena);
        }
        return $"play={EditorApplication.isPlaying} " + sb.ToString();
    }
    static void SceneManager_Move(GameObject g, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, s);
}

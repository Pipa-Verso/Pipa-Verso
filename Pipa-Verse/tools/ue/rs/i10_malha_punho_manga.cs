// 02/12/2026 (lote 02/12, item 10): LEITURA no editor, fora do Play, numa cena de prévia (não mexe na cena aberta, não grava no projeto).
// 1) Distância REAL punho × rosto pela MALHA: vértices da mão (pele presa à mão e aos dedos, malha assada) contra os vértices da malha
//    Digo2_cabeca assada, nos quadros da guarda citados pelo coordenador e em todos os quadros dos 4 socos (skate e a pé), COM e SEM a correção.
// 2) Manga da camiseta: prints COM e SEM a correção (AfastarPunhosDoRosto) nos quadros em que a manga aparece como anel, para saber se o
//    defeito vem do código novo ou já estava no clipe aprovado.
// Saída: tools/pedidos_2026-12-02/10_soco_skate/saida_malha_punho.txt e prints/manga_*.png
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Reflection; using System.Collections.Generic;
using PipaVerse;

public class FonteMalha : IFontePose, IFontePoseTronco
{
    public string clipe; public float quadro; public string golpe; public float qGolpe; public float pesoGolpe;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => quadro;
    public Vector3 PoseOrigem => Vector3.zero; public Quaternion PoseRot => Quaternion.identity;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false;
    public Quaternion PoseGiro => Quaternion.identity; public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero;
    public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => 1f;
    public string TroncoClipe => golpe; public float TroncoQuadro => qGolpe; public float TroncoPeso => pesoGolpe;
}

public static class Script
{
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/10_soco_skate/";
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "EM PLAY";
        var sb = new StringBuilder(); var cena = EditorSceneManager.NewPreviewScene(); bool antes = PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO;
        var malhas = new List<Mesh>(); RenderTexture rt = null; Texture2D tex = null;
        try
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
            var av = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena); av.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var an in av.GetComponentsInChildren<Animator>(true)) an.enabled = false;
            var pc = av.AddComponent<PoseCalculadaGenies>(); var f = new FonteMalha(); pc.Configurar(f, av.transform);
            var late = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            // malhas: cabeça e as que têm pele de mão; índices dos vértices presos (peso ≥ 0,5) a ossos da mão de cada lado
            SkinnedMeshRenderer cab = null; var maos = new List<(SkinnedMeshRenderer s, List<int> e, List<int> d)>();
            var assadas = new List<(SkinnedMeshRenderer s, Mesh m, GameObject g)>();
            foreach (var s in av.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.gameObject.activeInHierarchy || s.sharedMesh == null) continue;
                var g2 = new GameObject("assada_" + s.name); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g2, cena);
                var m = new Mesh(); malhas.Add(m); g2.AddComponent<MeshFilter>().sharedMesh = m; g2.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                assadas.Add((s, m, g2)); s.enabled = false;
                if (s.name == "Digo2_cabeca") cab = s;
                var bw = s.sharedMesh.boneWeights; var bs = s.bones; var e = new List<int>(); var d = new List<int>();
                for (int k = 0; k < bw.Length; k++)
                {
                    if (bw[k].weight0 < 0.5f || bw[k].boneIndex0 >= bs.Length || bs[bw[k].boneIndex0] == null) continue;
                    var n = bs[bw[k].boneIndex0].name;
                    if (n.StartsWith("LeftHand")) e.Add(k); else if (n.StartsWith("RightHand")) d.Add(k);
                }
                if (e.Count + d.Count > 0 && s.name != "Digo2_cabeca") maos.Add((s, e, d));
            }
            sb.AppendLine($"cabeça: {(cab != null ? cab.name : "NULA")}; malhas com pele de mão: {string.Join(", ", maos.ConvertAll(x => x.s.name + $" (E {x.e.Count}, D {x.d.Count})"))}");
            void Assar() { foreach (var a in assadas) { a.s.BakeMesh(a.m, true); a.g.transform.SetPositionAndRotation(a.s.transform.position, a.s.transform.rotation); } }
            Mesh MalhaDe(SkinnedMeshRenderer s) { foreach (var a in assadas) if (a.s == s) return a.m; return null; }
            (float e, float d) Distancia()
            {
                var mc = MalhaDe(cab); var vc = mc.vertices; var tc = cab.transform;
                var pcab = new Vector3[(vc.Length + 1) / 2]; for (int i = 0, j = 0; i < vc.Length; i += 2, j++) pcab[j] = tc.TransformPoint(vc[i]);
                float de = float.MaxValue, dd = float.MaxValue;
                foreach (var mo in maos)
                {
                    var vm = MalhaDe(mo.s).vertices; var tm = mo.s.transform;
                    for (int lado = 0; lado < 2; lado++)
                    {
                        var idx = lado == 0 ? mo.e : mo.d; float best = float.MaxValue;
                        for (int a = 0; a < idx.Count; a += 2)
                        {
                            var p = tm.TransformPoint(vm[idx[a]]);
                            for (int b = 0; b < pcab.Length; b++) { float q = (pcab[b] - p).sqrMagnitude; if (q < best) best = q; }
                        }
                        if (lado == 0) de = Mathf.Min(de, best); else dd = Mathf.Min(dd, best);
                    }
                }
                return (Mathf.Sqrt(de), Mathf.Sqrt(dd));
            }
            string[] socos = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut" };
            float minCom = float.MaxValue, minSem = float.MaxValue; string ondeCom = "", ondeSem = "";
            sb.AppendLine("modo | golpe | quadro | mão E × rosto (mm) com / sem a correção | mão D × rosto (mm) com / sem");
            foreach (var modo in new[] { "skate", "ape" })
                foreach (var g in socos)
                {
                    int n = PoseCalculadaGenies.Quadros(g);
                    for (int q = 0; q < n; q++)
                    {
                        if (modo == "skate") { f.clipe = "pose_skate_andar"; f.quadro = 0; f.golpe = g; f.qGolpe = q; f.pesoGolpe = 1f; }
                        else { f.clipe = g; f.quadro = q; f.golpe = null; f.pesoGolpe = 0f; }
                        PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = false; late.Invoke(pc, null); Assar(); var sem = Distancia();
                        PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = true; late.Invoke(pc, null); Assar(); var com = Distancia();
                        sb.AppendLine($"{modo} | {g.Replace("pose_kb_", "")} | q{q} | {com.e * 1000:F0} / {sem.e * 1000:F0} | {com.d * 1000:F0} / {sem.d * 1000:F0}");
                        float mc = Mathf.Min(com.e, com.d), ms = Mathf.Min(sem.e, sem.d);
                        if (mc < minCom) { minCom = mc; ondeCom = $"{modo} {g} q{q}"; }
                        if (ms < minSem) { minSem = ms; ondeSem = $"{modo} {g} q{q}"; }
                    }
                }
            sb.AppendLine($"MENOR distância punho × rosto (malha): COM a correção {minCom * 1000:F0} mm ({ondeCom}); SEM a correção {minSem * 1000:F0} mm ({ondeSem})");

            // prints da manga: com e sem a correção
            var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, cena);
            var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.82f, 0.85f, 0.9f);
            cam.orthographic = true; cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f; cam.orthographicSize = 0.2f;
            var luz = new GameObject("luz"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(luz, cena); var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; luz.transform.rotation = Quaternion.Euler(40, 30, 0);
            rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt; tex = new Texture2D(900, 900, TextureFormat.RGB24, false);
            Transform O(string n) { foreach (var t in av.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            var head = O("Head");
            void Print(string nome, Transform alvo, Vector3 dir, Vector3 up)
            {
                var c = (alvo.position + head.TransformPoint(new Vector3(0, -0.06f, 0.12f))) * 0.5f;
                camGo.transform.position = c + dir * 3f; camGo.transform.rotation = Quaternion.LookRotation(-dir, up);
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(PASTA + "prints/" + nome + ".png", tex.EncodeToPNG()); sb.Append(nome).Append(' ');
            }
            var casos = new[] { ("skate", "pose_kb_jab", 1f, "RightArm", "perfilD"), ("skate", "pose_kb_jab", 6f, "LeftArm", "rosto"), ("ape", "pose_kb_jab", 6f, "LeftArm", "rosto"), ("ape", "pose_kb_direto", 6f, "RightArm", "perfilD"), ("skate", "pose_kb_uppercut", 7f, "RightArm", "perfilD") };
            foreach (var (modo, g, q, osso, vista) in casos)
                foreach (var corr in new[] { false, true })
                {
                    if (modo == "skate") { f.clipe = "pose_skate_andar"; f.quadro = 0; f.golpe = g; f.qGolpe = q; f.pesoGolpe = 1f; }
                    else { f.clipe = g; f.quadro = q; f.golpe = null; f.pesoGolpe = 0f; }
                    PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = corr; late.Invoke(pc, null); Assar();
                    var dir = vista == "rosto" ? head.forward : head.right; var a = O(osso);
                    Print($"manga_{modo}_{g.Replace("pose_kb_", "")}_q{q:0}_{vista}_{(corr ? "COM" : "SEM")}_correcao", a, dir, head.up);
                }
        }
        catch (System.Exception e) { sb.Append("ERRO ").Append(e.GetType().Name).Append(": ").Append(e.InnerException?.Message ?? e.Message); }
        finally
        {
            PoseCalculadaGenies.PUNHO_LONGE_DO_ROSTO = antes;
            if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
            if (tex != null) Object.DestroyImmediate(tex);
            foreach (var m in malhas) if (m != null) Object.DestroyImmediate(m);
            EditorSceneManager.ClosePreviewScene(cena);
        }
        File.WriteAllText(PASTA + "saida_malha_punho.txt", sb.ToString());
        var ls = sb.ToString().Split('\n'); return ls[0] + "\n" + (ls.Length > 2 ? ls[ls.Length - 2] : "") + "\n" + ls[ls.Length - 1];
    }
}

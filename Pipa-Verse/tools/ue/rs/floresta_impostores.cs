// [07/10/2026] Impostores da floresta (passo 2 do plano de desempenho, sem tirar árvore): para cada modelo de árvore da
// FlorestaReelo, fotografa a árvore de lado (fundo preto e branco → transparência exata), monta um cartão cruzado (2 planos em X)
// do tamanho da árvore e liga em Modelo.Impostor/ImpostorMaterial. Além de DistanciaImpostor a árvore é desenhada como cartão.
// Só fora do Play (câmera temporária apagada no fim).
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal; using System.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string F = "Assets/PipaVerse/Cenario/ReeloCity/Floresta/Impostores/";
    if (!AssetDatabase.IsValidFolder(F.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Floresta", "Impostores");
    var flo = GameObject.Find("ReeloCityBairros/Floresta"); var comp = flo.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
    var so = new SerializedObject(comp); var pm = so.FindProperty("Modelos");
    const int RES = 512; const int CAMADA = 31; var log = "";
    var camGo = new GameObject("_imp_cam"); var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.cullingMask = 1 << CAMADA; cam.clearFlags = CameraClearFlags.SolidColor;
    var ucd = camGo.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = false; ucd.renderShadows = false;
    var rt = new RenderTexture(RES, RES, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
    var shader = Shader.Find("Universal Render Pipeline/Lit");
    try {
        for (int i = 0; i < pm.arraySize; i++) {
            var e = pm.GetArrayElementAtIndex(i);
            if (e.FindPropertyRelative("SoPerto").boolValue) continue;                       // sub-bosque só de perto: sem cartão
            var mesh = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; if (!mesh) continue;
            var mm = e.FindPropertyRelative("Materiais"); var mats = Enumerable.Range(0, mm.arraySize).Select(k => mm.GetArrayElementAtIndex(k).objectReferenceValue as Material).ToArray();
            var go = new GameObject("_imp_arvore"); go.layer = CAMADA; go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            go.transform.position = new Vector3(0, -2000, 0);
            var b = mesh.bounds; float L = Mathf.Max(b.size.x, b.size.z), H = b.size.y, lado = Mathf.Max(L, H) * 1.04f;
            cam.orthographicSize = lado / 2f; camGo.transform.position = go.transform.position + new Vector3(b.center.x, b.center.y, b.center.z - 50f); camGo.transform.rotation = Quaternion.identity;
            cam.nearClipPlane = 1f; cam.farClipPlane = 100f;
            Color32[] Foto(Color fundo) { cam.backgroundColor = fundo; cam.Render(); var ant = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(RES, RES, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, RES, RES), 0, 0); t.Apply(); RenderTexture.active = ant; var px = t.GetPixels32(); Object.DestroyImmediate(t); return px; }
            var preto = Foto(Color.black); var branco = Foto(Color.white);
            var outp = new Color32[preto.Length];
            for (int k = 0; k < preto.Length; k++) {
                float a = 1f - ((branco[k].r - preto[k].r) + (branco[k].g - preto[k].g) + (branco[k].b - preto[k].b)) / (3f * 255f); a = Mathf.Clamp01(a);
                var c = a > 0.01f ? new Color(preto[k].r / 255f / a, preto[k].g / 255f / a, preto[k].b / 255f / a) : Color.black;
                outp[k] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), a);
            }
            Object.DestroyImmediate(go);
            var tex = new Texture2D(RES, RES, TextureFormat.RGBA32, true); tex.SetPixels32(outp); tex.Apply();
            var nome = mesh.name.Replace(".", "_");
            var png = F + nome + "_imp.png"; System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(png), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(png); var imp = (TextureImporter)AssetImporter.GetAtPath(png); imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.streamingMipmaps = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
            // cartão cruzado: a foto cobre um quadrado de 'lado' centrado no centro da árvore
            var q = new Mesh { name = nome + "_impostor" }; float h = lado / 2f; var c0 = b.center;
            q.vertices = new[] { c0 + new Vector3(-h, -h, 0), c0 + new Vector3(h, -h, 0), c0 + new Vector3(h, h, 0), c0 + new Vector3(-h, h, 0),
                                 c0 + new Vector3(0, -h, -h), c0 + new Vector3(0, -h, h), c0 + new Vector3(0, h, h), c0 + new Vector3(0, h, -h) };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            q.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
            q.normals = Enumerable.Repeat(Vector3.up, 8).ToArray(); q.RecalculateBounds();
            var qa = F + nome + "_impostor.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(qa)) AssetDatabase.DeleteAsset(qa); AssetDatabase.CreateAsset(q, qa);
            var mat = new Material(shader) { name = nome + "_impostor" }; mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_AlphaClip", 1); mat.EnableKeyword("_ALPHATEST_ON"); mat.SetFloat("_Cutoff", 0.4f); mat.SetFloat("_Cull", 0); mat.SetFloat("_Smoothness", 0.05f); mat.enableInstancing = true;
            var ma = F + nome + "_impostor.mat"; if (AssetDatabase.LoadAssetAtPath<Material>(ma)) AssetDatabase.DeleteAsset(ma); AssetDatabase.CreateAsset(mat, ma);
            e.FindPropertyRelative("Impostor").objectReferenceValue = q; e.FindPropertyRelative("ImpostorMaterial").objectReferenceValue = mat;
            log += nome + " ";
        }
        so.ApplyModifiedProperties();
    } finally { cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); }
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(flo.scene);
    return "impostores: " + log;
} }

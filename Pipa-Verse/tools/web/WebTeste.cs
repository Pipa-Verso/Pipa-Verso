#if UNITY_EDITOR
using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
namespace PipaVerse.Web
{
    /// <summary>Prova visual do simplificador: o mesmo modelo antes e depois, de longe e de perto (tools/web/prints).</summary>
    public static class WebTeste
    {
        const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/web/prints/";
        static readonly string[] Itens = {
            "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/B49_edificio_abandonado.glb",
            "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/203_genipabu_build.glb",
            "Assets/PipaVerse/Environment/Shops/ReeloBikes/Models/SM_Shop_ReeloBikes.fbx",
            "Assets/PipaVerse/Cenario/CasasNovas/Praca_Casa2.glb" };

        public static void Prints()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.72f, 0.82f); cam.farClipPlane = 2000;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            var sb = new StringBuilder();
            foreach (var p in Itens)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (pf == null) { sb.AppendLine("não achei " + p); continue; }
                var go = Object.Instantiate(pf);
                var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                string nome = Path.GetFileNameWithoutExtension(p);
                Fotos(cam, b, nome + "_antes");
                int va = 0, vd = 0;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null) continue; va += m.vertexCount;
                    if (m.vertexCount <= 1500) { vd += m.vertexCount; continue; }
                    var s = WebMalhas.NovoSimplificador(); var w = WebMalhas.Soldar(m); s.Initialize(w); s.SimplifyMesh(WebMalhas.QualidadeDe(m.vertexCount));
                    var n = WebMalhas.Soldar(s.ToMesh()); vd += n.vertexCount; mf.sharedMesh = n;
                }
                Fotos(cam, b, nome + "_depois");
                sb.AppendLine($"{nome}: {va} -> {vd} vértices ({100f * vd / Mathf.Max(1, va):F0}%)");
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(Saida + "prints.txt", sb.ToString());
        }

        static void Fotos(Camera cam, Bounds b, string nome)
        {
            float r = b.extents.magnitude;
            Foto(cam, b.center + new Vector3(0.75f, 0.35f, -1f).normalized * r * 2.1f, b.center, nome + "_longe");
            var perto = b.center + new Vector3(0, -b.extents.y * 0.5f, -b.extents.z);
            Foto(cam, perto + new Vector3(0.4f, 0.15f, -1f).normalized * Mathf.Min(r * 0.45f, 9f), perto, nome + "_perto");
        }

        static void Foto(Camera cam, Vector3 de, Vector3 para, string nome)
        {
            cam.transform.position = de; cam.transform.LookAt(para);
            var rt = new RenderTexture(960, 640, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(960, 640, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 640), 0, 0); t.Apply();
            File.WriteAllBytes(Saida + nome + ".png", t.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }
    }
}
#endif

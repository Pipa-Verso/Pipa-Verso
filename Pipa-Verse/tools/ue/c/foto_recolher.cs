var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
if (!j.PoseAtiva) return "sem pose";
var dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_recolher/";
var R = j.PoseRot;
int q = UnityEngine.Mathf.RoundToInt(j.PoseQuadro);
var vistas = new (string nome, UnityEngine.Vector3 d, float dist, float alt)[] {
    ("frente34", new UnityEngine.Vector3(-0.6f, 0.25f, 1f), 1.0f, 0.9f), ("lado_esq", new UnityEngine.Vector3(-1f, 0.15f, 0.25f), 0.9f, 0.9f),
    ("lado_dir", new UnityEngine.Vector3(1f, 0.2f, 0.3f), 0.9f, 0.9f), ("cima", new UnityEngine.Vector3(0.2f, 1f, 0.6f), 0.8f, 0.9f), ("corpo", new UnityEngine.Vector3(-0.5f, 0.15f, 1f), 3.0f, 0.75f) };
foreach (var v in vistas)
{
    var a = j.PoseOrigem + R * new UnityEngine.Vector3(0f, v.alt, v.nome == "corpo" ? 0f : 0.2f);
    var go = new UnityEngine.GameObject("CamTeste"); var cam = go.AddComponent<UnityEngine.Camera>();
    cam.transform.position = a + R * v.d.normalized * v.dist; cam.transform.LookAt(a); cam.fieldOfView = 40; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300;
    go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(0);
    var rt = new UnityEngine.RenderTexture(900, 900, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(900, 900, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 900, 900), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(dir + v.nome + "_q" + q.ToString("00") + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
    UnityEngine.Object.DestroyImmediate(tex);
    UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
}
return "q=" + q;

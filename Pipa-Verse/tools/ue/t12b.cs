static string Foto(string nome, UnityEngine.Vector3 pos, UnityEngine.Vector3 alvo, int w = 1280, int h = 800, float fov = 55f)
{
    var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
    cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 400f;
    var ad = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ad.renderPostProcessing = true;
    var rt = new UnityEngine.RenderTexture(w, h, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
    string caminho = "C:/Users/BREDA/Documents/Pipa Verse/production/qa/" + nome + ".png";
    try { cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(caminho, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex); }
    finally { UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go); }
    return caminho;
}
var g = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd").transform;
var sb = new System.Text.StringBuilder();
var alvos = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (UnityEngine.Transform t in g) alvos.Add(t.gameObject);
Foto("L_todos", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105), 640, 400);
int k = 0;
foreach (var a in alvos) { var b = a.GetComponent<UnityEngine.Renderer>().bounds; if (b.max.z < 100 || b.min.x > 40 || b.max.x < -40) continue; a.SetActive(false); Foto("L_sem_" + a.name, new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105), 640, 400); a.SetActive(true); sb.AppendLine(a.name + " " + b.min + " " + b.max); k++; }
return sb.ToString();

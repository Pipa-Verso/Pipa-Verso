var raiz = "D:/Pipa Verse/Pipa-Verse/";
var pasta = raiz + "production/qa/evidence/escadas_predios/"; System.IO.Directory.CreateDirectory(pasta);
var go = new UnityEngine.GameObject("__foto"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.1f;
var rt = new UnityEngine.RenderTexture(640, 640, 24); cam.targetTexture = rt; var tex = new UnityEngine.Texture2D(640, 640, UnityEngine.TextureFormat.RGB24, false);
int n = 0;
foreach (Newtonsoft.Json.Linq.JObject e in Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(raiz + "tools/escadas_ferro_plano.json"))["escadas"])
{
    var s = (Newtonsoft.Json.Linq.JObject)e["segmentos"][0];
    var a = new UnityEngine.Vector3((float)s["ax"], (float)s["ay"], (float)s["az"]); var d = new UnityEngine.Vector3((float)s["dx"], 0, (float)s["dz"]); var f = new UnityEngine.Vector3((float)s["fx"], 0, (float)s["fz"]);
    go.transform.position = a - d * 2.6f + f * 1.2f + UnityEngine.Vector3.up * 1.6f; go.transform.LookAt(a + d * 1.2f + UnityEngine.Vector3.up * 0.6f);
    cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 640), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(pasta + $"entrada_ferro_{(int)e["id"]}.png", tex.EncodeToPNG()); n++;
}
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
return "fotos=" + n;

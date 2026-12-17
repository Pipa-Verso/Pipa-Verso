UnityEngine.Transform gari = null;
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Moradores").transform) if (t.name.Contains("Gari")) gari = t;
var go = new UnityEngine.GameObject("cam_gari"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 45; cam.nearClipPlane = 0.05f;
var rt = new UnityEngine.RenderTexture(900, 900, 24); cam.targetTexture = rt; var tex = new UnityEngine.Texture2D(900, 900, UnityEngine.TextureFormat.RGB24, false);
var c = gari.position + UnityEngine.Vector3.up * 0.9f;
string dir = System.IO.Path.GetFullPath("../production/qa/evidence/varredor_jogo"); System.IO.Directory.CreateDirectory(dir);
int k = 0;
foreach (var d in new[]{ gari.forward + gari.right * 0.6f, -gari.right + gari.forward * 0.3f })
{
  go.transform.position = c + d.normalized * 2.8f + UnityEngine.Vector3.up * 0.3f; go.transform.LookAt(c);
  cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0,0,900,900),0,0); tex.Apply(); UnityEngine.RenderTexture.active = null;
  System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"g{System.DateTime.Now:HHmmss}_{k++}.png"), tex.EncodeToPNG());
}
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
return "ok " + gari.position;

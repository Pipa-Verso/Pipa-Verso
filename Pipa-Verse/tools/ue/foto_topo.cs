// Foto ortografica de cima da cena (x -170..170, z -250..140) + posicoes de referencia
var go = new UnityEngine.GameObject("CamTopoTmp"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.orthographic = true; cam.orthographicSize = 195f; cam.aspect = 340f / 390f; cam.nearClipPlane = 1f; cam.farClipPlane = 1000f;
go.transform.position = new UnityEngine.Vector3(0f, 400f, -55f); go.transform.rotation = UnityEngine.Quaternion.Euler(90f, 0f, 0f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.black; cam.cullingMask = -1;
var rt = new UnityEngine.RenderTexture(1360, 1560, 24); cam.targetTexture = rt; cam.Render();
UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1360, 1560, UnityEngine.TextureFormat.RGB24, false);
tex.ReadPixels(new UnityEngine.Rect(0, 0, 1360, 1560), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/fila_blender/unity_topo.png", tex.EncodeToPNG());
cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "ReeloCity/inst24_1_tri_pedra_fff4e0_1_1_n", "EscadasBlender", "ModelosCenario", "Vasos" }) {
    var t = UnityEngine.GameObject.Find(n.Split('/')[0]); if (t == null) continue; var tr = t.transform;
    if (n.Contains("/")) { tr = tr.Find(n.Split('/')[1]); }
    if (tr == null) continue;
    var rs = tr.GetComponentsInChildren<UnityEngine.Renderer>(false); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    sb.AppendLine(n + " bounds min=" + b.min.ToString("F1") + " max=" + b.max.ToString("F1") + " renderers=" + rs.Length);
}
var mc = UnityEngine.GameObject.Find("ModelosCenario").transform; int k = 0;
foreach (UnityEngine.Transform c in mc) { if (k++ >= 6) break; sb.AppendLine("MC " + c.name + " pos=" + c.position.ToString("F2") + " esc=" + c.lossyScale.ToString("F2")); }
return sb.ToString();

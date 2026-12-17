var arv = UnityEngine.GameObject.Find("ModelosCenario").transform; UnityEngine.Transform alvo = null; float best = 1e9f;
foreach (UnityEngine.Transform c in arv) { if (!c.name.StartsWith("arvore")) continue; float d = (c.position - new UnityEngine.Vector3(0, 0, -20)).sqrMagnitude; if (d < best) { best = d; alvo = c; } }
var b = alvo.GetComponentsInChildren<UnityEngine.Renderer>()[0].bounds; foreach (var r in alvo.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds);
var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.transform.position = b.center + new UnityEngine.Vector3(6, 2, 8); cam.transform.LookAt(b.center); cam.fieldOfView = 60;
var rt = new UnityEngine.RenderTexture(1200, 800, 24); cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt;
var tex = new UnityEngine.Texture2D(1200, 800, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/morro/arvore_cidade.png", tex.EncodeToPNG());
UnityEngine.RenderTexture.active = null; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
return alvo.name + " em " + alvo.position;

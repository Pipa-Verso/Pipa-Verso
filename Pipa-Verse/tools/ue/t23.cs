var ch = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600"); int L = ch.layer; ch.layer = 31;
var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.cullingMask = 1 << 31; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.magenta;
cam.transform.position = new UnityEngine.Vector3(0, 1.5f, 95); cam.transform.LookAt(new UnityEngine.Vector3(0, 0, 105)); cam.fieldOfView = 55; cam.nearClipPlane = 0.03f; cam.farClipPlane = 400;
go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
var rt = new UnityEngine.RenderTexture(640, 400, 24); cam.targetTexture = rt; cam.Render(); var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
var tex = new UnityEngine.Texture2D(640, 400, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 400), 0, 0); tex.Apply();
System.IO.File.WriteAllBytes("C:/Users/BREDA/Documents/Pipa Verse/production/qa/V_so_pedaco.png", tex.EncodeToPNG());
UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(go); ch.layer = L;
return "ok";

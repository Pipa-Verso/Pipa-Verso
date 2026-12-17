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
Foto("emenda_cima", new UnityEngine.Vector3(0, 6f, 118), new UnityEngine.Vector3(0, 0, 126), 1280, 800, 40f);
Foto("emenda_cima2", new UnityEngine.Vector3(0, 3f, 100), new UnityEngine.Vector3(0, 0, 112), 1280, 800, 30f);
var sb = new System.Text.StringBuilder();
var m = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_moldura").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
sb.AppendLine("moldura verts " + m.vertexCount + " bounds " + m.bounds);
var cam = new UnityEngine.GameObject("c").AddComponent<UnityEngine.Camera>(); cam.transform.position = new UnityEngine.Vector3(0, 1.5f, 95); cam.transform.LookAt(new UnityEngine.Vector3(0,0,105)); cam.fieldOfView = 55; cam.aspect = 1.6f;
var ray = cam.ViewportPointToRay(new UnityEngine.Vector3(0.5f, 1f - 360f/800f, 0));
sb.AppendLine("raio dir " + ray.direction + " toca y=0 em z=" + (ray.origin.z + ray.direction.z * (-ray.origin.y / ray.direction.y)));
UnityEngine.Object.DestroyImmediate(cam.gameObject);
return sb.ToString();

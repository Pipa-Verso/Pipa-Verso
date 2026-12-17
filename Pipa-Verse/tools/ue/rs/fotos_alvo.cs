// Fotos de conferência (fora do Play), com pós-processamento. tools/malha/unity/fotos.json:
// [{"n": nome, "obj": caminho ou nome do objeto (opcional), "p": [x,y,z] (opcional), "alvo": [x,y,z] (opcional), "dist": m, "alt": m, "ang": graus, "fov": 60}]
// com "obj": a câmera fica a "dist" do centro do objeto, "alt" acima, no ângulo "ang" (0 = do sul), olhando para ele.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal; using Newtonsoft.Json.Linq; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var P = "D:/Pipa Verse/Pipa-Verse/tools/malha/"; var J = JArray.Parse(System.IO.File.ReadAllText(P + "unity/fotos.json"));
  System.IO.Directory.CreateDirectory(P + "qa_unity/");
  var go = new GameObject("_foto_temp"); var cam = go.AddComponent<Camera>(); cam.farClipPlane = 3000; cam.nearClipPlane = 0.05f;
  var ucd = go.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ucd.antialiasingQuality = AntialiasingQuality.High;
  var log = "";
  try {
    foreach (JObject v in J) {
      Vector3 alvo, pos;
      if (v["obj"] != null) {
        var nome = (string)v["obj"]; var t = GameObject.Find(nome);
        if (!t) t = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => x.name == nome).Select(x => x.gameObject).FirstOrDefault();
        if (!t) { log += (string)v["n"] + ": sem " + nome + "; "; continue; }
        var rs = t.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.transform.position, Vector3.one); foreach (var r in rs) b.Encapsulate(r.bounds);
        alvo = b.center; float d = (float?)v["dist"] ?? b.extents.magnitude * 2.2f, a = (float?)v["alt"] ?? 2f, ang = (float?)v["ang"] ?? 0f;
        pos = alvo + Quaternion.Euler(0, ang, 0) * new Vector3(0, 0, -d); pos.y = alvo.y + a;
      } else { pos = new Vector3((float)v["p"][0], (float)v["p"][1], (float)v["p"][2]); alvo = new Vector3((float)v["alvo"][0], (float)v["alvo"][1], (float)v["alvo"][2]); }
      int W = 1280, H = 800; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.fieldOfView = (float?)v["fov"] ?? 60f;
      go.transform.position = pos; go.transform.LookAt(alvo);
      var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
      UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
      var ant = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = ant;
      System.IO.File.WriteAllBytes(P + "qa_unity/" + (string)v["n"] + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
      log += (string)v["n"] + " ok; ";
    }
  } finally { Object.DestroyImmediate(go); }
  return log;
} }

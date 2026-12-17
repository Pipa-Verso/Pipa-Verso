using UnityEngine; using UnityEditor; using System.Linq;
// T08: fotos em modo de edição de plantas já usadas no jogo (referência para reaproveitar). Câmera temporária apagada no fim.
public static class Script { public static string Run() {
  string s = "";
  var nomes = new[]{"Planta_strelitzia","Planta_monstera","Planta_dypsis","Canteiro_palma_038","Jardineira_planta_3"};
  var go = new GameObject("t08_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 40; c.nearClipPlane = 0.05f; c.farClipPlane = 400;
  foreach (var n in nomes) {
    var t = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(x => x.name == n); if (!t) { s += n + " nao achei\n"; continue; }
    var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { s += n + " sem renderer\n"; continue; }
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var mf = t.GetComponentInChildren<MeshFilter>(); s += $"{n}: pos {t.position.ToString("F1")} bounds {b.size.ToString("F2")} mesh {(mf?mf.sharedMesh.name+" v="+mf.sharedMesh.vertexCount:"-")} mats {string.Join(",", rs[0].sharedMaterials.Select(m=>m?m.name+"/"+(m.mainTexture?m.mainTexture.name:"semtex"):"null"))} pai {t.parent?.name}\n";
    float d = Mathf.Clamp(b.size.magnitude * 1.3f, 1.5f, 60f); go.transform.position = b.center + new Vector3(0.6f, 0.5f, -0.6f).normalized * d; go.transform.LookAt(b.center);
    Foto(c, "ref_" + n);
  }
  // vista larga da praça (onde estão os arbustos de icosfera)
  go.transform.position = new Vector3(795, 8, 95); go.transform.LookAt(new Vector3(803, 0, 108)); Foto(c, "antes_praca_larga");
  Object.DestroyImmediate(go); return s;
}
static void Foto(Camera c, string n) {
  var rt = RenderTexture.GetTemporary(1200, 800, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
  var t = new Texture2D(1200, 800, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); t.Apply();
  System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/fotos/" + n + ".png", t.EncodeToPNG());
  RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
}
}

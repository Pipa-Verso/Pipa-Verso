using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 29/10 T30: foto ISOLADA (só a unidade + um plano no y da base) em MODO DE EDIÇÃO; muda a camada só durante a foto e devolve na mesma chamada (nada é salvo).
// @ARG@ = pasta|prefixo|caminho1|...
public static class Script {
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var a = "@ARG@".Split('|'); string pasta = a[0], pre = a[1]; string saida = "";
    var go = new GameObject("t30_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    var main = Camera.main; if (main) c.CopyFrom(main); c.fieldOfView = 40; c.nearClipPlane = 0.1f; c.farClipPlane = 3000; c.cullingMask = 1 << 31; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
    var chao = GameObject.CreatePrimitive(PrimitiveType.Plane); chao.hideFlags = HideFlags.HideAndDontSave; chao.layer = 31; Object.DestroyImmediate(chao.GetComponent<Collider>());
    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); mat.color = new Color(0.35f, 0.35f, 0.3f); chao.GetComponent<Renderer>().sharedMaterial = mat;
    try {
    for (int k = 2; k < a.Length; k++) {
      var u = GameObject.Find(a[k]); if (!u) { saida += "NAO:" + a[k] + " "; continue; }
      var rends = u.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      var orig = rends.Select(r => r.gameObject.layer).ToArray(); var lgs = u.GetComponentsInChildren<LODGroup>(); foreach (var lg in lgs) lg.ForceLOD(0);
      try {
        foreach (var r in rends) r.gameObject.layer = 31;
        // chão de referência = y 0,15 (calçada) para ver vão/enterrado
        chao.transform.position = new Vector3(b.center.x, 0.15f, b.center.z); chao.transform.localScale = Vector3.one * (b.size.magnitude / 4f);
        var nome = a[k].Substring(a[k].LastIndexOf('/') + 1); if (nome.Length > 30) nome = nome.Substring(0, 30);
        float R = b.size.magnitude * 1.25f; int j = 0;
        foreach (var dir in new[] { new Vector3(1, 0, 0.35f), new Vector3(-0.35f, 0, 1) }) {
          var d = dir.normalized; go.transform.position = new Vector3(b.center.x, 0.15f + 1.2f, b.center.z) + d * R;
          go.transform.LookAt(new Vector3(b.center.x, b.center.y, b.center.z));
          var rt = RenderTexture.GetTemporary(960, 720, 24); c.targetTexture = rt; c.Render();
          RenderTexture.active = rt; var t = new Texture2D(960, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); t.Apply();
          System.IO.File.WriteAllBytes(pasta + "/" + pre + "_" + nome + "_" + j++ + ".jpg", t.EncodeToJPG(85));
          RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
        }
        saida += nome + " ";
      } finally { for (int i = 0; i < rends.Length; i++) rends[i].gameObject.layer = orig[i]; foreach (var lg in lgs) lg.ForceLOD(-1); }
    }
    } finally { Object.DestroyImmediate(go); Object.DestroyImmediate(chao); Object.DestroyImmediate(mat); }
    return saida;
  }
}

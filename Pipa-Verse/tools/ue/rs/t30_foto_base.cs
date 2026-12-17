using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 29/10 T30: foto da BASE de cada prédio em MODO DE EDIÇÃO (câmera temporária HideAndDontSave; proibido em Play).
// Câmera na altura dos olhos no lado mais livre, olhando o pé da fachada. @ARG@ = pasta|prefixo|caminho1|caminho2...
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var a = "@ARG@".Split('|'); string pasta = a[0], pre = a[1]; string saida = "";
    var go = new GameObject("t30_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    var main = Camera.main; if (main) c.CopyFrom(main); c.fieldOfView = 60; c.nearClipPlane = 0.1f; c.farClipPlane = 2000;
    try {
    for (int k = 2; k < a.Length; k++) {
      var u = GameObject.Find(a[k]); if (!u) { saida += "NAO:" + a[k] + " "; continue; }
      var rends = u.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      var own = new HashSet<Collider>(u.GetComponentsInChildren<Collider>());
      float melhor = -1; Vector3 bd = Vector3.forward, fach = b.center;
      for (int i = 0; i < 16; i++) { float an = i * 22.5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z; var f = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z) + d * ext;
        float livre = 40f; foreach (var h in Physics.RaycastAll(f + d * 0.3f, d, 40f, MASK, QueryTriggerInteraction.Ignore)) if (!own.Contains(h.collider)) livre = Mathf.Min(livre, h.distance);
        if (livre > melhor) { melhor = livre; bd = d; fach = f; } }
      float dist = Mathf.Clamp(melhor - 1f, 6f, 22f);
      var nome = a[k].Substring(a[k].LastIndexOf('/') + 1); if (nome.Length > 30) nome = nome.Substring(0, 30);
      foreach (var lado in new[] { 0f, 1f }) {
        var cam = fach + bd * dist + Vector3.Cross(Vector3.up, bd) * (lado * dist * 0.6f); cam.y = b.min.y + 1.7f;
        go.transform.position = cam; go.transform.LookAt(new Vector3(fach.x, b.min.y + 1.0f, fach.z));
        var rt = RenderTexture.GetTemporary(1280, 720, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply();
        System.IO.File.WriteAllBytes(pasta + "/" + pre + "_" + nome + "_" + (int)lado + ".jpg", t.EncodeToJPG(88));
        RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
      saida += nome + "(livre " + melhor.ToString("F0") + ") ";
    }
    } finally { Object.DestroyImmediate(go); }
    return saida;
  }
}

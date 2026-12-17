using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 29/10 T31: foto de RUA (cena inteira, modo de edição, nada é salvo) ANTES e DEPOIS de cada troca: o novo entra temporário no lote,
// o antigo só fica com os renderers desligados durante a foto e volta na mesma chamada. @ARG@ = pasta|velho>novo>x>z>giro;...
public static class Script {
  static bool EhLod(Renderer r) { for (var t = r.transform; t; t = t.parent) if (t.name == "LOD1" || t.name.Contains("_LOD1")) return true; return false; }
  static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !EhLod(r)).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  static void Foto(Camera c, string arq) { var rt = RenderTexture.GetTemporary(1280, 720, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); System.IO.File.WriteAllBytes(arq, t.EncodeToJPG(88));
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var I = System.Globalization.CultureInfo.InvariantCulture; var a0 = "@ARG@".Split('|'); var r = "";
    var pai = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro/PrediosNovos");
    var go = new GameObject("t31_cam_rua"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); var main = Camera.main; if (main) c.CopyFrom(main);
    c.fieldOfView = 60; c.nearClipPlane = 0.2f; c.farClipPlane = 2500; c.targetTexture = null;
    try {
      foreach (var it in a0[1].Split(';').Where(s => s.Contains(">"))) {
        var p = it.Split('>'); var velho = pai.Find("Predio_" + p[0]); if (!velho) continue;
        var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/T31/" + p[1] + ".glb"); if (!pre) continue;
        var bv = B(velho.gameObject); float giro = float.Parse(p[4], I);
        var fr = Quaternion.Euler(0, giro, 0) * Vector3.forward; var lado = Quaternion.Euler(0, 90, 0) * fr;
        float dist = Mathf.Max(bv.size.y * 0.9f, 22f);
        go.transform.position = new Vector3(bv.center.x, 1.7f, bv.center.z) + fr * dist + lado * dist * 0.35f;
        go.transform.LookAt(new Vector3(bv.center.x, Mathf.Min(bv.size.y * 0.45f, 14f), bv.center.z));
        var nome = p[0].Length > 22 ? p[0].Substring(0, 22) : p[0];
        Foto(c, a0[0] + "/rua_antes_" + nome + ".jpg");
        var rs = velho.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled).ToArray(); foreach (var x in rs) x.enabled = false;
        var n = Object.Instantiate(pre); n.hideFlags = HideFlags.DontSave;
        try {
          n.transform.SetPositionAndRotation(new Vector3(float.Parse(p[2], I), 0, float.Parse(p[3], I)), Quaternion.Euler(0, giro, 0));
          var bn = B(n); float baseY = bv.min.y < -0.25f ? 0.15f : bv.min.y; n.transform.position += Vector3.up * (baseY - bn.min.y);
          Foto(c, a0[0] + "/rua_depois_" + nome + ".jpg"); r += nome + " ";
        } finally { Object.DestroyImmediate(n); foreach (var x in rs) x.enabled = true; }
      }
    } finally { Object.DestroyImmediate(go); }
    return r;
  }
}

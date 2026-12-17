using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 T31: PRÉVIA (nada é salvo): importa os 12 prédios novos (PrediosCentro/T31), põe cada um TEMPORARIAMENTE no lote do antigo
// (centro/giro do gerador; base = base do antigo, ou o chão por raio se o antigo estava enterrado), mede o chão sob a planta e o que encosta
// nos vizinhos, e tira 2 fotos isoladas no mesmo enquadramento do levantamento. Depois apaga as cópias temporárias.
// @ARG@ = pasta|velho>novo>x>z>giro;...
public static class Script {
  static bool EhLod(Renderer r) { for (var t = r.transform; t; t = t.parent) if (t.name == "LOD1" || t.name.Contains("_LOD1") || t.name == "Longe") return true; return false; }
  static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !EhLod(r)).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var I = System.Globalization.CultureInfo.InvariantCulture; var a0 = "@ARG@".Split('|'); string pasta = a0[0]; var sb = new StringBuilder();
    AssetDatabase.Refresh();
    var pai = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro/PrediosNovos");
    var go = new GameObject("t31_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    var main = Camera.main; if (main) c.CopyFrom(main); c.fieldOfView = 40; c.nearClipPlane = 0.1f; c.farClipPlane = 3000; c.cullingMask = 1 << 31; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
    var chao = GameObject.CreatePrimitive(PrimitiveType.Plane); chao.hideFlags = HideFlags.HideAndDontSave; chao.layer = 31; Object.DestroyImmediate(chao.GetComponent<Collider>());
    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); mat.color = new Color(0.35f, 0.35f, 0.3f); chao.GetComponent<Renderer>().sharedMaterial = mat;
    try {
      foreach (var it in a0[1].Split(';').Where(s => s.Contains(">"))) {
        var p = it.Split('>'); var velho = pai.Find("Predio_" + p[0]); if (!velho) { sb.Append("NAO " + p[0] + " | "); continue; }
        var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/T31/" + p[1] + ".glb"); if (!pre) { sb.Append("SEM " + p[1] + " | "); continue; }
        var bv = B(velho.gameObject);
        var n = Object.Instantiate(pre); n.hideFlags = HideFlags.DontSave;
        float x = float.Parse(p[2], I), z = float.Parse(p[3], I), giro = float.Parse(p[4], I);
        // chão: raio de cima em 9 pontos da planta antiga, ignorando o próprio prédio antigo
        var donos = velho.GetComponentsInChildren<Collider>(true).ToHashSet(); var ys = new List<float>();
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) {
          var o = new Vector3(bv.center.x + i * bv.extents.x * 0.8f, bv.max.y + 5, bv.center.z + j * bv.extents.z * 0.8f);
          foreach (var h in Physics.RaycastAll(o, Vector3.down, bv.size.y + 30, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!donos.Contains(h.collider)) { ys.Add(h.point.y); break; } }
        float chaoMin = ys.Count > 0 ? ys.Min() : bv.min.y, chaoMax = ys.Count > 0 ? ys.Max() : bv.min.y;
        float baseY = bv.min.y < chaoMin - 0.25f ? chaoMin : bv.min.y;
        n.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, giro, 0));
        var bn = B(n); n.transform.position += Vector3.up * (baseY - bn.min.y); bn = B(n);
        long tri = n.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh).Sum(m => (long)m.sharedMesh.triangles.LongLength / 3);
        // vizinhos dentro da caixa do corpo (sem sacadas: 0,9 da caixa), excluindo o antigo
        var viz = Physics.OverlapBox(bn.center + Vector3.up * 0.5f, new Vector3(bn.extents.x * 0.9f, bn.extents.y - 0.6f, bn.extents.z * 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
          .Where(k => !donos.Contains(k)).Select(k => k.transform.root == k.transform ? k.name : k.transform.parent ? k.transform.parent.name + "/" + k.name : k.name).Distinct().Take(6).ToArray();
        sb.Append($"{p[0]}->{p[1]}: tri {tri}, novo {bn.size.x:F1}x{bn.size.y:F1}x{bn.size.z:F1} base {bn.min.y:F2} (antigo {bv.min.y:F2}; chão sob a planta {chaoMin:F2}..{chaoMax:F2}), encosta: [{string.Join(", ", viz)}] | ");
        foreach (var t in n.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
        chao.transform.position = new Vector3(bn.center.x, baseY, bn.center.z); chao.transform.localScale = Vector3.one * (bv.size.magnitude / 4f);
        float R = bv.size.magnitude * 1.25f; int jj = 0;
        foreach (var dir in new[] { new Vector3(1, 0, 0.35f), new Vector3(-0.35f, 0, 1) }) {
          var d = dir.normalized; go.transform.position = new Vector3(bv.center.x, 0.15f + 1.2f, bv.center.z) + d * R;
          go.transform.LookAt(new Vector3(bv.center.x, bv.center.y, bv.center.z));
          var rt = RenderTexture.GetTemporary(960, 720, 24); c.targetTexture = rt; c.Render();
          RenderTexture.active = rt; var tx = new Texture2D(960, 720, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tx.Apply();
          var nome = "Predio_" + p[0]; if (nome.Length > 30) nome = nome.Substring(0, 30);
          System.IO.File.WriteAllBytes(pasta + "/depois_" + nome + "_" + jj++ + ".jpg", tx.EncodeToJPG(85));
          RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx); }
        Object.DestroyImmediate(n);
      }
    } finally { Object.DestroyImmediate(go); Object.DestroyImmediate(chao); Object.DestroyImmediate(mat); }
    return sb.ToString();
  }
}

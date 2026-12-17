// T08 integração — SÓ LÊ: fotos em MODO DE EDIÇÃO (câmera temporária HideAndDontSave, apagada no fim; nunca em Play).
// ARG = prefixo|nome:caminho_do_objeto:dist:altura:dx:dz|...   (alvo = centro dos renderers do objeto e filhos)
//    ou  prefixo|nome:@x,y,z:camx,camy,camz|...                (vista fixa)
using UnityEngine; using UnityEditor; using System.Linq; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
  var CI = CultureInfo.InvariantCulture; var a = "depois|praca_larga:@803,0,108:795,8,95|canteiro_vermelha_0124:@801.5,0.55,107.5:804.3,1.7,110.2|canteiro_branca_0396:@877.2,0.55,67.7:880,1.7,70.4|borda_calcada_0449:@915.7,0.6,36.3:918.6,1.6,33.4|jardineira_sudeste:@864,0.9,-24:867.5,2.6,-29.5|arbustoA_0937:@777.3,0.8,-39:780.5,1.8,-36|parque_bosque_83:@642.5,0.6,354.4:646.5,2,357.5|parque_bosque_119:@760.1,0.7,279.5:763.2,2,282.5|praca_altura_jogador:@815,0.6,100:803,1.7,92|calcada_0687:ReeloCityBairros/Bairro_Praca/Arbusto_0687:2.5:1.2:1:-1|vestiario_0410:ReeloCityBairros/Bairro_Praca/Arbusto_0410:3:1.2:1:1".Split('|'); string pre = a[0];
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/fotos/integracao/";
  System.IO.Directory.CreateDirectory(OUT);
  var go = new GameObject("t08i_tmp_cam"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 50; c.nearClipPlane = 0.05f; c.farClipPlane = 600;
  string s = "";
  try {
    foreach (var item in a.Skip(1)) {
      var p = item.Split(':'); Vector3 alvo, cam;
      if (p[1].StartsWith("@")) { alvo = V(p[1].Substring(1)); cam = V(p[2]); }
      else {
        var o = GameObject.Find("/" + p[1]); if (!o) { s += "nao achei " + p[1] + "\n"; continue; }
        var rs = o.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(o.transform.position, Vector3.one); foreach (var r in rs) b.Encapsulate(r.bounds);
        if (rs.Length == 0) b = new Bounds(o.transform.position + Vector3.up * 0.4f, Vector3.one);
        alvo = b.center; float d = float.Parse(p[2], CI), h = float.Parse(p[3], CI), dx = float.Parse(p[4], CI), dz = float.Parse(p[5], CI);
        cam = alvo + new Vector3(dx, 0, dz).normalized * d + Vector3.up * h; }
      go.transform.position = cam; go.transform.LookAt(alvo);
      var rt = RenderTexture.GetTemporary(1400, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
      var t = new Texture2D(1400, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); t.Apply();
      var f = OUT + pre + "_" + p[0] + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally { RenderTexture.active = null; Object.DestroyImmediate(go); }
  return s;
}
  static Vector3 V(string s) { var q = s.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(q[0], q[1], q[2]); }
}

using UnityEngine; using System.Text; using System.Linq; using System.Globalization;
// 29/10 T30: SÓ LEITURA — cadeia de transforms (local) da raiz de cada prédio novo até as malhas
public static class Script { public static string Run() { var sb = new StringBuilder(); var I = CultureInfo.InvariantCulture;
  var pai = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos");
  foreach (Transform u in pai.transform) { sb.AppendLine("## " + u.name);
    void Rec(Transform t, int d) { if (d > 6 || t.name == "LOD1") return; var q = t.localRotation; var p = t.localPosition; var s = t.localScale;
      sb.AppendLine(new string(' ', d) + t.name + string.Format(I, " p=({0:F3},{1:F3},{2:F3}) q=({3:F4},{4:F4},{5:F4},{6:F4}) s=({7:F4},{8:F4},{9:F4}) mesh={10}", p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z, t.GetComponent<MeshFilter>() ? 1 : 0));
      if (t.GetComponent<MeshFilter>()) return; foreach (Transform c in t) Rec(c, d + 1); }
    foreach (Transform c in u) Rec(c, 1); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/cadeia.txt", sb.ToString()); return "ok"; } }

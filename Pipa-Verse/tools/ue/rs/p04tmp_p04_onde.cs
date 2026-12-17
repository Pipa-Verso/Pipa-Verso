// 25/11/2026 (P04 final2): posição "x y z" (chão, 1 m ao lado) do primeiro Personagem cujo nome contém Vendedora da loja de roupas (ex.: Digo), para o "tp" do censo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Globalization;
public static class Script { const string ARG = "Vendedora da loja de roupas";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && x.name.Contains(ARG));
    if (p == null) { var t = GameObject.Find(ARG); if (t == null) return "não achado"; var q = t.transform.position + t.transform.right * 1.5f; return string.Format(CultureInfo.InvariantCulture, "POS {0:F1} {1:F1} {2:F1}", q.x, q.y + 0.5f, q.z); }
    var v = p.transform.position + p.transform.right * 1.5f;
    return string.Format(CultureInfo.InvariantCulture, "POS {0:F1} {1:F1} {2:F1}", v.x, v.y + 0.5f, v.z);
  }
}

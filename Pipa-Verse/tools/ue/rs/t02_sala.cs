// 21/10/2026 — T02: LEITURA (não grava): carretel do quarto do adulto e vizinhos (caixa, foto, cama), em mundo.
using UnityEngine; using UnityEditor; using System.Text; using System.Globalization;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var raiz = GameObject.Find("Interiores"); if (raiz == null) return "sem Interiores";
    var sala = raiz.transform.Find("Interior_prologo_adulto"); if (sala == null) return "sem sala";
    var e = sala.Find("entrada"); sb.Append($"entrada {e.position.ToString("F3")} fwd {e.forward.ToString("F3")}\n");
    foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) {
      var b = r.bounds; if ((b.center - sala.position).sqrMagnitude > 1e6f) continue;
      string n = r.name;
      if (!(n.StartsWith("Carretel") || n.StartsWith("Caixa") || n.StartsWith("Foto") || n.StartsWith("Pipinha") || n.StartsWith("Papel") || n.StartsWith("Cama") || n.StartsWith("Chao") || n.StartsWith("Piso"))) continue;
      var t = r.transform;
      sb.Append($"{GetPath(t, sala)} | ativo={r.gameObject.activeInHierarchy} en={r.enabled} | c={b.center.ToString("F4")} ext={b.extents.ToString("F4")} | pos={t.position.ToString("F4")} rot={t.rotation.eulerAngles.ToString("F2")} esc={t.lossyScale.ToString("F4")} | col={(r.GetComponent<Collider>()!=null)}\n");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T02_girar_carretel/v3/sala_carretel.txt", sb.ToString());
    return sb.ToString();
  }
  static string GetPath(Transform t, Transform ate) { var s = t.name; while (t.parent != null && t.parent != ate) { t = t.parent; s = t.name + "/" + s; } return s; }
}

using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && (t.name.Contains("G121_Placa") || t.name.Contains("G122_Placa") || t.name.Contains("G129_Placa")))) {
        string c = t.name; var p = t.parent; while (p) { c = p.name + "/" + c; p = p.parent; }
        var r = t.GetComponent<Renderer>(); sb.AppendLine($"{c} ativoHier={t.gameObject.activeInHierarchy} bounds={(r ? r.bounds.center.ToString() : "-")}");
    }
    return sb.ToString();
} }

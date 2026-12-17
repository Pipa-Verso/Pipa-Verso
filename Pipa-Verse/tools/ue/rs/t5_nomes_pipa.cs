using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var g = PipaVerse.Pipa.ConstruirMalha(Color.white, vitrine: true, modeloRef: "Plastico_azul");
  var sb = new StringBuilder();
  foreach (var r in g.GetComponentsInChildren<Renderer>(true)) sb.Append(r.name + "(" + (r.transform.parent ? r.transform.parent.name : "") + ") ");
  Object.Destroy(g); return sb.ToString(); } }

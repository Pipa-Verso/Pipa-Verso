var sb = new System.Text.StringBuilder();
foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
  if (r.name.StartsWith("Escadas")) { sb.AppendLine(r.name + " ativo=" + r.activeSelf + " filhos=" + r.transform.childCount + " primeiro=" + r.transform.GetChild(0).name + " @" + r.transform.GetChild(0).GetComponent<UnityEngine.Renderer>()?.bounds.center); }
var ep = UnityEngine.GameObject.Find("EscadaPredio_000");
if (ep != null) { var b = ep.GetComponent<UnityEngine.Renderer>().bounds; sb.AppendLine("EP000 " + b.center + " " + b.size);
  sb.AppendLine(Foto("escada_predio_000_a", b.center + new UnityEngine.Vector3(6, 2, 6), b.center));
  sb.AppendLine(Foto("escada_predio_000_b", b.center + new UnityEngine.Vector3(-7, 1, -3), b.center)); }
return sb.ToString();

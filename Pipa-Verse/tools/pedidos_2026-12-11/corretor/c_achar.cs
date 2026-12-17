// lista objetos da cena aberta cujo nome contém ARG (ou "pos x;z;r" = renderers cujo centro está a r m do ponto xz)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  string a = "@ARG@"; var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  if (a.StartsWith("pos ")) { var p = a.Substring(4).Split(';'); float x = float.Parse(p[0],ci), z = float.Parse(p[1],ci), r = float.Parse(p[2],ci);
    foreach (var re in rs.Where(q => { var c = q.bounds.center; return (c.x-x)*(c.x-x)+(c.z-z)*(c.z-z) < r*r; }).OrderBy(q=>q.bounds.size.magnitude).Take(80))
      sb.Append($"{Caminho(re.transform)} c={re.bounds.center.ToString("F2")} s={re.bounds.size.ToString("F2")} || ");
    return sb.ToString(); }
  foreach (var re in rs.Where(q => q.name.Contains(a)).Take(60)) sb.Append($"{Caminho(re.transform)} c={re.bounds.center.ToString("F2")} s={re.bounds.size.ToString("F2")} on={re.gameObject.activeInHierarchy} || ");
  return sb.ToString(); }
  static string Caminho(Transform t) { var s = t.name; for (int i=0;i<4 && t.parent!=null;i++){ t=t.parent; s = t.name+"/"+s; } return s; } }

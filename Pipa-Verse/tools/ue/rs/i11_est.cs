using System.Reflection;
public static class Script { public static string Run() {
  var F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
  object G(string n){ var f=j.GetType().GetField(n,F); return f!=null?f.GetValue(j):"(sem campo)"; }
  var dl = G("dialogo"); var inv = G("inventario");
  string P(object o,string n){ if(o==null) return "null"; var p=o.GetType().GetProperty(n,F); return p!=null? (p.GetValue(o)+"") : "?"; }
  return $"tela={G("tela")} dialogo.Ativo={P(dl,"Ativo")} inv.Aberto={P(inv,"Aberto")} cg={(G("criacaoGenies")!=null)} gr={G("guardaRoupaAberto")} cam={UnityEngine.Camera.main?.name} pos={UnityEngine.Camera.main?.transform.position}";
} }

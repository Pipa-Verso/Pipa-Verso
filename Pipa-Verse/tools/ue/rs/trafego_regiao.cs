using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 public static string Run() { var c = new Vector3(-120, 0, 40);
  return string.Join(" | ", PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f && (x.pos - c).magnitude < 45).Select(m => $"{m.name.Replace("Trafego_","")} p{F(m,"parado"):0} regras{(float)m.GetType().GetMethod("Regras",BF).Invoke(m,new object[]{20f}):0.0} vis{m.GetType().GetMethod("Visivel",BF).Invoke(m,null)} {(m.Atual.conexao ? "conv:" + m.Atual.tipo : m.Atual.classe)}#{m.Atual.id} @{m.pos.x:0},{m.pos.z:0}")); } }

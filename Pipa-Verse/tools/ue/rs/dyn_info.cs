using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var nome in new[] { "DynamicsStructure", "DynamicsParticle", "DynamicsLink" }) {
    var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).FirstOrDefault(x => x.Name == nome);
    if (t == null) { sb.Append(nome + " não achado; "); continue; }
    var ordem = t.GetCustomAttributes(true).Select(a => a.GetType().Name + (a is DefaultExecutionOrder d ? "(" + d.order + ")" : "")).ToArray();
    var metodos = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).Distinct();
    var campos = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(f => f.FieldType.Name + " " + f.Name).Take(30);
    sb.Append($"<{t.FullName} [{string.Join(",", ordem)}] métodos: {string.Join(",", metodos)} | campos: {string.Join(",", campos)}> ");
  }
  return sb.ToString(); } }

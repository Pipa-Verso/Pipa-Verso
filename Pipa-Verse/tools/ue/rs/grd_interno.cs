// 05/11/2026 (agente J): quantos renderizadores o GPU Resident Drawer registrou de fato (reflexão no core RP)
using System; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public; var sb = new StringBuilder();
  var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Rendering.GPUResidentDrawer")).First(x => x != null);
  var inst = t.GetField("s_Instance", F)?.GetValue(null); sb.Append("instancia=" + (inst != null) + "; ");
  if (inst == null) return sb.ToString();
  void Dump(object o, string pre, int prof) { if (o == null || prof > 2) return; foreach (var f in o.GetType().GetFields(F)) { if (f.IsStatic) continue; object v; try { v = f.GetValue(o); } catch { continue; }
      if (v is int || v is uint || v is bool) sb.Append($"{pre}{f.Name}={v}; ");
      else if (v != null && (f.FieldType.Name.Contains("Context") || f.FieldType.Name.Contains("Batcher") || f.FieldType.Name.Contains("InstanceData"))) Dump(v, pre + f.Name + ".", prof + 1);
      if (v is System.Collections.ICollection c) sb.Append($"{pre}{f.Name}.Count={c.Count}; "); } }
  Dump(inst, "", 0); return sb.ToString();
} }

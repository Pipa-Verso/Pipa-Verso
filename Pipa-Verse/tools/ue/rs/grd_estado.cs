// 20/10/2026: o GPU Resident Drawer está ligado de verdade? (reflexão nos métodos internos do pacote core)
using System; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Rendering.GPUResidentDrawer")).FirstOrDefault(x => x != null);
  if (t == null) return "tipo GPUResidentDrawer não achado";
  var F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  bool on = (bool)t.GetMethod("IsEnabled", F).Invoke(null, null);
  var get = t.GetMethod("GetGlobalSettingsFromRPAsset", F); var st = get.Invoke(null, null);
  string msg = "?"; object sev = null;
  var val = t.GetMethods(F).FirstOrDefault(m => m.Name == "IsGPUResidentDrawerSupportedBySRP" && m.GetParameters().Length == 3);
  if (val != null) { var args = new object[] { st, null, null }; bool ok = (bool)val.Invoke(null, args); msg = ok + " " + args[1]; }
  return $"GRD ligado={on}; suportado={msg}; modo={st.GetType().GetField("mode")?.GetValue(st)}";
} }

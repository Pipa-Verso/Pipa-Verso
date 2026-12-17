// o12b: liga gravadores de tempo (ProfilerRecorder) da animação; guardados no AppDomain para o o12b_prof_ler.cs ler depois
using System.Collections.Generic; using Unity.Profiling; using UnityEngine;
public static class Script { public static string Run() {
  var achou = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(achou);
  var nomes = new List<string>();
  foreach (var h in achou) { var d = ProfilerRecorderHandle.GetDescription(h); var n = d.Name;
    if (n.StartsWith("PV.Lod") || n.Contains("Animator") || n.Contains("Director") || n == "PlayerLoop" || n.Contains("SkinnedMesh") || n.Contains("MeshSkinning")) nomes.Add(n + "|" + d.Category.Name); }
  var ant = System.AppDomain.CurrentDomain.GetData("o12b_rec") as List<ProfilerRecorder>; if (ant != null) foreach (var r in ant) r.Dispose();
  var recs = new List<ProfilerRecorder>(); var usados = new List<string>();
  foreach (var nc in nomes) { var p = nc.Split('|'); var cat = new ProfilerCategory(p[1]);
    if (usados.Contains(p[0])) continue; usados.Add(p[0]); recs.Add(ProfilerRecorder.StartNew(cat, p[0], 300)); }
  System.AppDomain.CurrentDomain.SetData("o12b_rec", recs); System.AppDomain.CurrentDomain.SetData("o12b_nomes", usados);
  return "gravando " + usados.Count + ": " + string.Join(", ", usados);
} }

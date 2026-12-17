// 04/11/2026: lê os quadros gravados pelo profiler do editor e soma o tempo de cada script (filhos de *BehaviourUpdate) e do desenho
using UnityEngine; using UnityEditorInternal; using UnityEditor.Profiling; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  ProfilerDriver.enabled = false;
  int a = ProfilerDriver.firstFrameIndex, b = ProfilerDriver.lastFrameIndex; if (a < 0) return "sem quadros";
  var tot = new Dictionary<string,double>(); var pior = new Dictionary<string,double>(); int n = 0;
  string[] pais = { "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "RenderLoop.ScheduleDraw", "Inl_RenderCameraStack", "PreUpdate.SendMouseEvents", "Update.ScriptRunDelayedDynamicFrameRate", "CoroutinesDelayedCalls" };
  for (int f = a; f <= b; f++) {
    using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false)) {
      if (v == null || !v.valid) continue; n++;
      var pilha = new List<int>(); var filhos = new List<int>(); pilha.Add(v.GetRootItemID());
      while (pilha.Count > 0) { int id = pilha[pilha.Count-1]; pilha.RemoveAt(pilha.Count-1);
        string nome = v.GetItemName(id); v.GetItemChildren(id, filhos);
        bool pai = pais.Contains(nome) || nome.StartsWith("PV.") || nome.Contains("Jogo.Update()");
        foreach (var c in filhos) { if (pai) { string k = nome.Replace("BehaviourUpdate","") + " > " + v.GetItemName(c); double ms = v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime);
            tot[k] = (tot.TryGetValue(k, out var t) ? t : 0) + ms; if (!pior.TryGetValue(k, out var p) || ms > p) pior[k] = ms; }
          pilha.Add(c); }
      }
    }
  }
  var sb = new StringBuilder(); sb.AppendLine($"{n} quadros (ms médio | pior)");
  foreach (var k in tot.OrderByDescending(k=>k.Value).Take(70)) sb.AppendLine($"{k.Value/n,7:F2} | {pior[k.Key],7:F1} | {k.Key}");
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/desempenho_scripts2.txt", sb.ToString());
  return sb.ToString();
} }

// 03/12/2026 (ep. 6): Game view do editor em resolução fixa 1920x1080 (retrato), para o HUD montar como no celular. Só a janela do editor.
using System; using System.Reflection; using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var a = "1920x1080".Split('x'); int w = int.Parse(a[0]), h = int.Parse(a[1]);
  var asm = typeof(Editor).Assembly; var tSizes = asm.GetType("UnityEditor.GameViewSizes");
  var inst = typeof(ScriptableSingleton<>).MakeGenericType(tSizes).GetProperty("instance").GetValue(null);
  var grp = tSizes.GetMethod("GetGroup").Invoke(inst, new object[] { (int)GameViewSizeGroupType.Standalone });
  var tSize = asm.GetType("UnityEditor.GameViewSize"); var tTipo = asm.GetType("UnityEditor.GameViewSizeType");
  int total = (int)grp.GetType().GetMethod("GetTotalCount").Invoke(grp, null); int idx = -1;
  for (int i = 0; i < total; i++) { var s = grp.GetType().GetMethod("GetGameViewSize").Invoke(grp, new object[] { i });
    if ((int)tSize.GetProperty("width").GetValue(s) == w && (int)tSize.GetProperty("height").GetValue(s) == h) { idx = i; break; } }
  if (idx < 0) { var ns = Activator.CreateInstance(tSize, Enum.ToObject(tTipo, 1), w, h, "ep6 " + w + "x" + h);
    grp.GetType().GetMethod("AddCustomSize").Invoke(grp, new object[] { ns }); idx = total; }
  var gv = EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));
  var p = gv.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); p.SetValue(gv, idx);
  return $"game view índice {idx} {w}x{h}";
} }

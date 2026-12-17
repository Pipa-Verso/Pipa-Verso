using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; int n = 0;
  foreach (var tr in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(b => b.GetType().Name == "TingirRoupas")) {
    var foscos = tr.GetType().GetField("foscos", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tr) as IDictionary;
    foreach (var r in tr.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var ms = r.sharedMaterials; bool mudou = false;
      for (int i = 0; i < ms.Length; i++) foreach (DictionaryEntry e in foscos) if (ms[i] == (Material)e.Value) { ms[i] = (Material)e.Key; mudou = true; n++; }
      if (mudou) r.sharedMaterials = ms; }
    tr.enabled = true; }
  return $"restaurado ({n})"; } }

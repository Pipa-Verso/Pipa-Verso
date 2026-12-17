var l = new System.Collections.Generic.List<(long, string)>();
foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Texture>()) { if (UnityEditor.EditorUtility.IsPersistent(t) && UnityEditor.AssetDatabase.GetAssetPath(t).StartsWith("Assets") || !UnityEditor.EditorUtility.IsPersistent(t)) l.Add((UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t), t.name + "[" + t.width + "x" + t.height + "]" + UnityEditor.AssetDatabase.GetAssetPath(t))); }
l.Sort((a, b) => b.Item1.CompareTo(a.Item1));
var sb = new System.Text.StringBuilder(); long tot = 0; foreach (var x in l) tot += x.Item1;
sb.Append("n=" + l.Count + " total=" + tot / 1048576 + "MB; ");
for (int i = 0; i < 10 && i < l.Count; i++) sb.Append(l[i].Item2 + "=" + l[i].Item1 / 1048576 + "MB; ");
return sb.ToString();

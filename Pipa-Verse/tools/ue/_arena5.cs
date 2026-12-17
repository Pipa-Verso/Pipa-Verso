var r = UnityEngine.GameObject.Find("PovoarArena"); var s = "";
foreach (var t in r.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (s.Length > 1200) break; var cs = t.GetComponents<UnityEngine.Component>(); var n = ""; foreach (var c in cs) n += (c == null ? "MISSING" : c.GetType().Name) + ","; s += t.name + "[" + n + "] "; }
return s;

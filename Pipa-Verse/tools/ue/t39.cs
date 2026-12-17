var r = UnityEngine.GameObject.Find("EscadasLaje"); if (r != null) UnityEngine.Object.DestroyImmediate(r);
foreach (var t in UnityEngine.GameObject.Find("ColisaoCamera").GetComponentsInChildren<UnityEngine.Transform>()) if (t != null && t.name.StartsWith("cam_escada_")) UnityEngine.Object.DestroyImmediate(t.gameObject);
UnityEngine.Physics.SyncTransforms(); return "limpo";

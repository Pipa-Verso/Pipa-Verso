Foto("chao_grama_b", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105));
Foto("chao_grama_c", new UnityEngine.Vector3(30, 0.6f, 100), new UnityEngine.Vector3(40, 0, 112));
Foto("chao_buraco", new UnityEngine.Vector3(0, 1.6f, 61), new UnityEngine.Vector3(-8, 0, 65), 1280, 800, 45f);
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.GameObject.Find("ChaoIrregular").GetComponentsInChildren<UnityEngine.Transform>()) if (t.name.Contains("moldura")) sb.Append(t.name + " ");
return sb.ToString();

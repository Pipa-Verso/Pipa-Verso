var pc = UnityEngine.Object.FindFirstObjectByType<PipaVerse.PoseCalculadaGenies>();
System.Collections.Generic.Dictionary<string, UnityEngine.Transform> M = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
foreach (var t in pc.GetComponentsInChildren<UnityEngine.Transform>(true)) if (!M.ContainsKey(t.name)) M[t.name] = t;
System.Func<string, string, string> L = (a, b) => M.ContainsKey(a) && M.ContainsKey(b) ? (M[a].position - M[b].position).magnitude.ToString("F4") : "?";
return "coxa=" + L("LeftUpLeg", "LeftLeg") + " canela=" + L("LeftLeg", "LeftFoot") + " pe(tornozelo-bola)=" + L("LeftFoot", "LeftToeBase") + " quadris-coxa=" + L("Hips", "LeftUpLeg") + " escala=" + M["Hips"].lossyScale.ToString("F3");

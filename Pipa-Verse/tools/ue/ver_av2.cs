var sb = new System.Text.StringBuilder();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None))
{ var root = r.transform.root; if (sb.Length < 1500) sb.Append(root.name + "/" + r.name + " on=" + r.enabled + " vis=" + r.isVisible + " pos=" + r.bounds.center.ToString("F1") + "; "); }
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var pc = UnityEngine.Object.FindFirstObjectByType<PipaVerse.PoseCalculadaGenies>();
sb.Append(" || poseCalc=" + (pc ? pc.name + " ativo=" + pc.isActiveAndEnabled : "nenhum"));
return sb.ToString();

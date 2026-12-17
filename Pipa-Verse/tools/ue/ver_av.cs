var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var sb = new System.Text.StringBuilder();
sb.Append("pos=" + j.Posicao.ToString("F2") + " ativo=" + j.gameObject.activeInHierarchy + " calc=" + j.EscadaCalculada + " clipe=" + j.PoseClipe + " giro=" + j.PoseGiro + " ");
foreach (var r in j.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) sb.Append(r.name + ":" + r.enabled + "/" + r.gameObject.activeInHierarchy + " b=" + r.bounds.center.ToString("F1") + "; ");
var g = UnityEngine.GameObject.Find("Genies"); sb.Append(" genies=" + (g ? g.transform.position.ToString("F1") : "nao achou"));
return sb.ToString();

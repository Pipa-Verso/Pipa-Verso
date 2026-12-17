// Teste em Play (tarefa 7): a mochila Genies aparece no avatar do jogador, nas costas. Mede por números (sem câmera).
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var sb = new System.Text.StringBuilder();
UnityEngine.Transform achar(UnityEngine.Transform t, string n) { foreach (var x in t.GetComponentsInChildren<UnityEngine.Transform>(true)) if (x.name == n) return x; return null; }
var roupas = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
    if (t.name.StartsWith("roupa_genies_mochila")) roupas.Add(t);
sb.Append("mochilas vestidas: " + roupas.Count + " | ");
foreach (var r in roupas)
{
    var raiz = r.parent;
    var spine = achar(raiz, "Spine2Bind") ?? achar(raiz, "Spine2");
    sb.Append(r.name + " | ");
    foreach (var smr in r.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
    {
        int semOsso = 0; foreach (var b in smr.bones) if (b == null || b == raiz) semOsso++;
        var c = smr.bounds.center; var d = c - (spine != null ? spine.position : j.Posicao);
        var frente = j.transform.forward;
        sb.Append($"{smr.name}: ativo={smr.gameObject.activeInHierarchy} ossos={smr.bones.Length} sem_par={semOsso} " +
                  $"tam={smr.bounds.size.x:F2}x{smr.bounds.size.y:F2}x{smr.bounds.size.z:F2} frente_do_spine={UnityEngine.Vector3.Dot(d, frente):F2} altura_rel={d.y:F2} | ");
    }
}
return sb.ToString();

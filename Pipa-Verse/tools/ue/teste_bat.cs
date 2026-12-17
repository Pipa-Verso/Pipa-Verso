var jg = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var est = typeof(PipaVerse.Jogo).GetField("estado", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(jg);
var fb = est.GetType().GetField("bag"); var antes = (string)fb.GetValue(est);
var ap = typeof(PipaVerse.Jogo).GetMethod("AplicarEquipamento", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
fb.SetValue(est, "mochila_bat"); ap.Invoke(jg, null);
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var go = UnityEngine.GameObject.Find("roupa_genies_mochila_bat"); var sb = new System.Text.StringBuilder("vestida=" + (go != null) + " | ");
if (go != null) foreach (var smr in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>())
{
    var d = smr.bounds.center - j.Posicao;
    sb.Append($"{smr.name}: frente={UnityEngine.Vector3.Dot(d, j.transform.forward):F2} direita={UnityEngine.Vector3.Dot(d, j.transform.right):F2} altura={d.y:F2} tam={smr.bounds.size.magnitude:F2} | ");
}
fb.SetValue(est, antes); ap.Invoke(jg, null);
return sb.ToString();

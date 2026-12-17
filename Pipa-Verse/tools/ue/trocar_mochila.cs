var jd = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var fe = typeof(PipaVerse.Jogo).GetField("estado", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
var est = fe.GetValue(jd); var fb = est.GetType().GetField("bag");
var ap = typeof(PipaVerse.Jogo).GetMethod("AplicarEquipamento", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var sb = new System.Text.StringBuilder(); var antes = (string)fb.GetValue(est);
foreach (var id in new[] { "mochila_montblank", "mochila_converse", "mochila_kawaii", "mochila_liderpapel", "mochila_azul_laranja" })
{
    fb.SetValue(est, id); ap.Invoke(jd, null);
    var go = UnityEngine.GameObject.Find("roupa_genies_" + id);
    int n = 0; float atras = 0; var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (go != null) foreach (var smr in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) { n++; if (smr.name.Contains("corpo")) atras = UnityEngine.Vector3.Dot(smr.bounds.center - j.Posicao, j.transform.forward); }
    sb.Append($"{id}: vestida={(go != null)} peças={n} corpo_atrás={atras:F2} | ");
}
fb.SetValue(est, antes); ap.Invoke(jd, null);
return sb.ToString() + " volta para " + antes;

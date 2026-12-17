UnityEditor.AssetDatabase.Refresh();
var r = "";
foreach (var n in new[]{"saudacao_1","saudacao_2","chamando_tutorial","corte_de_pipa","pipa_cortada","aleatoria_1","aleatoria_2","aleatoria_3","aleatoria_4"}) {
  var c = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/PipaVerse/Resources/VozDigo/" + n + ".wav");
  r += n + "=" + (c == null ? "NULL" : c.length.ToString("0.00") + "s") + " ";
}
return r + " compilando=" + UnityEditor.EditorApplication.isCompiling + " play=" + UnityEditor.EditorApplication.isPlaying;

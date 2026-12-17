var r = "play=" + UnityEditor.EditorApplication.isPlaying;
var m = UnityEngine.Object.FindAnyObjectByType<PipaVerse.Demo.Missao>();
r += " missao=" + (m == null ? "null" : m.fase.ToString());
if (m != null && m.digoP != null) {
  r += " digo=" + m.digoP.name + " voz=" + (m.digoP.GetComponent<PipaVerse.Demo.VozDigo>() != null);
  if (m.jogador != null) r += " distJogadorDigo=" + UnityEngine.Vector3.Distance(m.jogador.Posicao, m.digoP.transform.position).ToString("0.0");
}
r += " ouvintes=" + UnityEngine.Object.FindObjectsByType<UnityEngine.AudioListener>(UnityEngine.FindObjectsSortMode.None).Length;
r += " cam=" + (UnityEngine.Camera.main ? UnityEngine.Camera.main.name : "null");
return r;

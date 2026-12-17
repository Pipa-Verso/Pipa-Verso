var m = UnityEngine.Object.FindAnyObjectByType<PipaVerse.Demo.Missao>();
var v = m.digoP.GetComponent<PipaVerse.Demo.VozDigo>();
var s = m.digoP.GetComponentInChildren<UnityEngine.AudioSource>();
var ls = UnityEngine.Object.FindObjectsByType<UnityEngine.AudioListener>(UnityEngine.FindObjectsSortMode.None);
return "t=" + UnityEngine.Time.time.ToString("0.0") + " voz=" + (v != null) + " tocando=" + (s != null && s.isPlaying) + " clip=" + (s && s.clip ? s.clip.name : "-") +
  " dist=" + UnityEngine.Vector3.Distance(m.jogador.Posicao, m.digoP.transform.position).ToString("0.0") + " ouvinte=" + (ls.Length > 0 ? ls[0].name : "nenhum") + " volumeGlobal=" + UnityEngine.AudioListener.volume + " pausa=" + UnityEngine.AudioListener.pause;

var m = UnityEngine.Object.FindAnyObjectByType<PipaVerse.Demo.Missao>();
var v = m.digoP.GetComponent<PipaVerse.Demo.VozDigo>();
var s = m.digoP.GetComponentInChildren<UnityEngine.AudioSource>();
v.ChamarTutorial(); var a = s.clip.name + ":" + s.isPlaying;
v.PipaCortada(); var b = s.clip.name + ":" + s.isPlaying;
return a + " " + b + " proximaSaudacao=" + (UnityEngine.PlayerPrefs.GetInt("voz_digo_saudacao") + 1);

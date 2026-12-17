var m = UnityEngine.Object.FindAnyObjectByType<PipaVerse.Demo.Missao>();
var v = m.digoP.GetComponent<PipaVerse.Demo.VozDigo>();
var s = m.digoP.GetComponentInChildren<UnityEngine.AudioSource>();
v.PipaCortada(); return s.clip.name + ":" + s.isPlaying;

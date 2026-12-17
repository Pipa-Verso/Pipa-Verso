var m = UnityEngine.Object.FindAnyObjectByType<PipaVerse.Demo.Missao>();
var d = m.digoP.transform.position;
m.jogador.Teleportar(d + m.digoP.transform.forward * 4f);
return "fase=" + m.fase + " digo=" + d;

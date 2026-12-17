var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var t = typeof(PipaVerse.Jogo).GetField("tela", fl);
var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p0 = jog.transform.position;
jog.PassoFixo(0.1f, new PipaVerse.Intencao { dir = UnityEngine.Vector3.forward });
return "tela=" + (t != null ? t.GetValue(j) : "?") + " timeScale=" + UnityEngine.Time.timeScale + " andou=" + (jog.transform.position - p0).magnitude.ToString("F3");

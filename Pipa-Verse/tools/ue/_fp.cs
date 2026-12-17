var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var f = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
var r = (PipaVerse.CameraRig)f.GetValue(j); r.primeiraPessoa = !r.primeiraPessoa; return "primeiraPessoa=" + r.primeiraPessoa;

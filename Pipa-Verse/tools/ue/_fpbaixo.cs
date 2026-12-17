var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var r = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", fl).GetValue(j); r.primeiraPessoa = true;
var p = typeof(PipaVerse.CameraRig).GetField("pitch", fl); p.SetValue(r, -1.0f);
return "pitch " + p.GetValue(r);

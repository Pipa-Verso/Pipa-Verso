var cam = UnityEngine.Camera.main; var sb = new System.Text.StringBuilder(); int vis = 0, par = 0;
var m = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); 
var f = typeof(PipaVerse.Jogo).GetField("missao", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance); var mi = f.GetValue(m);
var lf = mi.GetType().GetField("praca_", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance); var lista = (System.Collections.IList)lf.GetValue(mi);
foreach (var e in lista) { var k = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); bool p = (bool)e.GetType().GetField("parada").GetValue(e); if (p) par++; var vp = cam.WorldToViewportPoint(k.position); if (vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1 && k.Active) { vis++; sb.Append(k.position.x.ToString("F2")).Append(',').Append(k.position.y.ToString("F2")).Append(';'); } }
return "visiveis " + vis + " paradas " + par + " | " + sb;

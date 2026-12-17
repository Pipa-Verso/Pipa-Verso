var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var f = typeof(PipaVerse.Jogo).GetField("estado", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
var est = f.GetValue(j); est.GetType().GetField("introConcluida").SetValue(est, true);
typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(j, null);
return "ok";

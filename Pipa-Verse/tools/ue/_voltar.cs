var c = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>();
if (c == null) return "sem CriacaoGenies";
var m = typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("Voltar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
m.Invoke(c, null);
return "voltou";

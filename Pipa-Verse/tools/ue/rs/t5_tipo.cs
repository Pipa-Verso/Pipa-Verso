public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.Demo.CarreteisQuebrada, Assembly-CSharp");
  var m = System.Type.GetType("PipaVerse.Historia.Equip, Assembly-CSharp")?.GetMethod("PegarPipaGratis");
  var c = System.Type.GetType("PipaVerse.CarretelNaMao, Assembly-CSharp")?.GetMethod("UsarCarretel");
  var p = UnityEngine.Resources.Load<UnityEngine.GameObject>("Lojas/Carreteis/carretel_pet");
  return $"tipo={t != null} gratis={m != null} usar={c != null} prefabPet={p != null}"; } }

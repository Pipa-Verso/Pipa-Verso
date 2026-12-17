using System.Linq; public static class Script { public static string Run() {
  var c = PipaVerse.Demo.Bike.Catalogo; var b = new PipaVerse.Demo.EstadoBike(); b.colecao.Add("x_up"); b.equipadas[1] = "decade"; PipaVerse.Demo.Bike.Normalizar(b);
  var falta = c.Where(m => UnityEngine.Resources.Load<UnityEngine.Texture2D>("Manobras/bike_" + m.id) == null).Select(m => m.id);
  return $"catalogo={c.Count} basicas={PipaVerse.Demo.Bike.TotalBasicas} save_limpo={string.Join(",", b.colecao)}|{string.Join(",", b.equipadas)} sem_icone={string.Join(",", falta)} ids={string.Join(",", c.Select(m => m.id))}";
} }

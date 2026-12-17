// 17/10/2026 (lojas_rodas): testa as regras de peças/manobras/visual da bike e do skate por reflexão, em estados de teste (não toca o save)
using System; using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).FirstOrDefault(t => t != null);
  public static string Run() {
    var sb = new StringBuilder();
    var tBike = T("PipaVerse.Demo.Bike"); var tEB = T("PipaVerse.Demo.EstadoBike"); var tSL = T("PipaVerse.Demo.SkateLoja"); var tES = T("PipaVerse.Demo.EstadoSkate");
    sb.Append($"tipos: {tBike != null} {tEB != null} {tSL != null} {tES != null}\n");
    var b = Activator.CreateInstance(tEB);
    object[] a = { b, "guidao", 2, 1000, 0, null };
    bool ok = (bool)tBike.GetMethod("ComprarPeca").Invoke(null, a); sb.Append($"guidao Pro: {ok} coins={a[3]} msg={a[5]}\n");
    sb.Append($"mult guidao={tBike.GetMethod("Mult").Invoke(null, new object[] { b, "guidao" })}\n");
    a = new object[] { b, "guidao", 1, 1000, 0, null }; ok = (bool)tBike.GetMethod("ComprarPeca").Invoke(null, a); sb.Append($"guidao Street depois do Pro: {ok} {a[5]}\n");
    var eqM = tBike.GetMethod("Equipar"); var colecao = (System.Collections.Generic.List<string>)tEB.GetField("colecao").GetValue(b); colecao.Add("peg_wheelie");
    a = new object[] { b, "peg_wheelie", 1, null }; ok = (bool)eqM.Invoke(null, a); sb.Append($"equipar peg sem pegs: {ok} {a[3]}\n");
    a = new object[] { b, "pegs", 1, 1000, 0, null }; tBike.GetMethod("ComprarPeca").Invoke(null, a); sb.Append($"pegs: {a[5]}\n");
    a = new object[] { b, "peg_wheelie", 1, null }; ok = (bool)eqM.Invoke(null, a); sb.Append($"equipar peg com pegs: {ok} {a[3]}\n");
    a = new object[] { b, "rodas", 3, 0, 150, null }; ok = (bool)tBike.GetMethod("ComprarPeca").Invoke(null, a); sb.Append($"rodas lendaria: {ok} rubis={a[4]} {a[5]}\n");
    a = new object[] { b, "selim", "vermelho", 100, null }; ok = (bool)tBike.GetMethod("Servico").Invoke(null, a); sb.Append($"selim vermelho: {ok} coins={a[3]} {a[4]}\n");
    var s = Activator.CreateInstance(tES);
    a = new object[] { s, "rolamentos", 1, 300, 0, null }; ok = (bool)tSL.GetMethod("ComprarPeca").Invoke(null, a); sb.Append($"rolamentos: {ok} {a[5]}\n");
    a = new object[] { s, "estampa", "4", 100, null }; ok = (bool)tSL.GetMethod("Servico").Invoke(null, a); sb.Append($"estampa: {ok} {a[4]}\n");
    var m = tSL.GetMethod("De").Invoke(null, new object[] { "kickflip" });
    a = new object[] { s, m, 300, 0, null }; ok = (bool)tSL.GetMethod("Comprar").Invoke(null, a); sb.Append($"kickflip: {ok} {a[4]}\n");
    var m2 = tSL.GetMethod("De").Invoke(null, new object[] { "tre_flip" });
    a = new object[] { s, m2, 0, 500, null }; ok = (bool)tSL.GetMethod("PodeComprar").Invoke(null, a); sb.Append($"360 flip sem 10 basicas: {ok} {a[4]}\n");
    sb.Append($"catalogo skate={((System.Collections.ICollection)tSL.GetField("Catalogo").GetValue(null)).Count}\n");
    return sb.ToString();
  }
}

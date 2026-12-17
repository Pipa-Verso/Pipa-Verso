using System.Reflection; using UnityEngine; using UnityEngine.UI;
// confirma a tela aberta: etapa da criação Genies (botão principal) ou o campo de texto (com ARG como texto)
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var ct = Object.FindFirstObjectByType<PipaVerse.Historia.CampoTextoUI>();
  if (ct != null && ct.Ativo) { var campo = (InputField)typeof(PipaVerse.Historia.CampoTextoUI).GetField("campo", F).GetValue(ct); campo.text = ARG; typeof(PipaVerse.Historia.CampoTextoUI).GetMethod("Confirmar", F).Invoke(ct, null); return "campo de texto confirmado: " + ARG; }
  var cg = Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>();
  if (cg != null && cg.Aberto) { var titulo = (Text)typeof(PipaVerse.Demo.CriacaoGenies).GetField("titulo", F).GetValue(cg); var t = titulo != null ? titulo.text : "?"; typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("Confirmar", F).Invoke(cg, null); return "criação confirmada (" + t + ")"; }
  return "nada aberto"; } }

using System.IO; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  var arq = Path.Combine(Application.persistentDataPath, "save", "jogador.json");
  string moedas = ""; foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.text.Contains("Reelo") || t.text.Contains("Relo Coin")) moedas += "[" + t.name + ": " + t.text.Replace("\"","'") + "] ";
  var m = Object.FindFirstObjectByType<PipaVerse.Historia.MotorHistoria>();
  string sv = File.Exists(arq) ? File.ReadAllText(arq) : "";
  int i = sv.IndexOf("reeloCoins");
  return $"save={File.Exists(arq)} {(i>=0? sv.Substring(i, 45).Replace("\"","'").Replace("\n"," ") : "")} motor={(m!=null)} | {moedas}"; } }

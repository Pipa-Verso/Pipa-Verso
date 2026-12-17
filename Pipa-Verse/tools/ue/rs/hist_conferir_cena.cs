using UnityEngine;
public static class Script { public static string Run() { var s = "";
  var hall = GameObject.Find("Hall_da_Fama"); var ex = hall ? hall.transform.Find("Hall_Exposicao") : null; s += $"Hall_Exposicao={(ex ? ex.GetComponentsInChildren<Renderer>().Length + " peças, luzes " + ex.GetComponentsInChildren<Light>().Length : "FALTA")} | ";
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Cap1_PistasVento"); s += $"Pistas={(vila ? vila.childCount + " peças" : "FALTA")} | ";
  var it = GameObject.Find("Interiores").transform; s += $"Prologo adulto={(it.Find("Interior_prologo_adulto") ? "ok" : "FALTA")} crianca={(it.Find("Interior_prologo_crianca") ? "ok" : "FALTA")} | ";
  s += $"cap01={(Resources.Load<TextAsset>("Historia/capitulos/cap01") ? "ok" : "FALTA")}";
  return s; } }

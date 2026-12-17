var raiz = "D:/Pipa Verse/Pipa-Verse/tools/";
var lista = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText(raiz + "predios_lista.json"));
var comFerro = new System.Collections.Generic.HashSet<string>(); var comLaje = new System.Collections.Generic.HashSet<string>(); var comMao = new System.Collections.Generic.HashSet<string>();
foreach (var arq in new[] { "escadas_ferro_plano.json", "escadas_laje_plano.json", "escadas_mao_plano.json" })
{
    if (!System.IO.File.Exists(raiz + arq)) continue;
    foreach (var e in Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(raiz + arq))["escadas"])
        (arq.Contains("ferro") ? comFerro : arq.Contains("laje") ? comLaje : comMao).Add((string)e["predio"]);
}
int f = 0, l = 0, m = 0, nada = 0, baixoF = 0, altoL = 0; var sem = new System.Text.StringBuilder();
foreach (var p in lista)
{
    string tipo = null;
    foreach (var n in p["nomes"]) { var s = (string)n; if (comFerro.Contains(s)) tipo = "F"; else if (comLaje.Contains(s)) tipo = tipo ?? "L"; else if (comMao.Contains(s)) tipo = tipo ?? "M"; }
    float alt = (float)p["altura"];
    if (tipo == "F") { f++; if (alt < 6f) baixoF++; } else if (tipo == "L") { l++; if (alt >= 6f) altoL++; } else if (tipo == "M") m++;
    else { nada++; sem.Append($"{p["id"]}:{alt:F1} "); }
}
return $"predios={lista.Count} ferro={f} concreto={l} agarrar={m} SEM={nada} (ferro<6m {baixoF}, concreto>=6m {altoL}) | sem: {sem}";

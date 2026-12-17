// T11_icones_mapa (21/10/2026, 2ª entrega): ícones do mapa Read/Write no importador, para o GpsMapa achar a área do glifo
// só na CPU (sem RenderTexture). 128x128 cada: ~64 KB a mais de RAM por ícone. Não mexe na cena.
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var lista = new List<string>();
    foreach (var pasta in new[] { "Assets/PipaVerse/Texturas/icones", "Assets/PipaVerse/Resources/IconesMapa" })
      foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { pasta })) lista.Add(AssetDatabase.GUIDToAssetPath(g));
    foreach (var n in new[] { "loja_bikes", "loja_skate", "pista_skate", "minha_bike", "minha_casa" }) lista.Add("Assets/PipaVerse/Resources/Icones/" + n + ".png");
    int mud = 0; string s = "";
    AssetDatabase.StartAssetEditing();
    try {
      foreach (var p in lista) {
        var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) { s += "SEM " + p + "\n"; continue; }
        if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); mud++; }
      }
    } finally { AssetDatabase.StopAssetEditing(); }
    int ok = 0; foreach (var p in lista) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t != null && t.isReadable) ok++; }
    return s + "texturas=" + lista.Count + " mudadas=" + mud + " legiveis=" + ok;
  }
}

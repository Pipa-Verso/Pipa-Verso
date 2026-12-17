// Religa as texturas dos materiais da qualidade BAIXA que ficaram vazios (peças "rec..." da rodada de 22:31): usa o material da
// MESMA parte da mesma peça no catálogo alto como guia; para cada textura, a versão baixa de mesmo nome (Baixo/Texturas) se
// existir, senão a alta. Cores e demais valores do material baixo ficam como estão.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  var alta = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
  var baixa = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Baixo/Catalogo.asset");
  const string pastaBaixa = "Assets/PipaVerse/AvatarProprio/Baixo/Texturas/";
  var sb = new StringBuilder(); int mats = 0, texBaixa = 0, texAlta = 0;
  foreach (var e in baixa.entradas) {
    var pb = Resources.Load<PecaAvatar>(e.caminho); var ea = alta.Entrada(e.id); var pa = ea != null ? Resources.Load<PecaAvatar>(ea.caminho) : null;
    if (!pb || !pa) continue;
    foreach (var (lb, la) in new[] { (pb.partes, pa.partes), (pb.partesMasculino, pa.partesMasculino.Count > 0 ? pa.partesMasculino : pa.partes) }) {
      for (int k = 0; k < lb.Count && k < la.Count; k++) {
        var mb = lb[k].material; var ma = la[k].material; if (!mb || !ma) continue;
        bool vazio = mb.GetTexturePropertyNames().All(p => p.StartsWith("unity_") || mb.GetTexture(p) == null || mb.GetTexture(p) is Texture2DArray);
        if (!vazio) continue;
        foreach (var p in ma.GetTexturePropertyNames()) {
          if (p.StartsWith("unity_")) continue;
          var t = ma.GetTexture(p); if (t == null || t is Texture2DArray) continue;
          var baixaTex = AssetDatabase.LoadAssetAtPath<Texture2D>(pastaBaixa + t.name + ".asset");
          if (baixaTex) { mb.SetTexture(p, baixaTex); texBaixa++; } else { mb.SetTexture(p, t); texAlta++; }
        }
        EditorUtility.SetDirty(mb); mats++;
        sb.Append($"{e.id} parte {k} ({lb[k].papel})\n");
      }
    }
  }
  AssetDatabase.SaveAssets();
  return $"{mats} materiais religados; texturas baixas {texBaixa}, altas (sem versão baixa) {texAlta}\n" + sb;
} }

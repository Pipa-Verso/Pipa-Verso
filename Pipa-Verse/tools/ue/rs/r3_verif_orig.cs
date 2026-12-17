using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run(){
  var js=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/antes/pedras_malhas_originais.json"));
  int ok=0,ruim=0; var sb=new StringBuilder();
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
    if(!(r.name.StartsWith("Casa_")&&r.name.EndsWith("_Pedras"))) continue; var m=r.GetComponent<MeshFilter>().sharedMesh; var e=js[r.name];
    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m,out string g,out long l);
    if(e!=null && (string)e[0][1]==g && long.Parse((string)e[0][0])==l) ok++; else { ruim++; sb.AppendLine(r.name+" "+AssetDatabase.GetAssetPath(m)); } }
  int apag=0;
  if(ruim==0){ foreach(var gd in AssetDatabase.FindAssets("t:Mesh",new[]{"Assets/PipaVerse/Cenario/ReeloCity/SemPlacasPedra"})){ var p=AssetDatabase.GUIDToAssetPath(gd); if(System.IO.Path.GetFileName(p).StartsWith("Casa_")){ AssetDatabase.DeleteAsset(p); apag++; } } }
  return $"ok={ok} ruim={ruim} apagados_assets_casa={apag}\n"+sb; } }

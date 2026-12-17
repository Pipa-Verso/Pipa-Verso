// 21/10/2026 T26: apaga as 2 malhas órfãs do Patio_Festival_Piso (objeto já apagado; 0 referências na cena). Backup em tools/agentes_21-10/T26_calcadas_malfeitas/antes/
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  var s = "";
  foreach (var ap in new[] { "Assets/PipaVerse/Cenario/ReeloCity/Malhas_piso_calcada/Patio_Festival_Piso_calcada.asset", "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_Bairro_LajeNova_Patio_Festival_Piso.asset" }) {
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(ap); if (!m) { s += ap + " não existe; "; continue; }
    int usos = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(f => f.sharedMesh == m) + Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c => c.sharedMesh == m);
    s += usos == 0 ? ap + " apagada=" + AssetDatabase.DeleteAsset(ap) + "; " : ap + $" MANTIDA usos={usos}; "; }
  return s; } }

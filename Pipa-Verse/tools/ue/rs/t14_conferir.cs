using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/antes/";
  int ok = 0, tot = 0; foreach (var l in System.IO.File.ReadAllLines(P + "colisores_convertidos.txt")) { var p = l.Split((char)9); var g = GameObject.Find(p[0]); tot++; if (g && g.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1]))?.convex == true) ok++; }
  var cal = GameObject.Find("ReeloCityBairros/Bairro_Parque/Calcada_externa").GetComponent<MeshCollider>().sharedMesh;
  var m5 = GameObject.Find("ReeloCityBairros/Bairro_Arena/Plataforma_Fundo/Plataforma_Fundo_Mural_5").GetComponent<MeshCollider>().sharedMesh;
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  return $"convexos {ok}/{tot} calcada={cal.name} ({AssetDatabase.GetAssetPath(cal)}) mural5={m5.name} palmeira={GameObject.Find("ReeloCityBairros/Bairro_Centro/Palmeira_362").transform.position:F3} arvore278={GameObject.Find("ReeloCityBairros/Bairro_Centro/Arvore_278").transform.position:F3} cena_suja={sc.isDirty}";
}}

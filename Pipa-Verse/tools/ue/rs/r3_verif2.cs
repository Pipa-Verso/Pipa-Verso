using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run(){ var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_FrentesPedra"); if(!r) return "sem raiz";
  int pl=r.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Planta_")); int lg=r.GetComponentsInChildren<LODGroup>().Length;
  var m=AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/FrentesPedra/Modulos/painel_100_82_a.asset").OfType<Mesh>().Select(x=>x.name+":"+x.GetIndexCount(0)).ToArray();
  var nav=GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
  return $"plantas={pl} lodgroups={lg} casas={r.transform.childCount} malhas={string.Join(",",m)} nav={AssetDatabase.GetAssetPath(nav.navMeshData)} voxel={nav.overrideVoxelSize}/{nav.voxelSize} centro={nav.center} tam={nav.size}"; } }

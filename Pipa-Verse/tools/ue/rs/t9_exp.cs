// T9: experimento SEM gravar: troca a malha das pedras (ARG: orig | nova) para ver qual o editor desenha
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var mf = pt.GetComponent<MeshFilter>();
  if ("@ARG@" == "orig") mf.sharedMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
  else mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_guia_v4.asset");
  return "malha " + mf.sharedMesh.name; } }

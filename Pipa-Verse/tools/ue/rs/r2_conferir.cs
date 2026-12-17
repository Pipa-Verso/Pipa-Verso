// [20/10/2026] R2 — SÓ LEITURA: a troca das 20:24 está na cena? (R2_Meiofio_Vila, pedras apagadas, malhas _R2 atribuídas)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var mv = GameObject.Find("ReeloCityBairros/MalhaViaria"); var r2 = mv ? mv.transform.Find("R2_Meiofio_Vila") : null;
  string M(string p) { var g = GameObject.Find(p); return g ? (g.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "-") : "AUSENTE"; }
  int ped = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => t.name == "Objeto_4_Pedras" || t.name == "Objeto_6_Pedras" || t.name == "Rampa_G131_T1" || t.name == "Guia_pontas_G131_T1");
  return $"play={EditorApplication.isPlaying} R2_Meiofio_Vila={(r2 ? r2.childCount + " blocos, LODGroups=" + r2.GetComponentsInChildren<LODGroup>().Length : "AUSENTE")}; antigos={ped}; Calcadas={M("ReeloCityBairros/MalhaViaria/Calcadas")}; Asfalto={M("ReeloCityBairros/MalhaViaria/Asfalto")}; Sinal={M("ReeloCityBairros/MalhaViaria/Sinalizacao_branca")}; Frestas={M("ReeloCityBairros/MalhaViaria/Preenchimento_frestas")}; C1={M("ReeloCityBairros/Bairro_Vila/Vila_Rua/Casa_C1_Pedras")}; C2={M("ReeloCityBairros/Bairro_Vila/Vila_Rua/Casa_C2_Pedras")}; Rampa={M("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica")}";
} }

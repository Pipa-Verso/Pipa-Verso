using UnityEngine; using UnityEditor.SceneManagement;
public static class Script { public static string Run(){ var t=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G49_Porta_06").transform; var r=t.GetComponent<Renderer>(); var b0=r.bounds;
  t.rotation=Quaternion.Euler(0,180,0); var b1=r.bounds; var d=b0.center-b1.center; d.y=0; d.z=0; t.position+=d;   // mantém o centro em x; a frente da folha (+z local) passa a olhar para fora (-z)
  var b2=r.bounds; var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
  return "antes "+b0.min.ToString("F3")+".."+b0.max.ToString("F3")+" depois "+b2.min.ToString("F3")+".."+b2.max.ToString("F3"); } }

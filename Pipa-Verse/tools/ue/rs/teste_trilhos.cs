// 17/10/2026: só lê em Play — trilhos que o Skate enxerga e o flatbar da pista da Vila
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
    var m = typeof(PipaVerse.Skate).GetMethod("Trilhos", BindingFlags.NonPublic | BindingFlags.Static);
    var lista = (IList)m.Invoke(null, null); var t = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar");
    var bc = t ? t.GetComponent<BoxCollider>() : null;
    return $"trilhos={lista.Count} flatbar={(t ? t.transform.position.ToString() : "nenhum")} ativo={(t ? t.activeInHierarchy : false)} trigger={(bc ? bc.isTrigger : false)} tam={(bc ? bc.size : Vector3.zero)} escala={(t ? t.transform.lossyScale : Vector3.zero)}";
} }

using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
    var l = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo");
    var c = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G121_Paredes_fec350");
    return $"play={EditorApplication.isPlaying} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} lojas={(l ? l.transform.childCount : -1)} paredeG121={(c ? c.GetComponent<MeshFilter>().sharedMesh.name : "?")} placaG121ativa={GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G121_Placa") != null}";
} }

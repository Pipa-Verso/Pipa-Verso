// 06/11/2026 agente SS (modo de edição; nada é gravado: as cópias ficam numa cena de prévia descartada). Para cada colisor da
// ReeloCity que tem Renderer no mesmo objeto, faz o que o WebSetoresCenas.Separar faz (objeto "_colisor" sem Renderer, noutro pai)
// e compara as respostas dos sistemas: original × cópia SEM marca × cópia COM ColisorSetor.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var prev = EditorSceneManager.NewPreviewScene();
    var pai = new GameObject("Bairro_Teste"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pai, prev);
    var marcGo = new GameObject("marcador"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(marcGo, prev);
    var marc = marcGo.AddComponent<PipaVerse.GTA4.MarcadorCameraAtravessa>();
    var deve = typeof(PipaVerse.GTA4.MarcadorCameraAtravessa).GetMethod("Deve", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Collider) }, null);
    int n = 0, camSem = 0, camCom = 0, matSem = 0, matCom = 0, pocaSem = 0, pocaCom = 0, camAtrav = 0, pocas = 0, pegSem = 0, pegCom = 0; var ex = new List<string>();
    var nomes = new List<string>(); var nomes2 = new List<string>();
    try {
      foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (c.gameObject.scene != cena || c.isTrigger || c.GetComponent<Renderer>() == null) continue;
        n++;
        bool cam0 = (bool)deve.Invoke(marc, new object[] { c }); string mat0 = PipaVerse.Mundo.ColisorSetor.NomeMaterial(c); bool p0 = PipaVerse.GTA4.ChuvaPocas.ChaoDeRuaDoColisor(c);
        var sup0 = PipaVerse.GTA4.PegadasMaterial.Classificar(c);
        if (cam0) camAtrav++; if (p0) pocas++;
        var fica = new GameObject(c.name + "_colisor"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fica, prev);
        fica.transform.SetParent(pai.transform, false); fica.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation);
        var b = c.bounds; var bc = fica.AddComponent<BoxCollider>(); bc.center = fica.transform.InverseTransformPoint(b.center); bc.size = b.size; bc.sharedMaterial = c.sharedMaterial;
        if ((bool)deve.Invoke(marc, new object[] { bc }) != cam0) camSem++;
        if (PipaVerse.Mundo.ColisorSetor.NomeMaterial(bc) != mat0) matSem++;
        if (PipaVerse.GTA4.ChuvaPocas.ChaoDeRuaDoColisor(bc) != p0) pocaSem++;
        if (PipaVerse.GTA4.PegadasMaterial.Classificar(bc) != sup0) pegSem++;
        var m = fica.AddComponent<PipaVerse.Mundo.ColisorSetor>(); PipaVerse.Mundo.ColisorSetor.Preencher(c, m);
        if ((bool)deve.Invoke(marc, new object[] { bc }) != cam0) { camCom++; if (ex.Count < 5) ex.Add("cam " + c.name); }
        if (PipaVerse.Mundo.ColisorSetor.NomeMaterial(bc) != mat0) { matCom++; if (ex.Count < 5) ex.Add("mat " + c.name); }
        if (PipaVerse.GTA4.ChuvaPocas.ChaoDeRuaDoColisor(bc) != p0) { pocaCom++; if (ex.Count < 5) ex.Add("poça " + c.name); }
        if (PipaVerse.GTA4.PegadasMaterial.Classificar(bc) != sup0) { pegCom++; if (ex.Count < 5) ex.Add("pegada " + c.name); }
        Object.DestroyImmediate(fica);
      }
    } finally { EditorSceneManager.ClosePreviewScene(prev); }
    var s = $"colisores com Renderer no mesmo objeto: {n} (câmera atravessa {camAtrav}, chão de poça {pocas}). Diferenças do original — SEM marca: câmera {camSem}, material {matSem}, poça {pocaSem}, pegada {pegSem}; COM ColisorSetor: câmera {camCom}, material {matCom}, poça {pocaCom}, pegada {pegCom} {string.Join("; ", ex)}";
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/SS_scripts/teste_colisor.txt", s);
    return s; } }

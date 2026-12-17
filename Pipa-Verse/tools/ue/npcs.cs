int mor = 0, emp = 0; var nomes = new System.Text.StringBuilder();
foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
{
    if (g.name == "Moradores") foreach (UnityEngine.Transform c in g.transform) mor++;
}
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name.StartsWith("Empinador_") && t.parent == null) emp++;
return "moradores=" + mor + " empinadores=" + emp;

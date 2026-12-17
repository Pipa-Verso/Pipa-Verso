int n = 0, vis = 0; string ex = "";
foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.MoradorInfo>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
  if ((m.transform.position - new UnityEngine.Vector3(437,3,-12)).magnitude > 40) continue; n++;
  bool a = m.gameObject.activeInHierarchy; if (a) vis++; if (ex.Length < 300) ex += m.name + (a ? "" : "(off)") + "@" + m.transform.position.ToString("F0") + "; "; }
return "MoradorInfo a 40 m: " + n + ", ativos " + vis + " :: " + ex;

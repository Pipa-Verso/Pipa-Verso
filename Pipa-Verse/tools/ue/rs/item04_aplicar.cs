// 02/12/2026 item 04 (mancha azul) — APAGA do mapa a "calçada azul" do Bairro_Parque. Fora do Play, com a trava do Unity.
// MODO: arquivo tools/pedidos_2026-12-02/04_mancha_azul/modo.txt = "simular" (só lista) ou "aplicar" (apaga e salva a cena).
// Alvos (só estes, por caminho exato): ReeloCityBairros/Bairro_Parque/Piso_quarteiroes e .../Calcada_interna.
// Antes de apagar: cópia da cena em 04_mancha_azul/antes/ReeloCity_antes_item04.unity (md5 no log) e confere que o chão de baixo
// (ReeloCityBairros/Chao_grama_cidade, com MeshCollider) está ativo. Log: 04_mancha_azul/aplicar_log.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/04_mancha_azul/";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  static readonly string[] ALVOS = { "ReeloCityBairros/Bairro_Parque/Piso_quarteiroes", "ReeloCityBairros/Bairro_Parque/Calcada_interna" };
  public static string Run() {
    var sb = new StringBuilder(); sb.AppendLine(System.DateTime.Now.ToString("dd/MM HH:mm:ss") + " item04_aplicar");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "EM PLAY — recusado";
    var modo = System.IO.File.Exists(DIR + "modo.txt") ? System.IO.File.ReadAllText(DIR + "modo.txt").Trim() : "simular";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA);
    if (!cena.IsValid() || !cena.isLoaded) return "cena " + CENA + " não está aberta — recusado (não troco a cena de ninguém)";
    if (cena.isDirty && modo == "aplicar") return "cena com alterações não salvas de outro agente — recusado";
    var raiz = cena.GetRootGameObjects();
    GameObject Achar(string cam) { var p = cam.Split('/'); var go = raiz.FirstOrDefault(g => g.name == p[0]); if (!go) return null;
      var t = go.transform; for (int i = 1; i < p.Length && t; i++) { Transform f = null; foreach (Transform c in t) if (c.name == p[i]) { if (f) return null; f = c; } t = f; } return t ? t.gameObject : null; }
    var chao = Achar("ReeloCityBairros/Chao_grama_cidade");
    sb.AppendLine("chão de baixo: " + (chao && chao.activeInHierarchy && chao.GetComponent<MeshCollider>() ? "Chao_grama_cidade ativo com MeshCollider" : "FALTA"));
    if (!(chao && chao.activeInHierarchy && chao.GetComponent<MeshCollider>())) return sb.ToString() + "recusado: sem chão embaixo";
    var achados = ALVOS.Select(a => (a, go: Achar(a))).ToList();
    foreach (var (a, go) in achados) sb.AppendLine((go ? "ACHADO " : "não existe (já apagado?) ") + a + (go ? $" | filhos {go.transform.childCount} | componentes {string.Join(",", go.GetComponents<Component>().Select(c => c.GetType().Name))}" : ""));
    if (modo != "aplicar") { sb.AppendLine("modo SIMULAR — nada mudou"); Log(sb); return sb.ToString(); }
    var copia = DIR + "antes/ReeloCity_antes_item04.unity";
    if (!System.IO.File.Exists(copia)) System.IO.File.Copy(System.IO.Path.GetFullPath(CENA), copia);
    using (var md = System.Security.Cryptography.MD5.Create()) sb.AppendLine("cópia " + copia + " md5 " + System.BitConverter.ToString(md.ComputeHash(System.IO.File.ReadAllBytes(copia))).Replace("-", "").ToLower());
    int n = 0; foreach (var (a, go) in achados) if (go) { Undo.DestroyObjectImmediate(go); n++; sb.AppendLine("APAGADO " + a); }
    if (n > 0) { EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("cena salva=" + EditorSceneManager.SaveScene(cena)); }
    foreach (var a in ALVOS) sb.AppendLine("conferência: " + a + (Achar(a) ? " AINDA EXISTE — FALHA" : " não existe mais — OK"));
    sb.AppendLine("Regerar os derivados (PisosCelula / Setores / núcleo Gerado) — coordenador, uma vez no fim.");
    Log(sb); return sb.ToString();
  }
  static void Log(StringBuilder sb) { System.IO.File.AppendAllText(DIR + "aplicar_log.txt", sb.ToString() + "\n"); }
}

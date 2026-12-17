// 14/10/2026 — abre a tela de criação (em Play) e tira print de cada aba/sub-aba (ScreenCapture: sem câmera nem RenderTexture
// extra). Saída: tools/ue/prints_criacao/<aba>_<sub>.png e um relatório com o que cada grade mostrou.
using UnityEngine; using System; using System.Linq; using System.Reflection; using System.Text; using Cysharp.Threading.Tasks;
public static class Script {
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/prints_criacao/";
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; Rodar().Forget(); return "iniciado"; }
  static async UniTaskVoid Rodar() {
    var sb = new StringBuilder();
    try {
      System.IO.Directory.CreateDirectory(Pasta);
      foreach (var f in System.IO.Directory.GetFiles(Pasta)) System.IO.File.Delete(f);
      var tipo = Type.GetType("PipaVerse.Demo.CriacaoGenies, Assembly-CSharp");
      var c = (MonoBehaviour)UnityEngine.Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
      if (c == null) { sb.Append("CriacaoGenies não encontrada"); return; }
      tipo.GetMethod("Mostrar").Invoke(c, new object[] { true, "", false });
      var raiz = (RectTransform)tipo.GetField("raiz", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
      int irmaoAntes = raiz.GetSiblingIndex(); raiz.SetAsLastSibling();
      var canvasRaiz = raiz.GetComponentInParent<Canvas>().rootCanvas; int ordemAntes = canvasRaiz.sortingOrder;
      await UniTask.Delay(2500, ignoreTimeScale: true);
      var tipoAba = tipo.GetNestedType("Aba", BindingFlags.NonPublic);
      var mudarAba = tipo.GetMethod("MudarAba", BindingFlags.NonPublic | BindingFlags.Instance);
      var mudarSub = tipo.GetMethod("MudarSub", BindingFlags.NonPublic | BindingFlags.Instance);
      var subAbas = tipo.GetMethod("SubAbas", BindingFlags.NonPublic | BindingFlags.Instance);
      var grade = (RectTransform)tipo.GetField("grade", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
      var status = (UnityEngine.UI.Text)tipo.GetField("statusTexto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
      foreach (var nomeAba in new[] { "Corpo", "Pele", "Cabelo", "Rosto", "Roupas" }) {
        var a = Enum.Parse(tipoAba, nomeAba);
        mudarAba.Invoke(c, new[] { a });
        await UniTask.Delay(600, ignoreTimeScale: true);
        var subs = ((System.Collections.IEnumerable)subAbas.Invoke(c, new[] { a })).Cast<object>().Select(x => (string)x.GetType().GetField("Item1").GetValue(x)).ToList();
        foreach (var s in subs) {
          mudarSub.Invoke(c, new object[] { s });
          await UniTask.Delay(900, ignoreTimeScale: true);
          int itens = grade.childCount; int comIcone = grade.GetComponentsInChildren<UnityEngine.UI.Image>(true).Count(i => i.name == "icone");
          int soTexto = 0; foreach (Transform t in grade) if (t.Find("t") != null && t.Find("icone") == null) soTexto++;
          sb.Append($"{nomeAba}/{s}: {itens} itens ({comIcone} com ícone, {soTexto} só com texto) status='{status.text}'\n");
          ScreenCapture.CaptureScreenshot(Pasta + nomeAba + "_" + s + ".png");
          await UniTask.Delay(700, ignoreTimeScale: true);
        }
      }
      raiz.SetSiblingIndex(irmaoAntes);
      tipo.GetMethod("Mostrar").Invoke(c, new object[] { false, "", false });
    } catch (Exception e) { sb.Append("ERRO " + e); }
    finally { System.IO.File.WriteAllText(Pasta + "relatorio.txt", sb.ToString()); }
  }
}

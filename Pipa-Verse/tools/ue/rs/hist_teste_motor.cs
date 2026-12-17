using System.IO; using UnityEngine; using PipaVerse.Demo; using PipaVerse.Historia;
public static class Script { public static string Run() {
  var orig = Persistencia.Atual; var pasta = Path.Combine(Path.GetTempPath(), "pv_teste_motor"); if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
  Persistencia.Atual = new ArmazenamentoLocal(pasta); var go = new GameObject("teste_motor"); var s = "";
  try {
    var e = EstadoDemo.Novo(); int c0 = e.reeloCoins;
    var m = go.AddComponent<MotorHistoria>(); m.estado = e;
    string cap = @"{""id"":""capT"",""ordem"":1,""titulo"":""T"",""nivelAoConcluir"":2,""missoes"":[
      {""id"":""T.1"",""titulo"":""a"",""passos"":[
        {""tipo"":""gravar"",""chave"":""lider"",""valor"":""dividida""},
        {""tipo"":""se"",""chave"":""lider"",""valor"":""dividida"",""entao"":[{""tipo"":""recompensa"",""id"":""t1"",""coins"":50},{""tipo"":""gravar"",""chave"":""ramo"",""valor"":""entao""}],""senao"":[{""tipo"":""gravar"",""chave"":""ramo"",""valor"":""senao""}]},
        {""tipo"":""evento"",""nome"":""ev""}]},
      {""id"":""T.2"",""titulo"":""b"",""passos"":[{""tipo"":""pipinha"",""cor"":""amarela""},{""tipo"":""recompensa"",""id"":""t1"",""coins"":50}]}]}";
    m.CarregarDeTexto(cap);
    System.Action fim = null; m.eventos["ev"] = (p, ok) => fim = ok;
    m.Continuar();
    s += $"parado no evento: missao={e.campanha.missao} passo={e.campanha.passo} emMissao={MotorHistoria.EmMissao}; ";
    fim();
    var c = e.campanha;
    s += $"fim: concl={string.Join(",", c.missoesConcluidas)} caps={string.Join(",", c.capitulosConcluidos)} nivel={c.nivelNarrativo} pipinhas={string.Join(",", c.pipinhas)} ramo={c.Escolha("ramo")} coins+={e.reeloCoins - c0} emMissao={MotorHistoria.EmMissao}";
  } catch (System.Exception ex) { s += "EXCECAO " + ex.Message; }
  finally { Object.DestroyImmediate(go); Persistencia.Atual = orig; }
  return s; } }

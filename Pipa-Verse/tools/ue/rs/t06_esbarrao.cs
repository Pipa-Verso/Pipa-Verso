using System; using System.Linq; using System.Reflection; using System.Text; using System.Collections; using System.Collections.Generic;
using UnityEngine; using UnityEngine.AI; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
// T06 (21/10, 3ª rodada): ESBARRÃO com os componentes DO JOGO, em modo de edição (sem Play), numa só chamada.
// Em modo de edição a cena não tem Morador (o Jogo.cs cria em Play a partir dos MoradorInfo). Aqui o morador é montado COMO O JOGO
// MONTA: clone de um MoradorInfo da cena (o mesmo objeto, avatar e escala), Morador.Configurar (camada Moradores, cápsula do
// parado ou CharacterController do pedestre), NavegacaoNpc.Iniciar (NavMeshAgent no NavMesh, como em Play) e CerebroNpc com o
// contexto da IA (ContextoNpc: morador, navegação, agente, parâmetros). O JOGADOR é um objeto com CharacterController (medidas do
// jogador da cena, camada Jogador) + PipaVerse.Jogador + o EsbarraoJogador REAL. O jogador corre a 5,2 m/s de frente através do
// morador, 3 vezes seguidas (o código antigo derrubava no 3º), movido pelo CharacterController.Move de verdade, e o
// EsbarraoJogador.Update real roda a cada 0,05 s de corrida. Dois moradores: um PEDESTRE (anda pelo NavMesh) e um PARADO.
// Mede: o que o EsbarraoJogador fez (tarefa dada ao cérebro, tamanho do passo e o alvo do passo no NavMesh), se algum corpo físico
// foi criado/acordado/derrubado (CorpoAtivo), se a reação antiga (ReacaoNpc) disparou, se houve evento Empurrado, e quanto o
// morador foi deslocado pelo contato. No fim TUDO o que foi criado é apagado (nada é gravado na cena).
// Limite honesto: o NavMeshAgent só anda em Play — aqui se mede o PEDIDO do passo (alvo e velocidade), não a caminhada.
public static class Script {
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).FirstOrDefault(t => t != null);
  const BindingFlags BI = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  static object F(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BI | BindingFlags.DeclaredOnly); if (f != null) return f.GetValue(o); } return null; }
  static void SetF(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BI | BindingFlags.DeclaredOnly); if (f != null) { f.SetValue(o, v); return; } } }
  static object Call(object o, string n, params object[] a) { var m = o.GetType().GetMethods(BI).First(x => x.Name == n && x.GetParameters().Length == a.Length); return m.Invoke(o, a); }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "play/compilando: não roda";
    var sb = new StringBuilder();
    var tInfo = T("PipaVerse.MoradorInfo"); var tMor = T("PipaVerse.Morador"); var tCer = T("PipaVerse.GTA4.CerebroNpc"); var tNav = T("PipaVerse.NavegacaoNpc");
    var tJog = T("PipaVerse.Jogador"); var tEsb = T("PipaVerse.GTA4.EsbarraoJogador"); var tCA = T("PipaVerse.GTA4.CorpoAtivo"); var tReac = T("PipaVerse.ReacaoNpc");
    var tEv = T("PipaVerse.GTA4.EventosUrbanos"); var tCtx = T("PipaVerse.GTA4.ContextoNpc"); var tPar = T("PipaVerse.GTA4.ParametrosIaNpc");
    var listaEv = (IList)tEv.GetField("ativos", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    sb.Append($"ESBARRÃO (componentes do jogo, modo de edição) {DateTime.Now:dd/MM HH:mm:ss}\n");
    var jogReal = (Component)UnityEngine.Object.FindFirstObjectByType(tJog);
    var ccReal = jogReal != null ? jogReal.GetComponent<CharacterController>() : null;
    var infos = UnityEngine.Object.FindObjectsByType(tInfo, FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID).Cast<Component>().ToArray();
    sb.Append($"MoradorInfo na cena: {infos.Length} · jogador da cena: {(jogReal != null ? jogReal.name : "—")} (CharacterController r={ccReal?.radius:F2} h={ccReal?.height:F2})\n");
    var vMin = (float)F(F(T("PipaVerse.GTA4.ParametrosQueda").GetProperty("Padrao").GetValue(null), "gatilhos"), "esbarraoVelocidadeMin");
    sb.Append($"corrida do jogador 5,2 m/s · esbarraoVelocidadeMin={vMin} m/s · o corpo físico (camada 13) ignora a camada Jogador (9)? {Physics.GetIgnoreLayerCollision(13, 9)}\n");

    foreach (var tipo in new[] { "pedestre", "parado" }) {
      Component fonte = null; Vector3 ponto = default; bool achou = false;
      foreach (var cand in infos.Where(i => (string)F(i, "kind") == tipo)) {
      if (achou) break; fonte = cand;
      // ponto livre no NavMesh perto dele
      for (int k = 0; k < 64 && !achou; k++) {
        var tenta = fonte.transform.position + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * (3f + (k / 16) * 4f);
        if (!NavMesh.SamplePosition(tenta, out var h, 1.0f, NavMesh.AllAreas)) continue;
        // corredor da corrida livre (de 3 m antes a 2 m depois, 0,35–1,8 m de altura) e ninguém num raio de 3 m
        if (Physics.CheckCapsule(h.position + new Vector3(-3f, 0.7f, 0f), h.position + new Vector3(2f, 0.7f, 0f), 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;
        if (Physics.CheckCapsule(h.position + new Vector3(-3f, 1.4f, 0f), h.position + new Vector3(2f, 1.4f, 0f), 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;
        if (Physics.OverlapSphere(h.position + Vector3.up, 3f, (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore).Length > 0) continue;
        if (!NavMesh.SamplePosition(h.position + Vector3.forward * 0.7f, out _, 0.3f, NavMesh.AllAreas) || !NavMesh.SamplePosition(h.position - Vector3.forward * 0.7f, out _, 0.3f, NavMesh.AllAreas)) continue;
        ponto = h.position; achou = true;
      }
      }
      if (fonte == null) { sb.Append($"\n[{tipo}] nenhum MoradorInfo deste tipo\n"); continue; }
      if (!achou) { sb.Append($"\n[{tipo}] sem ponto livre no NavMesh perto de {fonte.name}\n"); continue; }
      var lixo = new List<GameObject>();
      sb.Append($"\n[{tipo.ToUpper()}] clone de '{fonte.name}' num ponto livre do NavMesh {ponto}\n");
      try {
        var npc = UnityEngine.Object.Instantiate(fonte.gameObject); npc.name = "T06_morador_teste_" + tipo; lixo.Add(npc);
        npc.transform.SetPositionAndRotation(ponto, Quaternion.LookRotation(Vector3.left));   // de frente para o jogador que vem
        int seed = 7; Func<float> rand = () => { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; };
        var mor = npc.AddComponent(tMor);
        try { Call(mor, "Configurar", rand); } catch (Exception e) { sb.Append("  Morador.Configurar: " + (e.InnerException ?? e).Message + " (segue com o que montou)\n"); }
        Component nav = null; bool navOk = false;
        if (tipo == "pedestre") {
          nav = npc.AddComponent(tNav);
          try { navOk = (bool)tNav.GetMethod("Iniciar").Invoke(nav, new object[] { new List<Vector3> { ponto, ponto + Vector3.left * 6f }, 1.3f }); } catch (Exception e) { sb.Append("  NavegacaoNpc.Iniciar: " + (e.InnerException ?? e).Message + "\n"); }
        }
        var cer = npc.AddComponent(tCer);
        // o contexto que CerebroNpc.Preparar monta (sem a ficha do VidaNpc, que vem do Jogo em Play)
        var ctx = Activator.CreateInstance(tCtx);
        SetF(ctx, "go", npc); SetF(ctx, "t", npc.transform); SetF(ctx, "m", mor); SetF(ctx, "nav", nav); SetF(ctx, "ag", npc.GetComponent<NavMeshAgent>());
        SetF(ctx, "par", tPar.GetProperty("Atual", BindingFlags.Static | BindingFlags.Public).GetValue(null)); SetF(ctx, "rnd", new System.Random(1));
        SetF(cer, "c", ctx);
        bool podeAndar = (bool)tCtx.GetProperty("PodeAndar").GetValue(ctx);
        var cols = npc.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && c.gameObject.activeInHierarchy && c.gameObject.layer == 8).ToArray();
        sb.Append($"  montado como no jogo: navegação={navOk} · PodeAndar={podeAndar} · colisores ativos na camada Moradores: {(cols.Length == 0 ? "nenhum" : string.Join(", ", cols.Select(c => c.GetType().Name)))}\n");
        bool semColisor = cols.Length == 0;
        if (semColisor) {
          // pedestre com NavMeshAgent: o NavegacaoNpc desliga o CharacterController; para o teste o esbarrão precisa ENXERGAR o
          // morador, então a cápsula dele (as medidas do próprio CharacterController) fica ligada como colisor — o pior caso
          var cc0 = npc.GetComponent<CharacterController>();
          var cap = npc.AddComponent<CapsuleCollider>(); cap.radius = cc0 != null ? cc0.radius : 0.3f; cap.height = cc0 != null ? cc0.height : 1.7f; cap.center = cc0 != null ? cc0.center : Vector3.up * 0.85f;
          sb.Append("  (sem colisor ligado: o EsbarraoJogador nem o veria — para o teste foi ligada uma cápsula com as medidas dele, o pior caso)\n");
        }
        Physics.SyncTransforms();

        var jog = new GameObject("T06_jogador_teste"); lixo.Add(jog); jog.layer = 9;
        var cc = jog.AddComponent<CharacterController>();
        // as medidas que o Jogador.cs põe no Awake (RAIO, CENTRO_AOS_PES; stepOffset 0,2; skinWidth 0,02)
        float raioJ = (float)tJog.GetField("RAIO", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null), cpJ = (float)tJog.GetField("CENTRO_AOS_PES", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
        cc.radius = raioJ; cc.height = 2f * cpJ; cc.center = new Vector3(0, cpJ, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.02f; cc.minMoveDistance = 0f;
        sb.Append($"  jogador: CharacterController r={cc.radius:F2} m, altura {cc.height:F2} m (Jogador.RAIO/CENTRO_AOS_PES)\n");
        jog.AddComponent(tJog);
        var esb = jog.AddComponent(tEsb); Call(esb, "Awake");
        var reac = npc.GetComponent(tReac);
        var npcPos0 = npc.transform.position; int nEv0 = listaEv.Count;
        var dtU = Mathf.Max(Time.deltaTime, 1e-3f);
        for (int passada = 1; passada <= 3; passada++) {
          ((IDictionary)F(esb, "ultimo")).Clear();           // 3 esbarrões seguidos (o código antigo: o 3º em 2 s = CAI)
          var at0 = F(cer, "atual"); if (at0 != null) { Call(at0, "Terminar", ctx); SetF(cer, "atual", null); }
          var ini = npc.transform.position + Vector3.left * 2.5f; ini.y = npc.transform.position.y + 0.05f;
          cc.enabled = false; jog.transform.position = ini; cc.enabled = true; Physics.SyncTransforms();
          string tarefa = "nenhuma"; float passo = -1f; Vector3 lado = Vector3.zero; Vector3? alvo = null; float menorDist = 99f; float maxV = 0f;
          for (int k = 0; k < 20; k++) {
            var p0 = jog.transform.position;
            cc.Move(Vector3.right * 5.2f * 0.05f + Vector3.down * 0.02f);
            Physics.SyncTransforms();
            var dv = jog.transform.position - p0; dv.y = 0f; maxV = Mathf.Max(maxV, dv.magnitude / 0.05f);
            SetF(esb, "ant", p0); SetF(esb, "temAnt", true); SetF(esb, "tAcum", 0.05f - dtU);   // o Update soma dt e mede em 0,05 s
            Call(esb, "Update");
            var d = npc.transform.position - jog.transform.position; d.y = 0f; menorDist = Mathf.Min(menorDist, d.magnitude);
            var at = F(cer, "atual");
            if (at != null && tarefa == "nenhuma") { tarefa = at.GetType().Name; passo = (float)F(at, "passo"); lado = (Vector3)F(at, "lado"); alvo = nav != null ? (Vector3?)F(nav, "destino") : null; }
          }
          var corpo = npc.GetComponent(tCA);
          string estado = corpo != null ? tCA.GetProperty("Estado").GetValue(corpo) + (((bool)tCA.GetProperty("Acordado").GetValue(corpo)) ? " (acordado)" : "") : "nenhum corpo físico criado";
          bool rAtivo = reac != null && (bool)tReac.GetProperty("Ativo").GetValue(reac);
          var desl = npc.transform.position - npcPos0; desl.y = 0f;
          string alvoTxt = alvo.HasValue ? $"{Vector3.ProjectOnPlane(alvo.Value - npcPos0, Vector3.up).magnitude:F2} m do lugar dele, direção {Vector3.ProjectOnPlane(alvo.Value - npcPos0, Vector3.up).normalized} (a corrida é em +X)" : "—";
          sb.Append($"  {passada}º esbarrão: jogador a {maxV:F1} m/s, menor distância jogador×morador {menorDist:F2} m · tarefa dada ao cérebro: {tarefa}" + (passo >= 0 ? $" (passo {passo:F2} m para o lado {lado})" : "") + $" · alvo do passo no NavMesh: {alvoTxt}\n");
          sb.Append($"     corpo físico (CorpoAtivo): {estado} · ReacaoNpc: {(reac == null ? "não existe neste morador" : "ativo=" + rAtivo)} · morador empurrado pelo contato: {desl.magnitude:F3} m\n");
        }
        var tipos = new List<string>();
        for (int i = nEv0; i < listaEv.Count; i++) { var e = listaEv[i]; if ((GameObject)F(e, "vitima") == npc) tipos.Add(F(e, "tipo").ToString()); }
        sb.Append($"  eventos anunciados contra o morador: {tipos.Count} {(tipos.Count > 0 ? "(" + string.Join(",", tipos) + ")" : "")} · CorpoAtivo criado no morador: {(npc.GetComponent(tCA) != null)}\n");
      } catch (Exception e) { sb.Append("  ERRO: " + (e.InnerException ?? e)).Append('\n'); }
      finally { for (int i = lixo.Count - 1; i >= 0; i--) if (lixo[i] != null) UnityEngine.Object.DestroyImmediate(lixo[i]); }
    }
    var txt = sb.ToString();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T06_npcs_lancados/esbarrao_real.txt", txt);
    return txt;
  }
}

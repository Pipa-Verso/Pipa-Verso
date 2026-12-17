// t17 rodada13 (16/11/2026) — janela de APOIO do pé direito da corrida com a pipa (morador_correr_pipa) no clipe REGERADO (rodada 12).
// Causa do deslize de 34–43 cm por apoio na prova da corrida (02:26): o CorredorPipa mede a passada do clipe NO esqueleto do morador
// pela velocidade da ponta do pé direito × quadril dentro de AjustesPerseguicao.ladrao.correrPipaApoio (frações do ciclo; hoje 0,0–0,2,
// escolhidas para o clipe ANTIGO). No clipe novo o pé direito só fica apoiado parte dessa janela → passada medida 2,62 m (o Blender anda
// 2,30 m por ciclo) → o ciclo toca devagar demais para a velocidade e o pé apoiado escorrega.
// Fora do Play (editor parado), sem cena: toca o clipe no avatar real (EsqueletoAvatar.prefab, PlayableGraph como o jogo), acha a janela
// em que a PONTA do pé direito (osso Toes, o mesmo do CorredorPipa) está na altura mínima ±6 mm, e calcula a passada como o CorredorPipa.
// MODO "medir": só escreve; MODO "gravar": troca SÓ o correrPipaApoio no Resources/perseguicao_pipa.json (cópia em rodada13_clipes/antes/).
// Saída: tools/agentes_12-11/t17_andar/rodada13_clipes/correr_apoio.txt, linha T17_APOIO=OK|ERRO.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using UnityEngine.Playables; using UnityEngine.Animations; using System.Linq; using System.Text; using System.IO; using System.Globalization;
public static class Script {
  const string MODO_P = "@MODO@";
  static string MODO => MODO_P.StartsWith("@") ? "medir" : MODO_P;
  const string CLIPE = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/morador_correr_pipa.anim";
  const string PREFAB = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
  const string JSON = "Assets/PipaVerse/Resources/perseguicao_pipa.json";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada13_clipes/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "T17_APOIO=ERRO Play/compilando";
    var sb = new StringBuilder(); string fim; Scene cena = default; bool tem = false;
    try {
      var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIPE); var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
      if (clip == null || prefab == null) return "T17_APOIO=ERRO sem clipe/prefab";
      cena = EditorSceneManager.NewPreviewScene(); tem = true;
      var go = (GameObject)Object.Instantiate(prefab); SceneManager.MoveGameObjectToScene(go, cena); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
      var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.enabled = true;
      var pe = an.GetBoneTransform(HumanBodyBones.RightToes) ?? an.GetBoneTransform(HumanBodyBones.RightFoot); var qd = an.GetBoneTransform(HumanBodyBones.Hips);
      var g = PlayableGraph.Create("t17_apoio"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
      var o = AnimationPlayableOutput.Create(g, "a", an); var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); o.SetSourcePlayable(cp); g.Play();
      float dur = clip.length; int N = Mathf.RoundToInt(dur * 120f);
      var y = new float[N]; var rel = new Vector3[N];
      for (int i = 0; i < N; i++) { float t = dur * i / N; cp.SetTime(t); cp.SetTime(t); g.Evaluate(0f); y[i] = pe.position.y; var d = pe.position - qd.position; d.y = 0f; rel[i] = d; }
      // passada atual (janela do json) como o CorredorPipa faz
      var A = PipaVerse.AjustesPerseguicao.Atual.ladrao; System.Func<float, Vector3> R = f => { cp.SetTime(f * dur); cp.SetTime(f * dur); g.Evaluate(0f); var d = pe.position - qd.position; d.y = 0f; return d; };
      float passoAtual = (R(A.correrPipaApoio.y) - R(A.correrPipaApoio.x)).magnitude / ((A.correrPipaApoio.y - A.correrPipaApoio.x) * dur) * dur;
      g.Destroy();
      float mn = y.Min(); var ap = y.Select(v => v <= mn + 0.006f).ToArray();
      // janela circular mais longa
      int melhor0 = -1, melhorL = 0;
      for (int i = 0; i < N; i++) { if (!ap[i] || ap[(i - 1 + N) % N]) continue; int L = 0; while (L < N && ap[(i + L) % N]) L++; if (L > melhorL) { melhorL = L; melhor0 = i; } }
      if (melhor0 < 0 || melhorL < 4) { fim = "T17_APOIO=ERRO nenhuma janela de apoio da ponta do pé direito"; }
      else {
        // margem de 1 quadro em cada ponta (pé chegando/saindo); frações do ciclo (podem passar de 1 se a janela cruza o laço → desloca)
        int i0 = melhor0 + 1, i1 = melhor0 + melhorL - 2; float fx = (float)i0 / N, fy = (float)i1 / N;
        if (fy > 1f) { fx -= 1f; fy -= 1f; }
        if (fx < 0f) { // a janela cruza o laço: usa a parte depois do 0 se for a maior, senão a de antes
          if (fy > -fx) fx = 0f; else { fy = 1f - 1e-4f; fx += 1f; }
        }
        float vel = (rel[(i1 % N + N) % N] - rel[(i0 % N + N) % N]).magnitude / ((i1 - i0) * dur / N);
        float passoNovo = vel * dur;
        sb.AppendLine($"clipe {clip.name} {dur:F4} s; ponta do pé direito apoiada nos quadros {melhor0}…{melhor0 + melhorL - 1} de {N} (a 120/s), mínimo {mn:F4} m");
        sb.AppendLine($"janela do json hoje {A.correrPipaApoio.x:F3}–{A.correrPipaApoio.y:F3} → passada {passoAtual:F3} m; janela nova {fx:F3}–{fy:F3} → passada {passoNovo:F3} m (Blender: 3,018 m/s × {dur:F4} s = {3.018f * dur:F3} m)");
        bool ok = Mathf.Abs(passoNovo - 3.018f * dur) < 0.10f;
        if (!ok) fim = $"T17_APOIO=ERRO passada nova {passoNovo:F3} m longe da do Blender {3.018f * dur:F3} m (nada gravado)";
        else if (MODO == "gravar") {
          var txt = File.ReadAllText(JSON);
          var rx = new System.Text.RegularExpressions.Regex("(\"correrPipaApoio\"\\s*:\\s*\\{\\s*\"x\"\\s*:\\s*)[-0-9.eE]+(\\s*,\\s*\"y\"\\s*:\\s*)[-0-9.eE]+");
          if (rx.Matches(txt).Count != 1) fim = "T17_APOIO=ERRO correrPipaApoio não achado 1 vez no json (nada gravado)";
          else {
            txt = rx.Replace(txt, m => m.Groups[1].Value + fx.ToString("0.0000", CI) + m.Groups[2].Value + fy.ToString("0.0000", CI));
            File.WriteAllText(JSON, txt); AssetDatabase.ImportAsset(JSON, ImportAssetOptions.ForceSynchronousImport);
            fim = $"T17_APOIO=OK gravado correrPipaApoio {fx:F4}–{fy:F4} (passada {passoAtual:F3} → {passoNovo:F3} m)";
          }
        } else fim = $"T17_APOIO=OK (medir) janela nova {fx:F4}–{fy:F4}, passada {passoAtual:F3} → {passoNovo:F3} m";
      }
    } catch (System.Exception ex) { fim = "T17_APOIO=ERRO exceção " + ex; }
    finally { if (tem) EditorSceneManager.ClosePreviewScene(cena); }
    sb.AppendLine(fim); Directory.CreateDirectory(PASTA); File.WriteAllText(PASTA + "correr_apoio.txt", sb.ToString());
    return fim;
  }
}

using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var av = jogo.GetType().GetField("avatarJogador", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).GetValue(jogo) as PipaVerse.Avatares.AvatarJogador;
  var est = jogo.GetType().GetField("estado", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).GetValue(jogo);
  var def = est.GetType().GetField("avatarGenies").GetValue(est) as string;
  var t = typeof(PipaVerse.Avatares.AvatarJogador).Assembly.GetTypes().Concat(System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })).First(x => x.Name == "AvatarLods" && x.IsEnum);
  var arr = System.Array.CreateInstance(t, 1); arr.SetValue(System.Enum.Parse(t, "High"), 0);
  var m = typeof(PipaVerse.Avatares.AvatarJogador).GetMethod("Carregar");
  var tarefa = m.Invoke(av, new object[] { def, arr });
  tarefa.GetType().GetMethod("Forget", System.Type.EmptyTypes)?.Invoke(tarefa, null);
  return "recarregando o jogador em High"; } }

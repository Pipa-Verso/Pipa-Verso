// B5.3 | bash tools/rs.sh pv_coleta.cs 60
// Síncrono no thread do Play. Não ceder frames enquanto o evento estiver isolado.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using PipaVerse;
using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    const BindingFlags Privado = BindingFlags.NonPublic | BindingFlags.Instance;
    const float Dt = 1f / 60f;
    static readonly Vector3 Mao = new Vector3(0, 80, 0);

    public static string Run()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "ReeloCity" ||
            SceneManager.GetSceneByName("Quarto").isLoaded || !EstadoDemo.SemGravarTeste || !EstadoDemo.SemGravar)
            return "ABORT requer Play ReeloCity sem Quarto, SemGravarTeste e SemGravar ativos";

        var evento = typeof(Pipa).GetField("AoAparar", BindingFlags.Static | BindingFlags.NonPublic);
        if (evento == null || evento.FieldType != typeof(Action<Pipa, Pipa>) || evento.IsInitOnly)
            return "ABORT não foi possível isolar Pipa.AoAparar";
        var original = evento.GetValue(null);
        var random = UnityEngine.Random.state;
        var log = new StringBuilder($"B5.3 assembly={typeof(Pipa).Module.ModuleVersionId}\n");
        int falhas = 0;
        try
        {
            evento.SetValue(null, null);
            if (evento.GetValue(null) != null) return "ABORT evento ainda conectado";
            foreach (string caso in new[] { "jogador", "crianca", "bag-cheia", "guardar-longe" })
            {
                try { Medir(caso, log); log.AppendLine("OK " + caso); }
                catch (Exception e) { falhas++; log.AppendLine($"FALHA {caso} {e.GetBaseException()}"); }
            }
        }
        finally
        {
            evento.SetValue(null, original);
            UnityEngine.Random.state = random;
        }
        Exigir(ReferenceEquals(original, evento.GetValue(null)), "Evento original não restaurado");
        return log.AppendLine($"falhas={falhas} evento restaurado").ToString();
    }

    static void Exigir(bool ok, string mensagem)
    {
        if (!ok) throw new InvalidOperationException(mensagem);
    }

    static Pipa Criar(List<Pipa> pipas, string nome, float comprimento, bool leve)
    {
        var p = new Pipa(new Vento { rajadas = 0 }, Color.white);
        pipas.Add(p);
        p.owner = nome;
        p.leve = leve;
        p.colideObstaculos = false;
        p.Lancar(Mao);
        p.lineLength = comprimento;
        p.position = Mao + new Vector3(0.8f, 0.6f, 0) * comprimento;
        var pts = (Vector3[])typeof(Pipa).GetField("linePts", Privado).GetValue(p);
        for (int i = 0; i < pts.Length; i++)
            pts[i] = Vector3.Lerp(Mao, p.position, (float)i / (pts.Length - 1));
        p.Linha.SetPositions(pts);
        return p;
    }

    static void Medir(string caso, StringBuilder log)
    {
        var pipas = new List<Pipa>();
        var raiz = new GameObject("PV_coleta_" + caso);
        raiz.SetActive(false);
        try
        {
            var jogador = Criar(pipas, "PV_jogador", 16, false);
            var crianca = Criar(pipas, "PV_crianca", 16, true);
            var alvo = Criar(pipas, "PV_alvo", 8, true);
            var primeiro = caso == "crianca" ? crianca : jogador;
            var segundo = primeiro == jogador ? crianca : jogador;
            var eq = new EstadoEquipamento();
            Equip.Inicial(eq);
            if (caso == "bag-cheia") Equip.CriarPipa(eq, 1, "reserva");
            var equipada = Equip.PipaEquipada(eq);
            int Total() => eq.itens.Count(i => i.tipo == "pipa");
            int antes = Total(), eventos = 0, passos = 0;
            Pipa coletor = null;
            float distancia = -1, distanciaNo = -1;

            // Missao inativa usa o filtro real de pipaJogador. Só a entrega final substitui
            // Jogo.AoApararPipa, que também salvaria, alteraria o contador global e chamaria o HUD.
            var missao = raiz.AddComponent<Missao>();
            missao.pipaJogador = jogador;
            missao.aoJogadorAparar = dono => {
                string local = Equip.LocalParaNovo(eq, "pipa");
                Equip.CriarPipa(eq, 1, "aparada", local, $"Pipa aparada de {dono}");
            };
            var entregar = (Action<Pipa, Pipa>)Delegate.CreateDelegate(typeof(Action<Pipa, Pipa>),
                missao, typeof(Missao).GetMethod("AoAparar", Privado));
            var fracao = typeof(Pipa).GetField("emboladaFracao", Privado);
            void Receber(Pipa quem, Pipa qual)
            {
                eventos++;
                Exigir(qual == alvo && (quem == jogador || quem == crianca), "Evento fora do par de teste");
                coletor = quem;
                distancia = Vector3.Distance(quem.position, quem.Ancora);
                distanciaNo = Vector3.Distance(quem.PontoNaLinha((float)fracao.GetValue(qual), out _), quem.Ancora);
                entregar(quem, qual);
            }

            Pipa.AoAparar += Receber;
            try
            {
                alvo.Cortar(0f);
                Exigir(alvo.Avoada, "Alvo não ficou livre");
                alvo.ApararNoAr(primeiro, 0.5f);
                alvo.ApararNoAr(segundo, 0.5f);
                Exigir(alvo.EmboladaEm == primeiro && eventos == 0 && Total() == antes, "Disputa ou crédito no contato");
                var ctrl = new ControlesPipa();
                if (caso == "guardar-longe")
                {
                    float no = Vector3.Distance(primeiro.PontoNaLinha(0.5f, out _), Mao);
                    Exigir(no > Pipa.DIST_APARAR, "Nó já estava na mão");
                    primeiro.Guardar();
                    alvo.Update(Dt, Mao, ctrl);
                    log.AppendLine($"Guardar nó inicial={no:F2} m eventos={eventos} novas={Total()-antes} alvo={alvo.state}");
                    Exigir(eventos == 0 && Total() == antes && alvo.Avoada, "Guardar longe deve soltar sem coletar");
                    return;
                }

                // O perdedor recolhe primeiro. A mesma avoada continua reservada ao vencedor.
                void Recolher(Pipa p)
                {
                    p.Recolher();
                    int i = 0;
                    while (p.Active && i++ < 1200)
                    {
                        p.Update(Dt, Mao, ctrl);
                        alvo.Update(Dt, Mao, ctrl);
                        passos++;
                    }
                    Exigir(p.state == EstadoPipa.Guardada, $"Recolhimento de {p.owner} terminou em {p.state}");
                }
                Recolher(segundo);
                Exigir(alvo.EmboladaEm == primeiro && eventos == 0 && Total() == antes, "Perdedor coletou ou soltou a pipa");
                Recolher(primeiro);
                Exigir(eventos == 1 && coletor == primeiro && alvo.state == EstadoPipa.Guardada &&
                    alvo.EmboladaEm == null, "Coleta ausente, repetida ou pelo participante errado");
                Exigir(distancia < 2f || distanciaNo < Pipa.DIST_APARAR, "Coletou antes da chegada à mão");
                segundo.Lancar(Mao);
                alvo.ApararNoAr(segundo, 0.5f);
                segundo.Guardar();
                primeiro.Recolher();
                alvo.Update(Dt, Mao, ctrl);
                var novas = eq.itens.Where(i => i.tipo == "pipa" && i.origem == "aparada").ToList();
                int esperado = primeiro == jogador ? 1 : 0;
                log.AppendLine($"{caso} coletor={coletor.owner} passos={passos} pipa={distancia:F2} m nó={distanciaNo:F2} m " +
                    $"eventos={eventos} antes={antes} depois={Total()} destino={novas.FirstOrDefault()?.local}");
                Exigir(eventos == 1 && novas.Count == esperado && Total() == antes + esperado &&
                    Equip.PipaEquipada(eq) == equipada, "Contagem indevida após nova tentativa");
                if (esperado == 1)
                    Exigir(novas[0].local == (caso == "bag-cheia" ? "bau" : "bag") &&
                        novas[0].nome == "Pipa aparada de " + alvo.owner, "Destino ou dono incorreto");
            }
            finally { Pipa.AoAparar -= Receber; }
        }
        finally
        {
            foreach (var p in pipas) p.Desembolar();
            foreach (var p in pipas) p.Destruir();
            UnityEngine.Object.Destroy(raiz);
        }
    }
}

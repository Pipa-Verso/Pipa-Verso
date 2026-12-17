// bash tools/rs.sh pv_fatear_b6.cs 60
// Play já protegido. Medição síncrona em passos simulados, sem passar um frame ao Jogo de teste.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse;
using PipaVerse.Demo;

public static class Script
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const float Dt = 1f / 60f;
    static readonly Vector3 Mao = new Vector3(0, 80, 0);
    static FieldInfo Campo(Type tipo, string nome) =>
        tipo.GetField(nome, F) ?? throw new MissingFieldException(tipo.FullName, nome);
    static bool Perto(float a, float b) => Mathf.Abs(a - b) < 0.01f;
    static void Exigir(bool ok, string motivo)
    {
        if (!ok) throw new InvalidOperationException(motivo);
    }

    public static string Run()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "ReeloCity" ||
            SceneManager.GetSceneByName("Quarto").isLoaded || !EstadoDemo.SemGravarTeste || !EstadoDemo.SemGravar)
            return "ABORT B6 requer Play ReeloCity sem Quarto, SemGravarTeste e SemGravar ativos";
        var real = UnityEngine.Object.FindFirstObjectByType<Jogo>();
        if (real == null || (bool)typeof(Jogo).GetProperty("NoQuarto", F).GetValue(real))
            return "ABORT B6 sem Jogo da cidade";

        var log = new StringBuilder();
        log.AppendLine($"Economia conforme HTML assembly={typeof(Pipa).Module.ModuleVersionId} dt={Dt} s, metros");
        var random = UnityEngine.Random.state;
        int falhas = 0;
        try
        {
            foreach (string caso in new[] { "recolher", "abandonar", "parcial", "preparar" })
            {
                try { Medir(caso, log); }
                catch (Exception e) { falhas++; log.AppendLine($"FALHA {caso} {e.GetBaseException()}"); }
            }
        }
        finally { UnityEngine.Random.state = random; }
        return log.AppendLine($"B6 falhas={falhas} (sem entrada, mapa ou prova visual)").ToString();
    }

    static void Medir(string caso, StringBuilder log)
    {
        // Inativo antes do AddComponent. Nunca substituir estado, pipa ou corteId do jogador.
        var raiz = new GameObject("PV_B6_" + caso);
        raiz.SetActive(false);
        Pipa p = null, copia = null;
        try
        {
            var jogo = raiz.AddComponent<Jogo>();
            var estado = new EstadoDemo();
            var eq = estado.equip;
            Equip.Inicial(eq);
            var linha = Equip.LinhaNoCarretel(eq, Equip.CarretelEquipado(eq));
            float antes = linha.metros;
            Exigir(Equip.PodeEmpinar(eq, out string motivo), motivo);
            p = new Pipa(new Vento { rajadas = 0 }, Color.white) {
                owner = "PV_B6", state = EstadoPipa.Voando, linhaNaMaoAoCortar = true,
                leve = false, lineLength = 40f, position = Mao + Vector3.right * 40f
            };
            Campo(typeof(Jogo), "estado").SetValue(jogo, estado);
            Campo(typeof(Jogo), "pipa").SetValue(jogo, p);
            var cobrar = typeof(Jogo).GetMethod("CobrarPerdaDoCorte", F);
            bool Cobrar() => (bool)cobrar.Invoke(jogo, null);
            Campo(typeof(Pipa), "anchor").SetValue(p, Mao);
            var pontos = (Vector3[])Campo(typeof(Pipa), "linePts").GetValue(p);
            for (int i = 0; i < pontos.Length; i++)
                pontos[i] = Vector3.Lerp(Mao, p.position, (float)i / (pontos.Length - 1));
            p.Linha.enabled = true;
            p.Linha.SetPositions(pontos);
            Exigir(!Cobrar() && linha.metros == antes, "Débito antes de cortar");
            p.Cortar(0.5f);
            var t = p.TrechoMao;
            Exigir(p.state == EstadoPipa.Cortada && p.TemTrechoMao && Perto(t.Comprimento, 20)
                && Perto(p.TrechoCortado, 20), "Corte de 40 m não produziu 20 + 20");
            Exigir(Cobrar(), "Primeira cobrança ausente");
            float saldo = linha.metros;
            log.AppendLine($"{caso} id={p.corteId} antes={antes:F1} mão={t.Comprimento:F2} " +
                $"trecho={p.TrechoCortado:F2} perda={p.PerdaCorte:F2} debitado={antes-saldo:F1} saldo={saldo:F1}");
            Exigir(Perto(p.PerdaCorte, 12) && Perto(saldo, antes - 12), "Divergiu da regra de 60% do trecho cortado");
            Exigir(!Cobrar() && linha.metros == saldo, "Cobrou duas vezes o mesmo corte");

            var ctrl = new ControlesPipa();
            var largados = (List<TrechoLinha>)Campo(typeof(Pipa), "largados").GetValue(p);
            if (caso == "recolher" || caso == "parcial")
            {
                p.RecolhendoTrecho = true;
                int passos = 0;
                while (p.TemTrechoMao && passos < 1200 && (caso == "recolher" || t.Comprimento > 10))
                {
                    float anterior = t.Comprimento;
                    p.Update(Dt, Mao, ctrl);
                    passos++;
                    Exigir(t.Comprimento < anterior && anterior - t.Comprimento <= p.VelRecolher * Dt + 0.001f,
                        $"Recolhimento irregular no passo {passos}");
                    Exigir(linha.metros == saldo, "Saldo mudou ao recolher");
                }
                p.RecolhendoTrecho = false;
                log.AppendLine($"B6.1 passos={passos} restante={Mathf.Max(0, t.Comprimento):F2} saldo={linha.metros:F1}");
                Exigir(passos > 1 && largados.Count == 0 && (caso == "recolher"
                    ? t.Acabou && !p.TemTrechoMao : p.TemTrechoMao && t.Comprimento <= 10), "Recolhimento incompleto");
            }
            if (caso == "abandonar" || caso == "parcial")
            {
                // Simula somente a ponta já assentada. Esticada, Largar e a lista são da simulação real.
                float resto = t.Comprimento;
                var ponta = Mao + Vector3.right * resto;
                Campo(typeof(TrechoLinha), "pontaChao").SetValue(t, ponta);
                p.Update(Dt, Mao, ctrl);
                Exigir(p.TemTrechoMao && t.Presa, "Largou dentro da folga");
                var longe = Mao - Vector3.right * (p.folgaLargarTrecho + 1f);
                p.Update(Dt, longe, ctrl);
                bool repetiu = Cobrar();
                float apos = linha.metros;
                p.Update(Dt, longe, ctrl);
                bool repetiuDepois = Cobrar();
                log.AppendLine($"B6.2 largados={largados.Count} restante={resto:F2} débito extra={saldo-apos:F1} " +
                    $"saldo={apos:F1} após repetir={linha.metros:F1}");
                Exigir(!p.TemTrechoMao && !t.Presa && largados.Count == 1 && largados[0] == t, "Abandono físico inválido");
                Exigir(!repetiu && !repetiuDepois && linha.metros == apos, "Cobrança repetida");
                // ACEITE B6.2 é mais estrito que o PLANO (sem cobrança extra). Não corrigir o saldo no teste.
                Exigir(Perto(apos, antes - 12), "Economia alterada");
                saldo = apos;
            }
            if (caso == "preparar")
            {
                var anterior = Equip.PipaEquipada(eq);
                Equip.MandarParaChao(eq, anterior, p.position.x, p.position.y, p.position.z, long.MaxValue);
                Exigir(!Equip.PodeEmpinar(eq, out _), "Liberou voo sem pipa");
                var outra = Equip.CriarPipa(eq, 1, "teste");
                Exigir(Equip.EquiparPipa(eq, outra, out motivo), motivo);
                Exigir(Equip.PodeEmpinar(eq, out motivo), motivo);
                copia = p.LargarCaida();
                Exigir(copia != null && p.state == EstadoPipa.Guardada, "Não separou a caída");
                p.emCorteT=1f; p.Lancar(Mao); Exigir(!p.emCorte,"corte herdado");
                Exigir(p.state == EstadoPipa.Voando && !p.TemTrechoMao && t.Acabou &&
                    Equip.PipaEquipada(eq) == outra && anterior.local == "chao", "Troca de pipa inválida");
                log.AppendLine($"B6.3 antiga={anterior.local} nova={p.state} saldo={linha.metros:F1}");
            }
            Exigir(!Cobrar() && linha.metros == saldo, "Débito duplicado após a ação");
            log.AppendLine("OK " + caso);
        }
        finally
        {
            try
            {
                if (p != null)
                {
                    p.TrechoMao?.Destruir();
                    foreach (var t in (List<TrechoLinha>)Campo(typeof(Pipa), "largados").GetValue(p)) t.Destruir();
                }
            }
            finally
            {
                copia?.Destruir();
                p?.Destruir();
                UnityEngine.Object.Destroy(raiz);
            }
        }
    }
}



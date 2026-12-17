using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M05 "Cada um no seu canto" (documento "Tutorial e Missões do Otávio"): o Otávio espera no lugar da roda (M02).
    /// Tuca, Mel e o piazinho chegam e param amontoados (um reclama: a linha de um vai pegar na do outro). Aparecem cinco pontos de
    /// largada (A–E) no chão; o jogador escolhe um ponto para cada um e o NPC vai até lá e espera. Conflito (perto demais de outro
    /// ponto ocupado, ou um no corredor de lançamento do outro: o corredor é a faixa a favor do vento, para onde a pipa sobe, ou o
    /// corredor bate num obstáculo): o ponto fica vermelho, o NPC reclama e só a posição em conflito pode ser trocada. Resolvido, ele
    /// confirma. Três pontos distintos e livres: confirmar grava a distribuição (usada na M06) e libera o próximo encontro.
    /// Os cinco pontos ficam de lado em relação ao vento, a partir do ponto da roda: A–B–C a 3,5 m um do outro (B conflita com A e C)
    /// e E logo a favor do vento de D (no corredor dele): as soluções são A, C e D ou A, C e E.
    /// </summary>
    public partial class Jogo
    {
        const float M05_PERTO = 4.5f, M05_CORREDOR = 20f, M05_LARGURA = 2.5f;
        static readonly string[] LetrasM05 = { "A", "B", "C", "D", "E" };

        IEnumerator MissaoPosicoes()
        {
            var r = RV;
            var roda = r.temPontoRoda ? r.pontoRoda : NoNavMesh(RodaVila.CENTRO_M02, 8f);
            AreaRoda(roda, 70f);
            var w = DirVento(); var lado = Vector3.Cross(Vector3.up, w).normalized;
            // os cinco pontos de largada
            var pontos = new Vector3[5];
            float[] desloc = { 7f, 10.5f, 14f, -7f, -7f };
            for (int i = 0; i < 5; i++) pontos[i] = NoNavMesh(roda + lado * desloc[i] + (i == 4 ? w * 6f : Vector3.zero), 2.5f);
            var bloqueado = new bool[5];
            for (int i = 0; i < 5; i++) bloqueado[i] = Folga(pontos[i], w) < 12f;
            if (!TemSolucaoM05(pontos, bloqueado, w)) { for (int i = 0; i < 5; i++) bloqueado[i] = false; Debug.LogWarning("[RodaVila] M05: obstáculos tirariam todas as soluções; corredores contra obstáculo ignorados"); }
            var marcas = new Renderer[5];
            for (int i = 0; i < 5; i++) marcas[i] = CriarMarcaLargada(pontos[i], LetrasM05[i]);

            // os três chegam e param amontoados perto do Otávio
            var npcs = new PersonagemMovel[3];
            for (int i = 0; i < 3; i++)
            {
                var de = roda - w * 14f + lado * (i - 1) * 2f;
                npcs[i] = CriarNpcRoda(RodaVila.FichasRoda[i], RodaVila.NomesRoda[i], NoNavMesh(de, 4f));
                if (npcs[i] == null) continue;
                rodaObjetos.Add(npcs[i].gameObject);
                var alvo = NoNavMesh(roda + lado * (3f + i * 1.1f) - w * 1f, 2f);
                npcs[i].Ir(alvo, 2.6f);
            }
            hud.Objetivo("A molecada chegou: espere eles pararem", true);
            float esperaT = 0f;
            while (esperaT < 6f) { esperaT += Time.deltaTime; yield return null; }
            // a reclamação do Tuca é do documento; o Otávio apresenta os pontos (fala inventada em 10/12/2026)
            yield return FalarRoda(F(RodaVila.NomesRoda[0], RodaVila.M05_CONFLITO), F(RodaVila.OTAVIO, RodaVila.M05_PONTOS));

            var ponto = new[] { -1, -1, -1 };
            var conflito = new[] { false, false, false };
            int emConflito = -1;
            while (true)
            {
                AtualizarMarcasM05(marcas, ponto, conflito, bloqueado);
                bool completo = ponto[0] >= 0 && ponto[1] >= 0 && ponto[2] >= 0 && emConflito < 0;
                hud.Objetivo(completo ? "Três pontos livres: confirme as posições" : emConflito >= 0
                    ? $"{RodaVila.NomesRoda[emConflito]} está em conflito: troque só a posição dele"
                    : "Escolha um ponto de largada (A–E) para cada um", true);
                // quem posicionar (com conflito, só o que está em conflito)
                var ops = new List<string>(); var quem = new List<int>();
                for (int i = 0; i < 3; i++)
                {
                    if (emConflito >= 0 && i != emConflito) continue;
                    ops.Add($"{RodaVila.NomesRoda[i]} · {(ponto[i] >= 0 ? "ponto " + LetrasM05[ponto[i]] : "sem lugar")}{(conflito[i] ? " (conflito)" : "")}");
                    quem.Add(i);
                }
                if (completo) { ops.Add("Confirmar posições"); quem.Add(99); }
                int k = -1;
                EscolhaRoda().Perguntar("Cada um no seu canto", completo ? "Tudo certo? Pode confirmar ou trocar alguém." : "Quem você vai posicionar?", ops.ToArray(), x => k = x);
                while (k < 0) yield return null;
                int n = quem[Mathf.Clamp(k, 0, quem.Count - 1)];
                if (n == 99) break;
                // o ponto
                var opsP = new string[5];
                for (int p = 0; p < 5; p++)
                {
                    int dono = System.Array.IndexOf(ponto, p);
                    opsP[p] = $"Ponto {LetrasM05[p]}" + (dono >= 0 && dono != n ? $" (ocupado: {RodaVila.NomesRoda[dono]})" : dono == n ? " (atual)" : "");
                }
                int esc = -1;
                EscolhaRoda().Perguntar(RodaVila.NomesRoda[n], "Em qual ponto ele larga?", opsP, x => esc = x);
                while (esc < 0) yield return null;
                int dono2 = System.Array.IndexOf(ponto, esc);
                if (dono2 >= 0 && dono2 != n) { hud.Toast($"O ponto {LetrasM05[esc]} já é de {RodaVila.NomesRoda[dono2]}.", "neutro", 2.5f); continue; }
                ponto[n] = esc;
                // vai até lá e espera, olhando para o vento
                if (npcs[n] != null)
                {
                    var m = npcs[n]; var pAlvo = pontos[esc];
                    m.Ir(pAlvo, 3f, () => { if (m != null) m.OlharPara(pAlvo + w * 3f); });
                }
                // conflitos de todo mundo depois da troca
                bool tinha = conflito[n];
                for (int i = 0; i < 3; i++) conflito[i] = ponto[i] >= 0 && ConflitoM05(i, ponto, pontos, bloqueado, w);
                if (conflito[n])
                {
                    emConflito = n;
                    if (npcs[n] != null) FalaSoltaNpc(npcs[n].transform, RodaVila.NomesRoda[n], RodaVila.M05_CONFLITO);
                }
                else
                {
                    // um conflito resolvido (o dele, ou o de quem estava perto dele)
                    if (tinha || emConflito == n) { if (npcs[n] != null) FalaSoltaNpc(npcs[n].transform, RodaVila.NomesRoda[n], RodaVila.M05_OK); }
                    emConflito = -1;
                    for (int i = 0; i < 3; i++) if (conflito[i]) { emConflito = i; break; }
                }
            }
            AtualizarMarcasM05(marcas, ponto, conflito, bloqueado);
            r.posicoes = new List<Vector3> { pontos[ponto[0]], pontos[ponto[1]], pontos[ponto[2]] };
            r.objetivo = 1;
            SalvarProgressoRoda(5, false);
            hud.Toast("Cada um no seu canto!", "bom", 3f);
            yield return new WaitForSeconds(1f);
            yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.M05_FIM));   // 10/12/2026: fala inventada
            yield return ConcluirMissaoRoda(5);
        }

        /// <summary>O NPC <paramref name="i"/> conflita: perto demais de outro ocupado, um dentro do corredor do outro, ou corredor bloqueado.</summary>
        static bool ConflitoM05(int i, int[] ponto, Vector3[] pontos, bool[] bloqueado, Vector3 w)
        {
            var a = pontos[ponto[i]];
            if (bloqueado[ponto[i]]) return true;
            for (int j = 0; j < ponto.Length; j++)
            {
                if (j == i || ponto[j] < 0) continue;
                if (!ParLivreM05(a, pontos[ponto[j]], w)) return true;
            }
            return false;
        }

        /// <summary><paramref name="p"/> está no corredor de quem larga de <paramref name="de"/> (faixa a favor do vento, até 20 m).</summary>
        static bool NoCorredor(Vector3 de, Vector3 p, Vector3 w)
        {
            var d = p - de; d.y = 0f;
            float frente = Vector3.Dot(d, w);
            if (frente <= 0.5f || frente > M05_CORREDOR) return false;
            return (d - w * frente).magnitude < M05_LARGURA;
        }

        static bool TemSolucaoM05(Vector3[] pontos, bool[] bloqueado, Vector3 w)
        {
            int n = pontos.Length;
            for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++)
            {
                if (bloqueado[a] || bloqueado[b] || bloqueado[c]) continue;
                if (ParLivreM05(pontos[a], pontos[b], w) && ParLivreM05(pontos[a], pontos[c], w) && ParLivreM05(pontos[b], pontos[c], w)) return true;
            }
            return false;
        }

        static bool ParLivreM05(Vector3 a, Vector3 b, Vector3 w) => Plano(a - b) >= M05_PERTO && !NoCorredor(a, b, w) && !NoCorredor(b, a, w);
        }

        Renderer CriarMarcaLargada(Vector3 p, string letra)
        {
            var anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(anel.GetComponent<Collider>());
            anel.name = "RodaVila_Largada_" + letra;
            anel.transform.position = p + Vector3.up * 0.03f;
            anel.transform.localScale = new Vector3(1.6f, 0.02f, 1.6f);
            var rd = anel.GetComponent<Renderer>();
            rd.sharedMaterial = MateriaisBase.Unlit(new Color(1f, 1f, 1f, 0.45f), true);
            rodaObjetos.Add(anel);
            rotulosRoda.Add(rotulos.Add("lugar", "Ponto " + letra, p, 2.2f));
            return rd;
        }

        /// <summary>Branco = livre, verde = ocupado e sem conflito, vermelho = conflito (ou corredor bloqueado).</summary>
        void AtualizarMarcasM05(Renderer[] marcas, int[] ponto, bool[] conflito, bool[] bloqueado)
        {
            for (int p = 0; p < marcas.Length; p++)
            {
                if (marcas[p] == null) continue;
                int dono = System.Array.IndexOf(ponto, p);
                var cor = dono >= 0 ? (conflito[dono] ? new Color(0.95f, 0.2f, 0.15f, 0.55f) : new Color(0.25f, 0.85f, 0.35f, 0.55f))
                                    : bloqueado[p] ? new Color(0.95f, 0.45f, 0.15f, 0.4f) : new Color(1f, 1f, 1f, 0.45f);
                marcas[p].sharedMaterial.SetColor("_BaseColor", cor);   // material próprio de cada marca (CriarMarcaLargada)
            }
        }

        /// <summary>Fala solta de um NPC da roda (balão, sem segurar o controle).</summary>
        static void FalaSoltaNpc(Transform t, string quem, string texto)
        {
            if (t == null || string.IsNullOrEmpty(texto)) return;
            UI.BalaoCartoon.Mostrar(t, texto, 3.8f, quem);
        }
    }
}

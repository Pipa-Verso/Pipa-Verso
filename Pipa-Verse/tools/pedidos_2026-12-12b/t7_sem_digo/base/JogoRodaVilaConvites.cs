using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M04 "Espalha a notícia" (documento "Tutorial e Missões do Otávio"): o Otávio espera na entrada de um trecho curto
    /// da Vila com uma bike ali do lado. Dois pontos de convite marcados (o campinho e o beco), em qualquer ordem, de bike ou a pé (pode
    /// descer para conversar). Cada convite fica gravado sozinho, na hora:
    ///  • a turma do campinho (Tuca e Mel, empinando) topa na hora;
    ///  • a turma do beco tem o piazinho com medo de a pipa cair: ele fala, o jogador conta que vai ter espaço para todo mundo e ele topa.
    /// Saiu no meio: os convites feitos ficam (save) e a missão continua de onde parou. Os dois convidados: a M04 acaba e as duas
    /// turmas vão para a roda final (M06).
    /// </summary>
    public partial class Jogo
    {
        Bicicleta bikeRoda;

        IEnumerator MissaoConvites()
        {
            var r = RV;
            var c1 = NoNavMesh(RodaVila.CONVITE_1, 6f);
            var c2 = NoNavMesh(RodaVila.CONVITE_2, 6f);
            var inicio = otavio != null ? otavio.transform.position : jogador.Posicao;
            AreaRoda((inicio + c1 + c2) / 3f, 140f);
            PararBikeRoda(inicio);
            // as turmas que ainda não foram convidadas
            if (!r.convite1) CriarTurmaCampinho(c1);
            if (!r.convite2) CriarTurmaBeco(c2);
            int antes = -1;
            while (!(r.convite1 && r.convite2))
            {
                int feitos = (r.convite1 ? 1 : 0) + (r.convite2 ? 1 : 0);
                if (feitos != antes)
                {
                    antes = feitos;
                    hud.Objetivo($"Chame as turmas para a roda ({feitos}/2) · campinho {(r.convite1 ? "✓" : "—")} · beco {(r.convite2 ? "✓" : "—")}", true);
                    hud.Dica(feitos == 0 ? "Pegue a bike e vá até as turmas. Pode descer para conversar." : "");
                }
                // a seta vai para o convite que falta mais perto
                var alvo = !r.convite1 && (r.convite2 || Plano(jogador.Posicao - c1) < Plano(jogador.Posicao - c2)) ? c1 : c2;
                if (Plano(gpsAlvoRoda - alvo) > 0.5f) { gpsAlvoRoda = alvo; gps.MarcarMundo(alvo); }
                yield return new WaitForSeconds(0.2f);
            }
            hud.Dica("");
            hud.Toast("As duas turmas toparam! Elas vão para a roda.", "bom", 3.5f);
            r.objetivo = 2;
            SalvarProgressoRoda(4, false);
            yield return new WaitForSeconds(1.2f);
            yield return ConcluirMissaoRoda(4);
        }
        Vector3 gpsAlvoRoda = new Vector3(9999f, 0f, 9999f);

        /// <summary>A bike da missão, parada do lado do Otávio (uma só; fica no mapa depois, como as outras BMX).</summary>
        void PararBikeRoda(Vector3 perto)
        {
            if (bikeRoda != null) return;
            var modelo = GameObject.Find("BMX_Lilas_campinho") ?? GameObject.Find("BMX_Azul_inicio");
            if (modelo == null) { Debug.LogWarning("[RodaVila] M04: sem BMX no mapa para copiar"); return; }
            var go = Instantiate(modelo, modelo.transform.parent);
            go.name = "BMX_RodaVila";
            bikeRoda = go.GetComponent<Bicicleta>();
            if (bikeRoda == null) { Destroy(go); return; }
            var lado = Vector3.Cross(Vector3.up, DirVento()).normalized;
            var p = NoNavMesh(perto + lado * 2.5f, 3f);
            var para = perto - p; para.y = 0f;
            bikeRoda.Estacionar(p, para.sqrMagnitude > 1e-3f ? Quaternion.LookRotation(para).eulerAngles.y + 90f : 0f);
        }

        /// <summary>Tuca e Mel empinando no campinho: topam na hora.</summary>
        void CriarTurmaCampinho(Vector3 c)
        {
            var w = DirVento(); var lado = Vector3.Cross(Vector3.up, w).normalized;
            var tuca = CriarEmpinadorRoda(RodaVila.FichasRoda[0], RodaVila.NomesRoda[0], c - w * 2f + lado * 3f, new Color(0.95f, 0.78f, 0.1f), true);
            CriarEmpinadorRoda(RodaVila.FichasRoda[1], RodaVila.NomesRoda[1], c - w * 2f - lado * 3f, new Color(0.85f, 0.2f, 0.55f), true);
            var chamar = Interativos.Criar("roda_convite_1", c + Vector3.up, "chamar a turma para a roda", 4.5f, null);
            rodaObjetos.Add(chamar.gameObject);
            chamar.aoInteragir = () =>
            {
                if (dialogo.Ativo || EscolhaUI.AlgumaAtiva || RV.convite1) return;
                chamar.ativo = false;
                StartCoroutine(ConviteCampinho(chamar, tuca));
            };
        }

        IEnumerator ConviteCampinho(Interativo chamar, PersonagemMovel tuca)
        {
            // 10/12/2026: falas inventadas (o documento só diz que essa turma topa na hora)
            yield return FalarRoda(F(RodaVila.NomesRoda[0], RodaVila.M04_TUCA_OI));
            int k = -1;
            EscolhaRoda().Perguntar(RodaVila.NomesRoda[0], "Chamar a turma do campinho para a roda da Vila?", new[] { "Bora pra roda da Vila!", "Agora não" }, x => k = x);
            while (k < 0) yield return null;
            if (k != 0)
            {
                if (tuca != null) FalaSoltaNpc(tuca.transform, RodaVila.NomesRoda[0], RodaVila.M04_TUCA_DEPOIS);
                if (chamar != null) chamar.ativo = true;
                yield break;
            }
            RV.convite1 = true;
            SalvarProgressoRoda(4, false);
            yield return FalarRoda(F(RodaVila.NomesRoda[0], RodaVila.M04_TUCA_TOPA), F(RodaVila.NomesRoda[1], RodaVila.M04_MEL_TOPA));
            hud.Toast("A turma do campinho topou na hora!", "bom", 3f);
            if (chamar != null) Destroy(chamar.gameObject);
        }

        /// <summary>O piazinho e a Lia no beco: ele tem medo de a pipa não subir; ela vai junto.</summary>
        void CriarTurmaBeco(Vector3 c)
        {
            var w = DirVento(); var lado = Vector3.Cross(Vector3.up, w).normalized;
            var piazinho = CriarNpcRoda(RodaVila.FichasRoda[2], RodaVila.NomesRoda[2], NoNavMesh(c + lado * 1.2f, 3f));
            var lia = CriarNpcRoda(RodaVila.FICHA_LIA, RodaVila.LIA, NoNavMesh(c - lado * 1.2f, 3f));
            if (piazinho != null) { rodaObjetos.Add(piazinho.gameObject); piazinho.OlharPara(c - lado * 3f); }
            if (lia != null) { rodaObjetos.Add(lia.gameObject); lia.OlharPara(c + lado * 3f); }
            var chamar = Interativos.Criar("roda_convite_2", c + Vector3.up, "chamar a turma para a roda", 4.5f, null);
            rodaObjetos.Add(chamar.gameObject);
            chamar.aoInteragir = () =>
            {
                if (dialogo.Ativo || EscolhaUI.AlgumaAtiva || RV.convite2) return;
                chamar.ativo = false;
                StartCoroutine(ConviteBeco(chamar, piazinho, lia));
            };
        }

        IEnumerator ConviteBeco(Interativo chamar, PersonagemMovel piazinho, PersonagemMovel lia)
        {
            if (piazinho != null) piazinho.OlharPara(jogador.Posicao);
            if (lia != null) lia.OlharPara(jogador.Posicao);
            // 10/12/2026: a Lia (fala inventada) topa na hora e passa a vez para o piazinho; as falas dele são as do documento
            yield return FalarRoda(F(RodaVila.LIA, RodaVila.M04_LIA_OI), F(RodaVila.NomesRoda[2], RodaVila.M04_PIAZINHO_MEDO));
            int k = -1;
            EscolhaRoda().Perguntar(RodaVila.NomesRoda[2], "O que você fala para ele?", new[] { "Vai ter espaço pra todo mundo, dá pra tentar de boa", "Deixa pra depois" }, x => k = x);
            while (k < 0) yield return null;
            if (k != 0)
            {
                if (piazinho != null) FalaSoltaNpc(piazinho.transform, RodaVila.NomesRoda[2], RodaVila.M04_PIAZINHO_DEPOIS);
                if (chamar != null) chamar.ativo = true;
                yield break;
            }
            yield return FalarRoda(F(RodaVila.NomesRoda[2], RodaVila.M04_PIAZINHO_TOPA), F(RodaVila.LIA, RodaVila.M04_LIA_TOPA));
            RV.convite2 = true;
            SalvarProgressoRoda(4, false);
            hud.Toast("A turma do beco topou!", "bom", 3f);
            if (chamar != null) Destroy(chamar.gameObject);
        }

        /// <summary>NPC da roda empinando (o Rival pilota, sem alvo e sem combate). Fica na cena da missão.</summary>
        PersonagemMovel CriarEmpinadorRoda(string ficha, string nome, Vector3 pos, Color cor, bool jaNoAr)
        {
            var m = CriarNpcRoda(ficha, nome, NoNavMesh(pos, 4f));
            if (m == null) return null;
            rodaObjetos.Add(m.gameObject);
            var kite = PipaNpcRoda(nome, cor);
            rodaPipas.Add(kite);
            var rv = new Rival(m.GetComponent<Personagem>(), kite, vento) { aggression = 0f, assist = 10f, alcance = 20f, altura = 16f, desvio = 0f };
            rv.esperarCeu = !jaNoAr;
            m.gameObject.AddComponent<EmpinarComoJogador>().Configurar(rv, m.transform);
            m.Parar(); m.travaAnim = true;
            m.OlharPara(pos + DirVento() * 3f);
            pilotosRoda.Add(rv);
            return m;
        }
    }
}

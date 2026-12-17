using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04, jogabilidade nova da pipa — PDF "PipaVerse-Analise-e-Prompt-Jogabilidade"): liga a pipa do jogador aos
    /// <see cref="AjustesPipaJogador"/> (inspector), põe a câmera nos olhos ao soltar a pipa (V alterna, como sempre; ao guardar volta
    /// para a de antes), passa os comandos para as mãos e o carretel (<see cref="CarretelNaMao"/>) e carrega a rabiola de fitas.
    /// Regras de corte, perda de linha, equipamentos, recuperação e disputas não mudam: a linha desenhada é a mesma do corte.
    /// </summary>
    public partial class Jogo
    {
        AjustesPipaJogador ajPipa;
        bool fpPeloSoltar, pipaNaMaoAntes, fitasTentadas;

        /// <summary>Uma vez por quadro, antes da câmera.</summary>
        void JogabilidadePipa(float dt)
        {
            if (ajPipa == null)
            {
                ajPipa = GetComponent<AjustesPipaJogador>();
                if (ajPipa == null) ajPipa = gameObject.AddComponent<AjustesPipaJogador>();
            }
            AjustesPipaJogador.Atual = ajPipa;
            if (pipa == null || rig == null) return;
            bool novo = ajPipa.vooNovo;
            pipa.voo = novo ? ajPipa : null;
            if (novo) { pipa.LinhaPx = ajPipa.linhaPx; pipa.AlfaMinLinha = ajPipa.alfaMinLinha; }
            if (!fitasTentadas) { fitasTentadas = true; PrepararFitasRabiola(); }

            // primeira pessoa ao soltar a pipa; ao guardar (ou perder) volta para a terceira — só se fomos nós que pusemos e ninguém mudou
            bool naMao = empinando && pipa.Active;
            if (naMao && !pipaNaMaoAntes && novo && ajPipa.primeiraPessoaAoSoltar && tela == TelaDemo.Jogo && cenaLoja == null && !rig.primeiraPessoa)
            { rig.primeiraPessoa = true; fpPeloSoltar = true; }
            if (!naMao && pipaNaMaoAntes && fpPeloSoltar) { if (rig.primeiraPessoa) rig.primeiraPessoa = false; fpPeloSoltar = false; }
            if (!rig.primeiraPessoa) fpPeloSoltar = false;   // o jogador apertou V no ar: a escolha dele fica
            pipaNaMaoAntes = naMao;

            rig.alturaPipaNaTelaFP = novo ? ajPipa.alturaPipaNaTela : 0f;
            rig.pitchMinPipaFP = novo ? ajPipa.pitchMinimo : -1.4f;
            rig.taxaPrimeiraPessoa = novo ? ajPipa.taxaCamera : 8f;
            rig.recuoOlhoPipa = novo ? ajPipa.recuoOlho : 0.07f;
            rig.afastamentoMaxFP = novo ? ajPipa.afastamentoMax : 0f;   // 29/11 (i01): câmera da 1ª pessoa mais afastada
            rig.margemTelaFP = ajPipa.margemTelaMaos;

            if (carretelJogador != null)
            {
                carretelJogador.pipaJogador = pipa;
                carretelJogador.primeiraPessoaPipa = novo && rig.primeiraPessoa && naMao;
                carretelJogador.fpLado = maoLinhaVista;
                carretelJogador.fpPuxando = controles.baixar || PuxadaLinha > 0.05f;
                carretelJogador.fpSoltando = controles.release && !controles.pull && pipa.state == EstadoPipa.Voando;
            }
            PrimeiraPessoaSemPipa(naMao);
        }

        float arFP;

        /// <summary>
        /// 02/12/2026 (lote 01/12, item 1): primeira pessoa SEM pipa — peso dos braços da corrida (<see cref="CarretelNaMao.pesoMaosCorrida"/>:
        /// 1 correndo, <see cref="AjustesPipaJogador.pesoMaosAndar"/> andando, 0 parado/no ar/nadando/escada/bike/skate/planando/loja) e o
        /// balanço fraco da câmera (inclinação lateral do tronco medida no esqueleto: quadril → pescoço, em volta da frente do corpo).
        /// O corpo virado para a câmera fica no <see cref="PassoFixo"/>.
        /// </summary>
        void PrimeiraPessoaSemPipa(bool naMao)
        {
            var aj = ajPipa;
            bool fp = rig.primeiraPessoa && !naMao && tela == TelaDemo.Jogo && cenaLoja == null && jogador != null;
            bool livre = fp && !jogador.Nadando && !jogador.EscadaCalculada
                         && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo) && !(planador != null && planador.Ativo);
            string clipe = jogador != null && jogador.personagem != null ? jogador.personagem.Animacao : null;
            bool correndo = livre && clipe == "correr";
            bool andando = livre && (clipe == Jogador.ANDAR_NOVO || clipe == "andar");
            if (carretelJogador != null) carretelJogador.pesoMaosCorrida = correndo ? 1f : andando ? aj.pesoMaosAndar : 0f;

            rig.balancoFP = fp && aj.balancoCamera;
            rig.fracaoRolagemFP = aj.fracaoRolagem; rig.rolagemMaxFP = aj.rolagemMax; rig.fovCorridaFP = aj.fovCorrida;
            rig.correndoFP = correndo;
            float rol = 0f;
            var an = avatarJogador != null && avatarJogador.Pronto ? avatarJogador.AnimatorVisivel : null;
            if (rig.balancoFP && livre && an != null && an.isHuman)
            {
                var q = an.GetBoneTransform(HumanBodyBones.Hips); var p = an.GetBoneTransform(HumanBodyBones.Neck);
                var fr = jogador.transform.forward; fr.y = 0f;
                if (q != null && p != null && fr.sqrMagnitude > 1e-4f)
                {
                    var tronco = Vector3.ProjectOnPlane(p.position - q.position, fr.normalized);
                    if (tronco.sqrMagnitude > 1e-4f) rol = Vector3.SignedAngle(Vector3.up, tronco, fr.normalized);
                }
            }
            rig.rolagemCorpoFP = rol;
            // pouso: só depois de 0,2 s no ar (o isGrounded do CharacterController pisca correndo em rampa/degrau)
            if (jogador != null && !jogador.grounded) arFP += Time.deltaTime;
            else { if (fp && arFP > 0.2f) rig.Pousar(aj.pousoCamera); arFP = 0f; }
        }

        /// <summary>
        /// Rabiola de fitas: a malha do <see cref="AjustesPipaJogador"/> (malhaFitas ou prefabFitas) ou de Resources/Pipa/Rabiola_Fitas
        /// (prefab/modelo; ou uma Mesh com esse nome). Sem nenhuma, a rabiola continua com os laços aprovados.
        /// </summary>
        void PrepararFitasRabiola()
        {
            var aj = ajPipa;
            Mesh malha = aj.malhaFitas; Material mat = aj.materialFitas;
            var pf = aj.prefabFitas != null ? aj.prefabFitas : Resources.Load<GameObject>("Pipa/Rabiola_Fitas");
            if (malha == null && pf != null) malha = MalhaDoModelo(pf);
            if (malha == null) malha = Resources.Load<Mesh>("Pipa/Rabiola_Fitas");
            if (mat == null && pf != null)
            {
                var rd = pf.GetComponentInChildren<Renderer>(true);
                if (rd != null) mat = rd.sharedMaterial;
            }
            if (malha == null) return;
            pipa.UsarFitasRabiola(malha, mat, aj);
            Debug.Log($"[T04] rabiola de fitas: malha '{malha.name}' ({malha.vertexCount} vértices), material '{(mat != null ? mat.name : "padrão")}'");
        }

        /// <summary>Junta as malhas do modelo numa só, no referencial da raiz (sem a posição da raiz; com o giro de eixo do FBX).</summary>
        static Mesh MalhaDoModelo(GameObject pf)
        {
            var raiz = pf.transform;
            var lista = new System.Collections.Generic.List<CombineInstance>();
            foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (!mf.sharedMesh.isReadable) { Debug.LogError($"[T04] rabiola de fitas: '{mf.sharedMesh.name}' sem Read/Write no import"); return null; }
                lista.Add(new CombineInstance { mesh = mf.sharedMesh, transform = Matrix4x4.Translate(-raiz.position) * mf.transform.localToWorldMatrix });
            }
            foreach (var sk in pf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (sk.sharedMesh == null) continue;
                if (!sk.sharedMesh.isReadable) { Debug.LogError($"[T04] rabiola de fitas: '{sk.sharedMesh.name}' sem Read/Write no import"); return null; }
                lista.Add(new CombineInstance { mesh = sk.sharedMesh, transform = Matrix4x4.Translate(-raiz.position) * sk.transform.localToWorldMatrix });
            }
            if (lista.Count == 0) return null;
            var m = new Mesh { name = pf.name + "_fitas" };
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.CombineMeshes(lista.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }
    }
}

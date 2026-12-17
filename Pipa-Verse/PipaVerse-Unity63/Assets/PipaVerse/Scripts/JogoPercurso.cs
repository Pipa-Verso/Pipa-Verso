using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Ponte do percurso de teste (<see cref="PercursoTeste"/>, 04/11/2026, plano de otimização) com o jogo: menu, mapa, pausa e
    /// mover o jogador. <c>-mapa-ao-vivo</c> liga a captura antiga do mapa (comparação da etapa 2 na mesma build).
    /// </summary>
    public partial class Jogo
    {
        void IniciarPercursoSePedido()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mapa-ao-vivo") >= 0) UI.FotoAerea.CapturaAoVivo = true;
            if (PercursoTeste.Pedido) PercursoTeste.Comecar(false);
        }

        /// <summary>Teste no editor (tools/ue/c/percurso.cs): começa o percurso já dentro do jogo; <paramref name="curto"/> = só a 1ª perna.</summary>
        public void ComecarPercurso(bool curto) => PercursoTeste.Comecar(curto);

        internal bool PercursoNoMenu => menu != null && menu.Aberto && tela == TelaDemo.Menu && (avatarJogador == null || avatarJogador.Pronto);
        internal bool PercursoNoJogo => tela == TelaDemo.Jogo && menu != null && !menu.Aberto;
        internal Vector3 PercursoPosicao => jogador.Posicao;
        internal void PercursoContinuar() => menu.aoContinuar?.Invoke();
        internal void PercursoMapa() => AlternarMapa();

        internal void PercursoPausa(bool abrir)
        {
            if (abrir) { menu.Mostrar(true, true); tela = TelaDemo.Pausa; }
            else menu.aoVoltar?.Invoke();
        }

        /// <summary>Põe o jogador em <paramref name="p"/> (no chão) virado para <paramref name="dir"/>, com a câmera atrás.</summary>
        internal void PercursoMover(Vector3 p, Vector3 dir)
        {
            float y = Mathf.Max(p.y, AlturaChao(p.x, p.z));
            jogador.Teleportar(new Vector3(p.x, y + 0.05f, p.z));
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) { jogador.Virar(Tri.YawDe(dir)); rig.yaw = Mathf.Atan2(dir.x, -dir.z); }   // CameraRig.Frente = (sen yaw, 0, −cos yaw)
        }

        /// <summary>
        /// Conferência por fotos (<c>-conferir</c>, 05/11/2026, agente W): põe o jogador em <paramref name="pe"/> (y NaN = no chão)
        /// sem mexer na câmera. Devolve onde ele ficou.
        /// </summary>
        internal Vector3 ConferirPor(Vector3 pe)
        {
            float y = float.IsNaN(pe.y) ? AlturaChao(pe.x, pe.z) : pe.y;
            saltoSemTela = true;   // 07/12/2026 (teleporte2): foto de conferência não leva a tela escura do salto
            try { jogador.Teleportar(new Vector3(pe.x, y + 0.05f, pe.z)); } finally { saltoSemTela = false; }
            return jogador.Posicao;
        }

        /// <summary>
        /// Aponta a câmera do jogo (a mesma de sempre, sem câmera extra) para <paramref name="olha"/>; chamar todo quadro enquanto
        /// espera a foto (a assistência da câmera puxaria de volta). <paramref name="rosto"/> = câmera de frente para o jogador, a
        /// <paramref name="dist"/> m, para ver a roupa; senão 1ª pessoa com o corpo escondido, como o -revisao (JogoDemo.Foto).
        /// </summary>
        internal void ConferirOlhar(Vector3 olha, bool rosto, float dist)
        {
            var pe = jogador.Posicao;
            if (rosto)
            {
                // 10/11/2026 (agente QQ): antes o jogador era virado para a câmera, mas a câmera sobre o ombro voltava para as costas e
                // mirava 10 m à frente (avatar de costas, embaixo da tela). Agora é a câmera que vai para a FRENTE do jogador
                // (CameraRig.retrato), na altura do rosto (até 1,4 m de distância) ou do meio do corpo (mais longe), centralizado.
                rig.primeiraPessoa = false;
                EsconderCorpo(false);
                float dr = dist > 0.1f ? dist : 2.3f;
                Bounds b = new Bounds(pe + Vector3.up * 0.8f, new Vector3(0.5f, 1.6f, 0.5f)); bool tem = false;
                foreach (var r in jogador.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r is LineRenderer || r is ParticleSystemRenderer) continue;
                    if (tem) b.Encapsulate(r.bounds); else { b = r.bounds; tem = true; }
                }
                float topo = Mathf.Min(b.max.y, pe.y + 2.1f), altura = Mathf.Max(0.8f, topo - pe.y);
                var alvo = dr < 1.4f ? new Vector3(pe.x, topo - altura * 0.075f, pe.z)               // rosto
                         : dr < 2.2f ? new Vector3(pe.x, pe.y + altura * 0.72f, pe.z)                 // meio corpo (peito)
                                    : new Vector3(pe.x, pe.y + altura * 0.52f, pe.z);                // corpo inteiro
                rig.retrato = (alvo, jogador.transform.forward, dr);
                if (hud != null) hud.EsconderInicio = true;
                return;
            }
            rig.retrato = null;
            float dx = olha.x - pe.x, dz = olha.z - pe.z;
            if (dx * dx + dz * dz < 0.05f) dz = -1f;
            rig.yaw = Mathf.Atan2(dx, -dz);
            float d = Mathf.Max(0.5f, new Vector2(dx, dz).magnitude);
            rig.pitch = Mathf.Clamp(Mathf.Atan2(olha.y - (pe.y + 1.55f), d), -0.6f, 0.55f);
            if (dist > 0.1f) { rig.primeiraPessoa = false; rig.distancia = dist; EsconderCorpo(false); }
            else { rig.primeiraPessoa = true; EsconderCorpo(true); }
            if (hud != null) hud.EsconderInicio = true;
        }

        /// <summary>Fim da conferência: corpo visível e câmera normal.</summary>
        internal void ConferirFim() { EsconderCorpo(false); rig.primeiraPessoa = false; rig.retrato = null; }

        /// <summary>Caminho pelas ruas (NavMesh) de <paramref name="de"/> ao ponto x,z; onde o NavMesh se parte, o resto em linha reta.</summary>
        internal List<Vector3> PercursoCaminho(Vector3 de, Vector2 xz, out string tipo)
        {
            var para = new Vector3(xz.x, AlturaChao(xz.x, xz.y), xz.y);
            var pontos = new List<Vector3> { de };
            var cam = new NavMeshPath();
            if (NavMesh.SamplePosition(de, out var a, 30f, NavMesh.AllAreas) && NavMesh.SamplePosition(para, out var b, 60f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, cam) && cam.status != NavMeshPathStatus.PathInvalid && cam.corners.Length > 1)
            {
                pontos.AddRange(cam.corners);
                if (cam.status == NavMeshPathStatus.PathPartial) pontos.Add(para);
                tipo = cam.status == NavMeshPathStatus.PathComplete ? "ruas" : "ruas + reta";
            }
            else { pontos.Add(para); tipo = "reta"; }
            return pontos;
        }
    }
}

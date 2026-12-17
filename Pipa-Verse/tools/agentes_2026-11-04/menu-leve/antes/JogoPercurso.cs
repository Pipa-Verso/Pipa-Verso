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

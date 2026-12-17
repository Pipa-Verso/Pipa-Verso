# Sinal da inclinação da pipa na curva, pela fórmula do código (Pipa.cs CalcularBico + PipaJogabilidade.InclinarVisual),
# com as mesmas contas numéricas do Unity (Vector3.Cross, Quaternion.AngleAxis/LookRotation e q*v são as fórmulas padrão).
import numpy as np
def cross(a,b): return np.cross(a,b)
def norm(v): return v/np.linalg.norm(v)
def angleaxis(deg,ax):
    ax=norm(ax); h=np.radians(deg)/2; return np.array([*(ax*np.sin(h)), np.cos(h)])
def rot(q,v):
    u=q[:3]; s=q[3]; return 2*np.dot(u,v)*u+(s*s-np.dot(u,u))*v+2*s*cross(u,v)
for elev in (10,45,75):
    e=np.radians(elev)
    # Unity: jogador na origem olhando +Z (frente), Y para cima; direita do jogador (vista de trás) = Cross(up, frente) = +X
    direita=cross(np.array([0,1.,0]),np.array([0,0,1.]))
    d=np.array([0,np.sin(e),np.cos(e)])                       # mão -> pipa
    upPerp=norm(np.array([0,1.,0])-d*d[1])
    side=norm(cross(upPerp,d))                                # Tri.Cruz(d, upPerp) = Vector3.Cross(upPerp, d)
    for heading in (0.0,0.4):
        nose=upPerp*np.cos(heading)+side*np.sin(heading)
        # curva para a DIREITA = heading crescendo (o bico vai para +side); giro > 0
        giro=+1.5; incl=np.clip(giro*14,-38,38)              # inclinacaoPorGiro 14, inclinacaoMax 38
        q=angleaxis(incl,nose)
        n_antes=d.copy()                                      # normal da vela do lado do vento (força) = -back = +d
        n_depois=rot(q,n_antes)
        borda_dir=cross(nose, -d)                             # x local da pipa = Cross(nose, back) (LookRotation)
        print(f"elev {elev:2d} heading {heading:.1f}: side·direita={np.dot(side,direita):+.2f} (+ = bico vai à direita) | "
              f"força da vela·direita antes {np.dot(n_antes,direita):+.3f} depois {np.dot(n_depois,direita):+.3f} "
              f"-> {'inclina para a DIREITA' if np.dot(n_depois-n_antes,direita)>0 else 'inclina para a ESQUERDA'}")

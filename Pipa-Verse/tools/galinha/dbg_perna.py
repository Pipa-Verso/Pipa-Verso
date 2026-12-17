import bpy, math
from mathutils import Vector
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene; arm.animation_data.action = bpy.data.actions["andar"]
T = 18; Q = []
for f in range(T):
    sc.frame_set(f); bpy.context.view_layer.update()
    pbs = arm.pose.bones
    Q.append({n: pbs[n].matrix.to_quaternion() for n in ("coxa.D","perna.D","canela.D","dedos.D")})
    q = pbs["coxa.D"].head; j = pbs["perna.D"].head; h = pbs["canela.D"].head; b = pbs["dedos.D"].head
    ang_can = math.degrees(math.atan2((h - b).y, (h - b).z)); ang_cox = math.degrees(math.atan2((j - q).y, (j - q).z))
    print(f"q{f:2d} bola y{b.y:+.3f} z{b.z:.3f} | jarrete y{h.y:+.3f} z{h.z:.3f} | joelho y{j.y:+.3f} z{j.z:.3f} | quad-jar {(q-h).length:.4f} | canela {ang_can:+6.1f}° coxa {ang_cox:+6.1f}°")
for n in Q[0]:
    s = []
    for f in range(T):
        a, b_, c = Q[(f-1)%T][n], Q[f][n], Q[(f+1)%T][n]; d = ((a.inverted()@b_).inverted() @ (b_.inverted()@c)).angle; s.append(round(math.degrees(min(d, 2*math.pi-d)), 1))
    print(n, s)

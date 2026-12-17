# segura teclas no jogo: python tecla.py "w+shift" 3   |  mouse: python tecla.py mouse dx dy
import ctypes, sys, time
u = ctypes.windll.user32
VK = {'w':0x57,'a':0x41,'s':0x53,'d':0x44,'e':0x45,'f':0x46,'q':0x51,'r':0x52,'shift':0x10,'space':0x20,'esc':0x1B,'tab':0x09,'enter':0x0D,'c':0x43,'v':0x56,'z':0x5A,'m':0x4D,'1':0x31,'2':0x32}
SC = {k: u.MapVirtualKeyW(v, 0) for k, v in VK.items()}
def dn(k): u.keybd_event(VK[k], SC[k], 0, 0)
def up(k): u.keybd_event(VK[k], SC[k], 2, 0)
if sys.argv[1] == 'mouse':
    dx, dy, n = int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]) if len(sys.argv) > 4 else 20
    for _ in range(n): u.mouse_event(1, dx // n, dy // n, 0, 0); time.sleep(0.02)
elif sys.argv[1] in ('clique', 'cliqued'):
    a, b = (2, 4) if sys.argv[1] == 'clique' else (8, 16)
    u.mouse_event(a, 0, 0, 0, 0); time.sleep(float(sys.argv[2]) if len(sys.argv) > 2 else 0.1); u.mouse_event(b, 0, 0, 0, 0)
else:
    ks = sys.argv[1].split('+'); t = float(sys.argv[2]) if len(sys.argv) > 2 else 0.1
    for k in ks: dn(k)
    time.sleep(t)
    for k in reversed(ks): up(k)

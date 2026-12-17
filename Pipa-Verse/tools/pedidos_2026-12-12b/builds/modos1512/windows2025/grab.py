import ctypes as c, time,sys
from ctypes import wintypes as w
u=c.windll.user32
u.SetProcessDPIAware()
h=int(sys.argv[1]);pid=w.DWORD()
u.GetWindowThreadProcessId(h,c.byref(pid))
assert pid.value==int(sys.argv[2])
print(u.GetForegroundWindow(),h);u.ShowWindow(h,9);a=u.GetWindowThreadProcessId(u.GetForegroundWindow(),None);b=c.windll.kernel32.GetCurrentThreadId();u.AttachThreadInput(b,a,True);u.BringWindowToTop(h);u.SetForegroundWindow(h);u.AttachThreadInput(b,a,False);time.sleep(.3);r=w.RECT();u.GetClientRect(h,c.byref(r))
p=w.POINT(round(r.right*int(sys.argv[3])/760),round(r.bottom*int(sys.argv[4])/428))
u.ClientToScreen(h,c.byref(p))
u.WindowFromPoint.argtypes=[w.POINT]
print(u.GetForegroundWindow(),u.WindowFromPoint(p),p.x,p.y);assert u.GetForegroundWindow()==h and u.WindowFromPoint(p)==h
from PIL import ImageGrab
assert u.GetForegroundWindow()==h
p=w.POINT(0,0);u.ClientToScreen(h,c.byref(p))
assert all(u.WindowFromPoint(w.POINT(p.x+x,p.y+y))==h for x in range(1,r.right,40) for y in range(1,r.bottom,40))
im=ImageGrab.grab(bbox=(p.x,p.y,p.x+r.right,p.y+r.bottom))
assert u.GetForegroundWindow()==h
im.thumbnail((620,350));im.save(sys.argv[5])

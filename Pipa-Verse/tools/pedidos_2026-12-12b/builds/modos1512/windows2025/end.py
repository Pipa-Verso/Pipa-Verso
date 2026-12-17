from PIL import ImageGrab
assert u.GetForegroundWindow()==h
p=w.POINT(0,0);u.ClientToScreen(h,c.byref(p))
assert all(u.WindowFromPoint(w.POINT(p.x+x,p.y+y))==h for x in range(1,r.right,40) for y in range(1,r.bottom,40))
im=ImageGrab.grab(bbox=(p.x,p.y,p.x+r.right,p.y+r.bottom))
assert u.GetForegroundWindow()==h
im.thumbnail((620,350));im.save(sys.argv[5])

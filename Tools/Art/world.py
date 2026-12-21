"""The stepped, dusk-lit valley behind the stone causeway."""
from random import Random
from math import sin
from pixels import Canvas, mix

def pine(a, r, x, y, height, dark, edge):
    w = max(2, height//5)
    a.rect(dark, x-1, y-height+3, 2, height)
    for i in range(6):
        j = y-height+height*i//8
        b = 1+w*(i+1)//6
        d = max(3, height//3)
        a.poly(dark, x,j, x-b//2,j+d//2, x-b,j+d, x,j+d-2,
               x+b,j+d, x+b//2,j+d//2)
        side = 1 if x < 150 else -1
        a.line(edge, x+side*b//2,j+d//2, x+side*b,j+d)
        for _ in range(3):
            a.dot(edge, x+r.randint(-b,b),j+d+r.randint(-1,1))

def cloud(a, r, x, y, w, tint, rim):
    for _ in range(7):
        radius = r.randint(3, max(3, w//5))
        u = r.randint(x, x+w)
        h = max(2, int(radius*r.uniform(.25, .8)))
        a.oval(tint, u, y-h, radius, h)
    a.rect(tint, x, y-3, w, 4)
    a.rect(rim, x+w//6, y, 2*w//3, 1)
    a.rect(rim, x+w*2//3, y+2, w//3, 1)

def ridge(a, r, points, shade, light, edge):
    for (x, y), (xx, yy) in zip(points, points[1:]):
        a.poly(shade, x,y, xx,yy, xx,400, x,400)
        direction = 1 if x < 150 else -1
        for u in range(x, xx):
            h = round(y+(yy-y)*(u-x)/(xx-x)) + r.randint(-1, 1)
            a.rect(shade, u, h, 1, 5)
            if (yy-y)*direction > 0:
                n = int(5 + 3*sin(u*.34) + r.randrange(3))
                a.line(light, u,h, u-3*direction,h+n)
                if r.randrange(6) != 0:
                    a.dot(edge, u, h)

def ruin(a, r, x, y, tall, dark, light):
    for k in (0, 8):
        h = tall if k == 0 else tall - 4
        a.rect(dark, x+k, y-h, 5, h)
        a.rect(light, x+k+4, y-h, 1, h)
        a.rect(dark, x+k-1, y-h-1, 7, 3)
        a.rect(light, x+k-1, y-h-1, 7, 1)
        a.rect('ffe7a1', x+k+2, y-h+4, 1, 3)
        a.rect(dark, x+k+2, y-h-4, 1, 3)
    a.rect(dark, x+3, y-tall+5, 7, 4)
    a.rect(light, x+4, y-tall+5, 5, 1)
    for i in range(15):
        a.dot(light, x+r.randrange(13), y-r.randrange(1, 6))

def leaves(a, r, x, y, w, h, palette):
    dark, mid, hi, shine = palette
    for _ in range(10):
        xx = x+r.randint(-w,w)
        yy = y+r.randint(-h,h)
        side = 1 if x < 135 else -1
        radius = r.randrange(4, 10)
        a.oval(dark, xx, yy, radius+2, radius)
        a.oval(mid, xx+side*3, yy-2, radius, radius-2)
        for j in range(8):
            u = xx+side*r.randrange(1, radius+5)
            v = yy+r.randrange(-radius, radius)
            a.line(shine if j == 1 else hi, u,v, u+side*2,v-1)
            if j % 2 == 0:
                a.dot(hi, u+side*4, v-2)

def tree(a, r, right):
    def shape(c, *pts):
        a.poly(c, *[(269-u if right else u, v) for u, v in zip(pts[::2], pts[1::2])])
    d, e, shine = '111731', '222042', '422957'
    offset = 12 if right else 0
    shape(d, 0,0, 25,0, 26,105, 22,148, 28,177, 22,210, 11,239, 18,269,
          12,296, 28,342, 32,356, 65,376, 0,385)
    shape(e, 0,130, 15,174, 17,205, 4,239, 9,271, 3,294, 13,330, 3,320, 0,317)
    shape(e, 20,301, 29,318, 46,330, 30,326, 22,322, 30,346)
    shape(d, 8,287, 30,294, 45,285, 31,301, 10,303)
    shape(d, 5,260, 22,223+offset, 43,218+offset, 67,187+offset, 57,215+offset,
          41,230+offset, 25,233+offset, 10,263)
    shape(e, 16,243, 25,226+offset, 40,223+offset, 23,230+offset)
    shape(shine, 11,298, 25,341, 21,341, 12,316)
    shape(shine, 10,262, 20,244, 15,260, 17,278)
    shape(d, 33,226+offset, 72,219+offset, 95,190+offset, 78,220+offset, 47,227+offset)
    pal = ('111731','182441','233b53','497073')
    for u, y, w, h in [(20,100,31,62),(20,182,26,39),(48,202,17,16),(79,191,17,15),
                       (9,272,12,9),(35,288,7,4),(21,323,14,9)]:
        x = 269-u if right else u
        leaves(a,r,x,y+offset,w,h,pal)
    for i in range(7):
        u = r.randint(24,70)
        x = 269-u if right else u
        y = r.randint(215,225)+offset
        length = r.randint(10,36)
        for j in range(length):
            a.dot('1f2947', x, y+j)
            if j % 4 == 0:
                a.rect('2f4761', x + (1 if j%8 else -2), y+j, 2, 2)
    x = 231 if right else 39
    y = (261 if right else 247)
    a.rect('241e3e', x, 222+offset, 1, y-222-offset)
    a.oval('432740', x, y, 4, 7)
    a.rect('ffc564', x-3, y-4, 7, 8)
    a.rect('fff8b3', x-1, y-3, 3, 6)
    a.rect('31233d', x-5, y-5, 11, 2)
    a.rect('ab6250', x-3, y+4, 7, 1)
    a.rect('ff9c50', x, y+6, 1, 5)
    a.glow('ffab49', x, y, 22, .55)

def valley():
    a, r = Canvas(270, 410), Random(502)
    a.gradient([(0,'081022'),(143,'142046'),(193,'323463'),(240,'825080'),
                (268,'e2788b'),(293,'ffb479'),(311,'ffe3a3'),(410,'343056')])
    for _ in range(270):
        x, y = r.randrange(270), r.randrange(265)
        if r.randrange(14) == 0:
            a.star('ffdeab', x,y,r.choice([1,2]))
        else:
            a.dot(r.choice(['f9bd9b', 'b993be', '8278a8']), x,y)
    for i in range(19):
        y = r.randrange(170, 266)
        cloud(a, r, r.randint(-40, 220), y, r.randrange(14,65),
              mix('3a366a','ac557a',(y-170)/105), mix('885985','ef927b',(y-170)/105))
    # A sun with a shaded crescent and breaks of warm cloud.
    a.glow('ffb57d', 155,253,95,.72)
    a.glow('ffd485', 155,253,54,.9)
    a.oval('ffe09c',155,253,26,26)
    a.oval('fff2bc',155,253,24,24)
    a.oval('fff8ce',156,250,20,20)
    for _ in range(20):
        a.rect('ffedb2',r.randint(141,163),r.randint(240,266),r.randrange(1,6),1)
    cloud(a, r, 73,266,61,'cc7284','ffac82')
    cloud(a, r, 174,257,56,'dd7884','ffc98c')
    for _ in range(32):
        a.rect(r.choice(['ffba84','ffda9d','de7887']),r.randrange(195),r.randrange(265,298),r.randrange(5,50),1)
    ridge(a,r,[(0,282),(35,259),(82,285),(111,266),(144,297),(174,279),
               (196,284),(222,261),(269,290)],'ad5f83','e58588','ffc08e')
    ridge(a,r,[(0,286),(62,264),(110,302),(153,318),(185,302),
               (209,277),(232,286),(269,271)],'674779','9f547e','e88083')
    for i in range(110):
        x = r.randrange(270)
        y = int(330-abs(x-150)*.27)
        pine(a,r,x,y,r.randint(6,23),'4b416e','7c517d')
    a.poly('393960',0,286,50,296,84,294,97,307,107,308,107,342,158,356,184,310,
           203,305,214,290,262,285,269,287,269,410,0,410)
    ruin(a,r,71,301,27,'44375e','aa6980')
    ruin(a,r,191,311,16,'3a355c','825276')
    a.poly('514679', 86,308,103,306,116,313,161,320,184,315,198,305,211,340,64,350)
    for i in range(10):
        x=92+i*12
        y=int(321-abs(151-x)*.21)
        a.rect('53426f',x, y, 3, 23)
        a.rect('ae6688',x, y, 12, 1)
        a.rect('654875',x, y+1, 13, 3)
    for x, y, w in [(106,313,9),(166,316,6),(89,309,3),(159,319,2)]:
        for j in range(w):
            a.rect(r.choice(['7577ae','6482ad','6c6198','8788b6']),x+j,y,1,57)
            a.rect('eca0a6',x+j,y,1,r.randrange(2,6))
            a.rect('a39ec6',x+j,y+r.randrange(30),1,r.randint(4,12))
    tree(a, r, False)
    tree(a, r, True)
    for _ in range(65):
        x,y=r.randrange(270),r.randrange(218,368)
        if ((x-155)**2+(y-253)**2 < 900): continue
        a.dot('fff3a0',x,y)
        if r.randrange(4)==0:
            a.glow('ffbc50',x,y,7,.6)
            a.star('ffe494',x,y,1)
    return a

def crossing():
    # The foreground tracks the actors' feet independently from the distant sun.
    a, r = Canvas(270, 410), Random(107)
    for i in range(155):
        x = r.randrange(270)
        y = int(377-abs(142-x)*.14)
        pine(a,r,x,y,r.randint(7,24),'222e53','3d4869')
    for x in [5,23,39,53,66,221,242,254,264]:
        pine(a,r,x,368,r.randint(37,58),'17283f','28455a')
    for x in range(-8,300,12):
        leaves(a,r,x,368,r.randint(5,10),r.randint(1,6),('14263b','183548','225051','448677'))
    for x in [12, 73, 187, 258]:
        a.rect('172032',x-5,354,11,21)
        a.rect('38405d',x-3,354,6,15)
        a.rect('1a213b',x-6,352,13,4)
        a.rect('707380',x-5,352,10,1)
        a.rect('f8aa52',x-1,358,2,5)
        a.glow('ee994c', x,360,11,.36)
    # Slate bridge with moss and a gilded inlay.
    a.rect('12192d',0,370,270,40)
    for row in range(3):
        x=-r.randrange(15)
        while x < 270:
            width=r.randrange(12,29)
            y=370+row*8
            base=r.choice(['495068','464767','3c435b']) if row==0 else r.choice(['2d314e','292e4f','232a49'])
            a.rect(base,x,y,width-1,7)
            a.rect(mix(base,'f3a275',.52 if row==0 else .13),x,y,width-1,1)
            a.rect(mix(base,'171933',.6),x+1,y+5,width-2,2)
            for _ in range(3):
                a.rect('333652', x+r.randrange(width-4), y+r.randrange(1,6), r.randint(1,5), 1)
            x+=width
    a.rect('6a514c',0,378,270,1)
    a.rect('23223e',0,380,270,2)
    for i in range(105):
        x=r.randrange(270)
        w=r.randrange(1,7)
        a.rect('346052',x,369,w,2)
        a.rect('79a858',x,368,w,1)
        if r.randrange(3)==0:
            a.line('579559',x,369,x-2,365)
            a.dot('ffb955',x-2,364)
    for x in [1,13,245,261]:
        leaves(a,r,x,379,10,4,('0f192a','14273a','1d474b','32665c'))
    layer = Canvas(270, 88)
    layer.paste(a, 0, -299)
    return layer

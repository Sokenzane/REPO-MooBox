import math,random
from PIL import Image,ImageDraw,ImageFont,ImageFilter
W,H=2048,1024
def blob(d,cx,cy,rx,ry,seed,fill):
    r=random.Random(seed); ph=[r.uniform(0,6.28) for _ in range(4)]
    pts=[]
    for i in range(160):
        a=i/160*6.2832
        k=1+.20*math.sin(2*a+ph[0])+.13*math.sin(3*a+ph[1])+.06*math.sin(5*a+ph[2])
        pts.append((cx+rx*k*math.cos(a),cy+ry*k*math.sin(a)))
    for ox in(-W,0,W): d.polygon([(x+ox,y) for x,y in pts],fill=fill)
def grime(im,seed):
    r=random.Random(seed); g=Image.new('L',(W//8,H//8),0); d=ImageDraw.Draw(g)
    for _ in range(60):
        x=r.uniform(0,W/8); y=r.choice([r.uniform(0,10),r.uniform(H/8-22,H/8)]); s=r.uniform(3,14)
        d.ellipse([x-s,y-s*.5,x+s,y+s*.5],fill=r.randint(25,80))
    g=g.filter(ImageFilter.GaussianBlur(5)).resize((W,H))
    im=Image.composite(Image.new('RGB',(W,H),(70,52,36)),im,g)
    d=ImageDraw.Draw(im)
    for _ in range(38):   # scratches
        x,y=r.uniform(0,W),r.uniform(0,H);a=r.uniform(-.6,.6);l=r.uniform(20,90)
        d.line([x,y,x+l*math.cos(a),y+l*math.sin(a)],fill=(150,146,140),width=r.choice([2,2,3]))
    return im
CREAM=(238,228,206);BLK=(26,23,24)
# cow hide
im=Image.new('RGB',(W,H),CREAM);d=ImageDraw.Draw(im)
for i,(x,y,a,b) in enumerate([(1240,250,190,210),(560,700,150,170),(250,260,170,150),(1640,640,190,220),(1950,190,120,110),(880,60,110,70),(1290,930,130,80),(60,820,150,120)]):
    blob(d,x,y,a,b,i+3,BLK)
grime(im,1).save('hide.png')
# classic label
S=2;im=Image.new('RGB',(W,H),(104,176,205));d=ImageDraw.Draw(im)
for i in range(24):  # sun rays from behind the cow
    if i%2==0:
        a0=i/24*6.2832;a1=(i+1)/24*6.2832
        d.polygon([(1024,560),(1024+1600*math.cos(a0),560+1600*math.sin(a0)),(1024+1600*math.cos(a1),560+1600*math.sin(a1))],fill=(134,197,216))
d.polygon([(0,H)]+[(x,770+34*math.sin(x/W*6.2832*3)) for x in range(0,W+1,16)]+[(W,H)],fill=(92,140,58))
d.polygon([(0,H)]+[(x,870+22*math.sin(x/W*6.2832*4+1)) for x in range(0,W+1,16)]+[(W,H)],fill=(66,110,46))
def cow(cx,cy,s):
    e=lambda x,y,rx,ry,f,o=BLK:(d.ellipse([cx+(x-rx)*s-7,cy+(y-ry)*s-7,cx+(x+rx)*s+7,cy+(y+ry)*s+7],fill=o),d.ellipse([cx+(x-rx)*s,cy+(y-ry)*s,cx+(x+rx)*s,cy+(y+ry)*s],fill=f))
    for x in(-62,-34,38,66): d.rounded_rectangle([cx+(x-11)*s-6,cy+30*s,cx+(x+11)*s+6,cy+108*s],14,fill=BLK); d.rounded_rectangle([cx+(x-11)*s,cy+30*s,cx+(x+11)*s,cy+94*s],10,fill=CREAM)
    d.line([cx+88*s,cy-20*s,cx+118*s,cy+30*s],fill=BLK,width=12); e(119,36,9,13,BLK)
    e(48,56,22,15,(238,150,152))
    e(0,0,95,54,CREAM); 
    for x,y,rx,ry in((20,-18,30,22),(-34,22,24,17),(66,14,17,20)): blob(d,cx+x*s,cy+y*s,rx*s,ry*s,int(x)+99,BLK)
    e(-128,-58,24,10,CREAM);e(-56,-62,24,10,BLK)
    for x in(-108,-76): d.polygon([(cx+(x-8)*s,cy-86*s),(cx+(x+8)*s,cy-86*s),(cx+(x+(-10 if x<-90 else 10))*s,cy-114*s)],fill=(226,190,120),outline=BLK)
    e(-92,-50,36,42,CREAM); e(-94,-20,40,25,(240,160,160))
    e(-108,-22,6,8,BLK);e(-80,-22,6,8,BLK)
    for x in(-106,-78): e(x,-62,10,12,(255,255,255)); d.ellipse([cx+(x-1)*s,cy-66*s,cx+(x+7)*s,cy-56*s],fill=BLK)
cow(1050,650,2.0)
f=ImageFont.truetype('lg.ttf',250)
for cx in(1024,0,2048):
    d.text((cx,190),"MOO!",font=f,anchor='mm',fill=(250,238,206),stroke_width=16,stroke_fill=(176,32,28))
grime(im,2).save('label.png')
# back text on label not visible in renders

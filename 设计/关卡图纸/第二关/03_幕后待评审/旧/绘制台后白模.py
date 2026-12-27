from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import math,html
out=Path(r'C:\Users\LCY\Desktop\game\game\关卡\第二关\03_幕后待评审')
W,H=1800,1200
im=Image.new('RGB',(W,H),'#edf0f2'); d=ImageDraw.Draw(im); svg=[]
fontpath=r'C:\Windows\Fonts\msyh.ttc'
def text(x,y,s,size=22,c='#243442'):
 d.text((x,y),s,font=ImageFont.truetype(fontpath,size),fill=c)
 svg.append(f'<text x="{x}" y="{y+size}" font-family="Microsoft YaHei" font-size="{size}" fill="{c}">{html.escape(s)}</text>')
def poly(p,c,stroke='#596773',width=2):
 d.polygon(p,fill=c); d.line(p+[p[0]],fill=stroke,width=width)
 svg.append(f'<polygon points="'+ ' '.join(f'{x},{y}' for x,y in p)+f'" fill="{c}" stroke="{stroke}" stroke-width="{width}"/>')
def line(p,c='#596773',w=3):
 d.line(p,fill=c,width=w)
 svg.append('<polyline points="'+' '.join(f'{x},{y}' for x,y in p)+f'" fill="none" stroke="{c}" stroke-width="{w}" stroke-linejoin="round"/>')
def P(x,y,z=0):return (round(1530-x*34-y*19),round(435+x*5.3+y*19-z*32))
def box(x,y,z,a,b,h,c='#f7f8f9'):
 p=lambda X,Y,Z:P(X,Y,Z)
 poly([p(x,y,z),p(x+a,y,z),p(x+a,y,z+h),p(x,y,z+h)],c)
 poly([p(x+a,y,z),p(x+a,y+b,z),p(x+a,y+b,z+h),p(x+a,y,z+h)],'#bbc4cc')
 poly([p(x,y,z+h),p(x+a,y,z+h),p(x+a,y+b,z+h),p(x,y+b,z+h)],'#ffffff')
def flat(x,y,w,h,rot=0,c='#f8fafb',tree=False):
 v=(math.cos(rot),math.sin(rot)); pts=[(-w/2,0),(-w/2,h*.54),(-w*.30,h*.65),(-w*.16,h*.94),(0,h),(w*.19,h*.77),(w*.34,h*.72),(w/2,h*.43),(w/2,0)]
 poly([P(x+t*v[0],y+t*v[1],z) for t,z in pts],c)
 line([P(x,y,.1),P(x,y+1.2,0),P(x,y,h*.48)],'#8b969f',3)
 box(x-.12,y+.65,0,.24,.65,.25,'#aeb9c0')
def arrow(coords,c='#2379d6',w=7):
 pp=[P(*p) for p in coords];line(pp,c,w)
 a,b=pp[-2:];ang=math.atan2(b[1]-a[1],b[0]-a[0]);q=[b,(b[0]-19*math.cos(ang-.48),b[1]-19*math.sin(ang-.48)),(b[0]-19*math.cos(ang+.48),b[1]-19*math.sin(ang+.48))];poly(q,c,c,1)
def tag(x,y,title,sub,target):
 line([(x+10,y+62),target],'#8796a1',2)
 poly([(x,y),(x+260,y),(x+260,y+65),(x,y+65)],'#ffffff','#c9d2d8',1)
 text(x+12,y+7,title,21);text(x+12,y+36,sub,16,'#687784')
text(65,35,'白虎岭  /  台后 3D 白模图',40)
text(67,94,'轴测总览 + 平面路线     ·     讨论稿     ·     2026.12.16',21,'#627686')
text(67,133,'同一场戏的实物背面：薄景片、操杆与支架构成可探索的纵深。',23)
# floor and screen, x increases toward narrative end which appears left from back
poly([P(-1,0,-.3),P(36,0,-.3),P(36,11,-.3),P(-1,11,-.3)],'#c3bbb0')
poly([P(-1,0),P(36,0),P(36,11),P(-1,11)],'#e9dfc9')
poly([P(-1,-.3,0),P(36,-.3,0),P(36,-.3,5.4),P(-1,-.3,5.4)],'#d5e6e5','#779b9c')
for x in range(0,37,6):line([P(x,-.3,0),P(x,-.3,5.4)],'#b7d0cf',1)
text(1010,231,'幕布背面 · 影子观察面',22,'#477c7b')
# props sorted back toward front
flat(1,1,2.4,4.3);flat(4,1,3.2,4.9,1.13,'#ffd18a');flat(7,1,2.2,3.8)
# fixed pivot
line([P(4,1,0),P(4,1,5.2)],'#dd8a24',4)
for x,y,w,h in [(11,1.1,2,4),(13,2.8,1.8,4.5),(15,1.3,2,4),(19,1,1.8,3.3),(25,1,3,5),(28,2.6,3,5.6),(31,1.1,2.5,4.7),(34,1,2.7,4)]:flat(x,y,w,h)
# girl flat layered costume, symbolic
box(8,1.2,.12,1.7,.18,.8);box(8.1,1.65,.12,1.6,.14,.8,'#ffd18a')
line([P(8.8,1.8,.5),P(9.2,4,.3)],'#db8b24',5)
line([P(9,1.8,.2),P(11,1.8,.2)],'#b58e5f',4)
# woman and old man scale props
for x in [20.5,33]:
 box(x,1.1,0,.5,.15,1.4);box(x-.02,1.1,1.4,.55,.15,.45)
 line([P(x+.2,1.3,1),P(x+.4,3.4,.1)],'#84929e',3)
# water flat and optional steps
box(21.8,2,.05,2.2,.16,.7,'#c5dbe2')
box(18,5,0,1.2,1,.45);box(19.2,5,0,1.2,1,.85)
# cross barrier and vine with bounded floor
box(15.9,0,0,.20,5,1.35);box(15.9,5,0,.2,2,2.7);box(15.7,7,0,1,1.4,2.5)
line([P(13,3,5),P(13,3,2.5)],'#df942e',5)
line([P(12,3,5.1),P(17,3,5.1)],'#7d8b97',5)
# beam / structural route reserved
box(26,4,0,.35,.35,1);box(29,4,0,.35,.35,1);box(26,3.7,1,3.5,.85,.2)
for x in [3,10,23,30]:box(x,9,0,2,.8,1,'#c9ced1')
# route start branches
arrow([(2.3,0,.1),(2.3,2.5,.1),(5,3.8,.1)])
arrow([(6,0,.1),(6,2.6,.1),(5,3.8,.1)])
arrow([(5,3.8,.1),(8,4.5,.1),(10.5,4.5,.1),(12,5,.1),(13.5,3.8,.1)])
# dashed indicative swing path
for i in range(0,14,2):
 pts=[]
 for j in [i,i+1]:
  t=j/14;pts.append(P(13.5+3.4*t,3.8,1+2.4*math.sin(math.pi*t)))
 line(pts,'#db8b24',5)
arrow([(17,3.8,.1),(18,4,.1),(20,4,.1),(23,5.5,.1),(26,6.5,.1),(30,5.5,.1),(33.5,4,.1),(34,2,.1)])
# exit backside
box(34,2.2,0,1.2,.22,2.1,'#aad2ca');text(*P(34,2.4,2.6),'出口?',19,'#257c70')
# human scale
for x,y in [(6,4.4),(18,4),(29,6)]:
 a=P(x,y,1.45);d.ellipse((a[0]-5,a[1]-5,a[0]+5,a[1]+5),fill='#435a6b');line([P(x,y,1.25),P(x,y,.45)],'#435a6b',6);line([P(x-.18,y,0),P(x,y,.5),P(x+.18,y,0)],'#435a6b',3)
tag(1430,205,'01 旋山双缝','固定中轴、双缝进入已确认',P(4,1,4))
tag(1270,735,'02 少女 · 空衣观察','分层与签尾为候选，不设饭篮谜题',P(8.7,1.7,.8))
tag(960,800,'03 松林 · 回身荡藤','薄片绕行 / 荡越为待测方案',P(15,3,3))
tag(650,750,'04 老妇 · 溪口','水纹片与踏台仅占位',P(21,2,1))
tag(350,690,'05 雾岭','错层景片与结构梁试摆',P(28,3,2))
tag(45,485,'06 老翁 · 尽头出口','出口藏于景物背面，载体暂拟',P(34,2,2))
text(60,925,'平面关系  /  沿用台前 X；此图从幕后看向幕布，画面左右相反',23)
# inset
line([(100,1000),(1340,1000)],'#6b9998',8)
for x in [180,240,330,510,580,690,850,950,1100,1220]:line([(x,1010),(x+36,1010)],'#88949d',6)
line([(1270,1010),(1240,1060),(1110,1070),(1020,1100),(900,1060),(750,1080),(570,1060),(420,1090),(210,1060),(160,1015)],'#2379d6',6)
poly([(160,1015),(157,1035),(178,1028)],'#2379d6','#2379d6')
for x,s in [(1150,'入口 / 少女'),(890,'松林'),(650,'老妇溪口'),(410,'雾岭'),(100,'老翁 / 出口')]:text(x,1110,s,18)
text(1400,975,'蓝  行走路线',20,'#2379d6');text(1400,1013,'橙  可动 / 候选部件',20,'#c77d20');text(1400,1051,'灰白  景片与结构',20)
text(64,1160,'新增纵深、连接路线及尺寸均为提案；未验证控制器、跳跃、碰撞或真实投影。',20,'#6d7880')
im.save(out/'白虎岭_台后3D白模提案.png')
(out/'白虎岭_台后3D白模提案.svg').write_text('<svg xmlns="http://www.w3.org/2000/svg" width="1800" height="1200" viewBox="0 0 1800 1200"><rect width="1800" height="1200" fill="#edf0f2"/>'+''.join(svg)+'</svg>',encoding='utf-8')
print(out/'白虎岭_台后3D白模提案.png')

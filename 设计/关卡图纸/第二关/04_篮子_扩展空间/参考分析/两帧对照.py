from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
p=Path(__file__).parent
out=Image.new('RGB',(1480,1110),'#f6f5ef')
d=ImageDraw.Draw(out)
def t(x,y,s,n=22):
 d.text((x,y),s,font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',n),fill='#163d44')
t(32,16,'同一地形，两种时刻   /   以墙角和管口作参照',34)
t(32,78,'前帧   3705');t(510,78,'后帧   4668');t(1000,78,'可见变化与判断边界')
for i,(x,y,u,v,a,b) in enumerate([
(950,205,991,301,'右侧短台向右靠近边界','上方红砖仍接墙，短台右端接近贴墙。'),
(402,187,532,239,'左侧短台向左靠近竖墙','两处短台的横向变化方向相反。'),
(155,562,280,612,'底部短台靠近左侧台阶','与台阶的水平空隙明显缩小。'),
(229,299,375,353,'左侧两只绿色单位靠近','两侧短墙之间的可用空隙随之改变。'),
(398,536,526,600,'下方红色单位靠近管口','另一只也在右下管口附近，轨迹待核实。'),
(747,144,835,220,'右上出现清晰的人形角色','前帧此处有雾，无法反推来路。')]):
 Y=120+i*162
 for j,f in enumerate([3705,4668]):
  X=32+478*j
  out.paste(Image.open(p/f'videoframe_{f}.png').crop((x,y,x+230,y+76)).resize((460,152)),(X,Y))
  q=X+2*(u-x)
  for k in range(0,152,12):d.line((q,Y+k,q,Y+k+6),fill='#0b3754',width=3)
 t(1000,Y+29,a,25);t(1000,Y+79,b,20)
t(32,1090,'',12)
out.save(p/'3705_4668_对照.png')

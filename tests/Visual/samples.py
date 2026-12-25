import sys
from pathlib import Path
sys.path.insert(0,"artifacts/qa-private/lib")
from PIL import Image,ImageDraw
d=Path("artifacts/qa-private/visual/samples")
d.mkdir(exist_ok=True)
def sky(c):
 global im,g
 im=Image.new("RGB",(1600,900),c);g=ImageDraw.Draw(im)
def sun(x,y,r,c):g.ellipse((x-r,y-r,x+r,y+r),fill=c)
sky("#fe9854");sun(800,475,190,"#ffdf39");g.rectangle((0,540,1600,900),"#18588a")
for y in range(550,900,20):g.line((720,y,880,y),"orange",5)
im.save(d/"01.jpg",quality=96)
sky("#569bd4")
for x,y in [(350,240),(1100,110),(710,310)]:
 g.polygon([(x-660,900),(x,y),(x+660,900)],"#434b65");g.polygon([(x-145,y+165),(x,y),(x+145,y+165),(x,y+115)],"white")
im.save(d/"02.png")
sky("#0c1435");sun(1200,160,103,"#fffbbb")
for i in range(14):
 x=i*120;y=360+(i*137)%305;g.rectangle((x,y,x+103,900),"#151522")
 for j in range(y+16,880,55):
  for k in range(x+10,x+100,30):g.rectangle((k,j,k+13,j+22),"#ffcf51")
im.save(d/"03.png")
sky("#96d9ed");g.rectangle((0,520,1600,900),"#204ea2");g.polygon([(480,580),(1110,580),(990,680),(580,680)],"#782917");g.line((790,95,790,590),"black",12);g.polygon([(800,105),(800,554),(1090,554)],"white");g.polygon([(780,175),(780,554),(520,554)],"#ee2222")
im.save(d/"04.bmp")
sky("#152334")
for x,c in [(510,"#fa3650"),(800,"#49daeb"),(1090,"#ffac1d")]:g.ellipse((x-210,240,x+210,660),outline=c,width=45)
im.save(d/"05.webp",lossless=True)
im.save(d/"06.png")
(d/"07.jpg").write_bytes(b"synthetic invalid image")

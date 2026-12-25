from pathlib import Path
import sys
q=Path('artifacts/qa-private')
sys.path.insert(0,str(q/'lib'))
from PIL import Image,ImageDraw,ImageFont
d=q/'pdf-local'
d.mkdir(exist_ok=True)
im=Image.new('RGB',(960,320),'white')
im.save(d/'blank.pdf')
ImageDraw.Draw(im).text((65,95),'Factura de prueba 123',fill='black',font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',68))
im.save(d/'scan.pdf')
scan=q/'visual/scan'
scan.mkdir(parents=True,exist_ok=True)
im.save(scan/'factura.png')

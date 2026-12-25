from pathlib import Path
import subprocess as sp,sys,os
root=Path('artifacts/qa-private').resolve()
sys.path.insert(0,str(root/'lib'))
from PIL import Image
import pillow_heif
pillow_heif.register_heif_opener()
d=root/'media'
d.mkdir(exist_ok=False)
im=Image.new('RGB',(320,240),'teal')
for name in ['gps.jpg','gps.heic','nogps.jpg','blank.jpg']:
 p=d/name
 im.save(p)
 if name!='blank.jpg':
  tags=['-DateTimeOriginal=2021:07:08 14:15:16']
  if name.startswith('gps'):tags+=['-GPSLatitude=40.5','-GPSLatitudeRef=N','-GPSLongitude=3.25','-GPSLongitudeRef=W']
  sp.run(['exiftool','-overwrite_original',*tags,p],check=True)
ff=next((root/'lib/imageio_ffmpeg/binaries').glob('*.exe'))
sp.run([ff,'-v','error','-f','lavfi','-i','color=blue:s=352x288:d=1','-c:v','libx264','-metadata','creation_time=2020-03-04T05:06:07Z','-metadata','location=+40.5000-003.2500/','-movflags','+faststart',d/'video.mp4'],check=True)
for p in d.iterdir():os.utime(p,(1700000000,1700000000))
sp.run(['exiftool','-n','-j','-ImageWidth','-ImageHeight','-GPSLatitude','-GPSLongitude','-GPSCoordinates','-DateTimeOriginal','-CreateDate','-FileModifyDate',d],stdout=(root/'reference.json').open('wb'),check=True)

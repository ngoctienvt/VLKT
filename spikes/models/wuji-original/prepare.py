from PIL import Image,ImageEnhance,ImageFilter
import sys
im=Image.open(sys.argv[1]).convert("RGB").crop((230,20,350,160)).resize((480,560),Image.Resampling.LANCZOS)
im=ImageEnhance.Color(im).enhance(.78).filter(ImageFilter.UnsharpMask(6,90,4))
open("tone.bin","wb").write(im.tobytes())

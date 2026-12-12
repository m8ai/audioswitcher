"""Draws app.ico (speaker with sound waves) at all standard Windows icon sizes."""
import sys
from PIL import Image, ImageDraw

S = 256
img = Image.new("RGBA", (S * 4, S * 4), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
k = 4  # supersampling
d.rounded_rectangle([8*k, 8*k, 248*k, 248*k], radius=56*k, fill=(37, 99, 235, 255))
white = (255, 255, 255, 255)
d.rectangle([52*k, 100*k, 92*k, 156*k], fill=white)
d.polygon([(88*k, 100*k), (136*k, 60*k), (136*k, 196*k), (88*k, 156*k)], fill=white)
for r, w in ((40, 16), (72, 16)):
    box = [(150 - r)*k, (128 - r)*k, (150 + r)*k, (128 + r)*k]
    d.arc(box, start=-50, end=50, fill=white, width=w*k)
img = img.resize((S, S), Image.LANCZOS)
img.save(sys.argv[1], sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)])

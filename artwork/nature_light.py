"""Generate the four latitude-longitude lighting probes and one tileable microdetail map.

Run with Python, NumPy, Pillow and SciPy. No external images or downloads.
"""
from pathlib import Path
import uuid

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates


OUT = Path(__file__).resolve().parents[1] / 'Taltalk/Assets/Taltalk/Resources/Taltalk'
rng = np.random.default_rng(4816)


def save(name, pixels):
    target = OUT / name
    Image.fromarray(np.clip(pixels * 255 + .5, 0, 255).astype('uint8')).save(target, quality=94)
    meta = target.with_suffix(target.suffix + '.meta')
    if not meta.exists():
        meta.write_text(f"""fileFormatVersion: 2
guid: {uuid.uuid5(uuid.NAMESPACE_URL, 'taltalk/nature/' + name).hex}
TextureImporter:
  serializedVersion: 12
  mipmaps:
    enableMipMap: 1
    sRGBTexture: {int(target.suffix == '.jpg')}
  isReadable: 0
  maxTextureSize: 1024
  textureType: 0
""")


def noise(shape, smooth):
    n = gaussian_filter(rng.normal(size=shape), smooth, mode='wrap')
    return (n-n.mean())/n.std()


def detail():
    shape = (512,512)
    y, x = np.indices(shape)
    warp = noise(shape, 29)*7 + noise(shape, 7)*1.5
    fibers = noise(shape, (4,.44))*.12 + noise(shape,(1,.48))*.08
    fibers = map_coordinates(fibers, [y, x+warp*.58], mode='grid-wrap')
    grooves = noise(shape, (22,2.8))*.18 + noise(shape,(9,1.3))*.09
    grooves = map_coordinates(grooves, [y, x+warp], mode='grid-wrap')
    lichen = noise(shape, 12)*.12 + noise(shape, 3)*.10 + noise(shape, 1)*.075
    rough = noise(shape, 1.6)*.11 + noise(shape, .4)*.09
    save('NatureDetail.png', .5 + np.stack([fibers, grooves, lichen, rough], axis=-1))


def mix(a,b,t):
    t = np.clip(t,0,1)[...,None]
    return np.array(a)*(1-t)+np.array(b)*t


def dome(region):
    # The visible arc near the horizon has the highest contrast. The poles
    # converge to a single colour to avoid a seam in specular reflections.
    shape = (512,1024)
    y,x = np.indices(shape)
    lon,lat = (x/1024-.5)*np.pi*2, (.5-y/511)*np.pi
    sand = region == 1
    low, high = [([.09,.18,.09],[.55,.63,.22]),([.45,.22,.13],[.96,.68,.4]),
                 ([.14,.27,.14],[.58,.66,.26]),([.035,.16,.12],[.32,.51,.22])][region]
    fog = [.97,.88,.69] if sand else [.91,.91,.75]
    top = [.32,.65,.86] if sand else [.50,.74,.84]
    clouds = noise(shape,(5,15))*.033 + noise(shape,18)*.051
    sky = mix(fog,top,np.sin(lat*1.32)*1.7) + (clouds*np.cos(lat)**2)[...,None]
    image = mix(low,sky,(lat+.30)*4.8)
    for layer in range(4):
        horizon = noise((1,1024),(0,23))* .042 + noise((1,1024),(0,7))*.022
        if sand:
            horizon = np.round(horizon*28)/28
        canopy = noise(shape,6)*.22 + noise(shape,2)*.16 + noise(shape,.53)*.14
        gap = [.37,.12,.095,.39][region] * (.78-.42*np.cos(lon)) + .09 - layer*.038
        mask = (gap + horizon - lat + canopy * (.008 if sand else .095))*78
        bank = mix(low, high, .42 + canopy + clouds)
        bank = mix(bank, fog, np.full(shape,.62 - layer*.15))
        image = mix(image,bank,mask)
    sun = np.cos(lat)*np.cos(lon+.55)*np.cos(.26) + np.sin(lat)*np.sin(.26)
    image += (np.exp(15*(sun-1))*.31 + np.exp(260*(sun-1))*.85)[...,None]*[1,.84,.49]
    image = mix(image,low,(-lat-.12)*2.7)
    save(f'NatureSky{region}.jpg', image)


if __name__ == '__main__':
    detail()
    for i in range(4):
        dome(i)

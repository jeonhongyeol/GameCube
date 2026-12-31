"""Compare staged Korean speech with the current Unity clips. Dry run by default."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

import numpy as np
import soundfile as sf

from build_narration import (AUDIO, CHARACTER_CUES, PANDA_CUSTOM_TEXT, ROOT, SR,
                             VOICE_PROFILES, sentences)


def measures(path):
    data, rate = sf.read(path, dtype='float32')
    if rate != SR or data.ndim != 1 or len(data) < SR*.16 or not np.isfinite(data).all():
        raise ValueError(f"Invalid speech format: {path}")
    peak = float(np.max(np.abs(data)))
    audible = data[np.abs(data) > .012]
    if len(audible) < .025*SR or not .05 < peak < 1:
        raise ValueError(f"Silent or clipped: {path}")
    level = 10 * np.log10(float(np.mean(audible**2)))
    return len(data)/SR, level, peak


def review(folder, apply):
    manifest = json.loads((folder / 'scripts.json').read_text())
    lines = sentences()
    expected = {key+'.ogg':item for key,item in lines.items() if item[1] not in ('storybook','en')}
    for key in CHARACTER_CUES:
        expected[f'Panda/{key}.ogg'] = PANDA_CUSTOM_TEXT.get(key, lines[key][0]), 'panda'
    report = {}
    accepted = []
    for name,(text,profile) in sorted(expected.items()):
        signature = hashlib.sha256(repr((text,VOICE_PROFILES[profile])).encode()).hexdigest()
        if manifest.get(name,{}).get('signature') != signature:
            raise ValueError('Missing or outdated line: '+name)
        before,after = AUDIO / name, folder / name
        old,old_db,_ = measures(before)
        new,new_db,peak = measures(after)
        reasons = []
        if not .75 <= new/old <= 1.42:
            reasons.append('duration')
        if not -1.5 <= new_db-old_db <= 2.5:
            reasons.append('level')
        if peak > .995:
            reasons.append('headroom')
        report[name] = dict(ratio=round(new/old,3), db_change=round(new_db-old_db,2),
                            peak=round(peak,4), keep_original=reasons)
        if not reasons:
            accepted.append((before,after))
    (folder / 'review.json').write_text(json.dumps(report,indent=2))
    print(len(expected), 'checked;',len(accepted),'eligible;',len(expected)-len(accepted),'held back')
    if apply:
        for before,after in accepted:
            shutil.copyfile(after,before)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--output',type=Path,default=ROOT/'output_audio')
    parser.add_argument('--apply',action='store_true',help='install eligible clips after listening to samples')
    args = parser.parse_args()
    review(args.output,args.apply)

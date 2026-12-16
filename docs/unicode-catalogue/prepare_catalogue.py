#!/usr/bin/env python3
"""One-off vendor-data preparation, not a runtime or build dependency."""
import argparse
import base64
import collections
import hashlib
import json
from pathlib import Path
import re
import urllib.request

SOURCES = {
    'emoji-test.txt': '1ab3cf0cbee9a14a1dfd587b1bfc87e65d5765a7',
    'UnicodeData.txt': 'ebccf021c4fcf31c2ecbb9bd7da3f5eb7ed44851',
    'LICENSE': 'd7e7973c2fd6f2586a8999a69dc21e39af26be0f',
}
API = 'https://api.github.com/repos/unicode-org/unicodetools/git/blobs/'
SYMBOL_GROUPS = {'Sm':'Mathematics', 'Sc':'Currency', 'Sk':'Modifier symbols', 'So':'Other symbols',
                 'Pc':'Connector punctuation', 'Pd':'Dash punctuation', 'Ps':'Opening punctuation',
                 'Pe':'Closing punctuation', 'Pi':'Initial quotes', 'Pf':'Final quotes', 'Po':'Other punctuation'}

def git_sha(raw):
    return hashlib.sha1(b'blob ' + str(len(raw)).encode('ascii') + b'\0' + raw).hexdigest()

def source(name, directory):
    local = directory / name if directory else None
    if local and local.is_file():
        raw = local.read_bytes()
    else:
        request = urllib.request.Request(API + SOURCES[name], headers={'Accept':'application/vnd.github+json','User-Agent':'Lockdown-Unicode-catalogue-preparation'})
        with urllib.request.urlopen(request, timeout=45) as response:
            payload = json.load(response)
        raw = base64.b64decode(payload['content'])
    if git_sha(raw) != SOURCES[name]:
        raise ValueError(f'{name}: exact pinned Git blob does not match; do not silently substitute a different release')
    return raw

def catalogue(emoji_text, unicode_text, kaomoji_text):
    rows = []
    seen = set()
    counts = collections.Counter()
    def add(codes, group, sub, name, status):
        values = tuple(int(code,16) for code in codes.split())
        if not values or any(v > 0x10ffff or 0xd800 <= v <= 0xdfff for v in values):
            raise ValueError('Invalid Unicode scalar')
        if values in seen: return
        seen.add(values)
        fields = [' '.join(f'{v:04X}' for v in values),group,sub,name,status]
        if any(not f or '\t' in f or '\n' in f or '\r' in f for f in fields):
            raise ValueError('Invalid field')
        rows.append('\t'.join(fields)); counts[(group,status)] += 1
    group = sub = None
    if '# Version: 18.0' not in emoji_text: raise ValueError('Unexpected emoji version')
    for line in emoji_text.splitlines():
        if line.startswith('# group: '): group = line[9:]
        elif line.startswith('# subgroup: '): sub = line[12:]
        elif line and not line.startswith('#'):
            m = re.fullmatch(r'([0-9A-F ]+)\s*;\s*([a-z-]+)\s*#\s*\S+\s+E[\d.]+\s+(.+)',line)
            if not m: raise ValueError('Unexpected emoji-test row: '+line)
            codes,status,name = m.groups()
            if status in ('fully-qualified','component'):
                if not group or not sub: raise ValueError('Missing group')
                add(codes,'Emoji',group+' / '+sub,name,status)
    if counts[('Emoji','fully-qualified')] != 3963 or counts[('Emoji','component')] != 9:
        raise ValueError('Incomplete official emoji set: '+str(counts))
    for line in unicode_text.splitlines():
        if not line: continue
        fields=line.split(';')
        if len(fields)!=15: raise ValueError('Malformed UnicodeData row')
        code,name,category=fields[:3]
        if category in SYMBOL_GROUPS:
            if name.startswith('<'): raise ValueError('Unexpected symbol range; review generator before accepting')
            add(code,'Symbols',SYMBOL_GROUPS[category],name,'assigned')
    for line in kaomoji_text.splitlines():
        if not line or line.startswith('#'): continue
        group,name,value=line.split('\t')
        add(' '.join(f'{ord(c):04X}' for c in value),'Kaomoji',group,name,'curated')
    return rows,counts

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--sources',type=Path,help='Directory containing exact pinned source files (optional; otherwise download upstream blobs)')
    parser.add_argument('--output',type=Path,required=True,help='Output resource directory, e.g. Resources')
    args=parser.parse_args()
    raw={name:source(name,args.sources) for name in SOURCES}
    kaomoji=Path(__file__).with_name('kaomoji.tsv').read_text(encoding='utf-8')
    rows,counts=catalogue(raw['emoji-test.txt'].decode('utf-8'),raw['UnicodeData.txt'].decode('utf-8'),kaomoji)
    args.output.mkdir(parents=True,exist_ok=True)
    data=('# Unicode character catalogue 18.0\n'+'\n'.join(rows)+'\n').encode('utf-8')
    (args.output/'UnicodeCharacters.tsv').write_bytes(data)
    (args.output/'Unicode-LICENSE.txt').write_bytes(raw['LICENSE'])
    manifest={'unicode_version':'18.0','source_git_blobs':SOURCES,'rows':len(rows),
              'counts':{' / '.join(k):v for k,v in counts.items()},'catalogue_sha256':hashlib.sha256(data).hexdigest()}
    (args.output/'UnicodeCharacters.manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(manifest,indent=2))

if __name__=='__main__': main()

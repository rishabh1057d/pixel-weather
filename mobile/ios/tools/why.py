"""Says in a few lines why a program stopped, from Apple's crash report: why.py FILE.ips"""
import json
import sys

head, body = open(sys.argv[1], encoding='utf8').read().split('\n', 1)
r = json.loads(body)
print('STOPPED', r.get('procName'), r.get('captureTime'), r.get('exception'), r.get('termination', {}).get('indicator'), r.get('asi'))
thread = r['threads'][r.get('faultingThread', 0)]
for f in thread['frames'][:22]:
    image = r['usedImages'][f['imageIndex']].get('name')
    print('   ', image, f.get('symbol'), f.get('sourceFile', ''), f.get('sourceLine', ''))

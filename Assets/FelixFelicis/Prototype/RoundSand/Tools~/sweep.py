# sweep.py <dir> <name> <variants>   Shortens the three pile.sh logs of sweep.sh to a few lines per variant.
import re
import sys

folder, name, variants = sys.argv[1], sys.argv[2], sys.argv[3].split('|')


def read_variants(path):
    """Lines of the log grouped by variant, in the order they ran."""
    groups = []
    for line in open(path, encoding='utf-8', errors='replace'):
        text = line.strip().removeprefix('result:').strip()
        if len(groups) < len(variants) and text == variants[len(groups)]:
            groups.append([])
        elif groups:
            groups[-1].append(text)
    return groups


def find(pattern, text):
    match = re.search(pattern, text)
    return '/'.join(match.groups()) if match else '-'


notch = read_variants(f'{folder}/{name}n.log')
funnel = read_variants(f'{folder}/{name}f.log')
pile = read_variants(f'{folder}/{name}.log')
if not len(notch) == len(funnel) == len(pile) == len(variants):
    sys.exit(f'{len(variants)} variants asked, notch log has {len(notch)}, funnel log has {len(funnel)}, pile log has {len(pile)}')

for i, variant in enumerate(variants):
    print('##', variant)
    time = '-'
    for place, text in [('notch', t) for t in notch[i]] + [('funnel', t) for t in funnel[i]]:
        if ' n=' in text and re.search(r'[\d.]+s n=', text):
            time = find(r'([\d.]+)s n=', text)
        if text.startswith('box'):
            print(f"  {place} {time}s n={find(r'n=(\d+)', text)} asleep={find(r'asleep=(\d+)', text)} tall={find(r'tall=([\d.]+)', text)}"
                  f" slope={find(r'mean=(\d+)° max=(\d+)', text)} left={find(r'top=(\S*)', text)} flow={find(r'sides=(.*)', text)}")
    for text in pile[i]:
        if re.search(r'[\d.]+s n=', text):
            print(f"  pile {find(r'([\d.]+)s n=', text)}s ms={find(r'ms=([\d.]+)', text)} slope={find(r'mean=(\d+)° p90=(\d+)° max=(\d+)', text)}"
                  f" awake={find(r' awake=(\d+)', text)} squash={find(r'p50/p95=(\S+)', text)}")
        elif text.startswith('ms mean'):
            print('  pile', text)

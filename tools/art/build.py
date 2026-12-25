"""Runner. `python tools/art/build.py [sfx music ...]`; no argument = everything."""
import sys, time
from concurrent.futures import ProcessPoolExecutor
import importlib


def run(job):
    mod, fn, arg = job
    t = time.time()
    f = getattr(importlib.import_module(mod), fn)
    f(*arg)
    return f'{mod}.{fn}{arg if arg else ""} {time.time() - t:.1f}s'


def jobs():
    J = {}
    for g, mod in (('sfx', 'sfx'), ('music', 'music')):
        try:
            J[g] = [(mod, *j) for j in importlib.import_module(mod).JOBS]
        except ModuleNotFoundError:
            continue
        for m, fn, arg in J[g]:
            if arg:
                J.setdefault(str(arg[0]), []).append((m, fn, arg))
    return J


if __name__ == '__main__':
    J = jobs()
    want = sys.argv[1:] or ['sfx', 'music']
    bad = [w for w in want if w not in J]
    if bad:
        sys.exit(f'unknown: {bad}\nknown: {" ".join(J)}')
    todo = list(dict.fromkeys(j for w in want for j in J[w]))
    t = time.time()
    with ProcessPoolExecutor(min(3 if any(j[0] == 'music' for j in todo) else 6, len(todo))) as ex:
        for s in ex.map(run, todo):
            print(s, flush=True)
    print(f'{len(todo)} jobs in {time.time() - t:.1f}s')

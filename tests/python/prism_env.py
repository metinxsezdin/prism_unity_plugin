"""Makes the installed Prism's Scripts and Python libraries importable in tests.

Only modules that import Prism or Qt (the Prism_Unity_* plugin files) need this.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "Unity", "Scripts"))
from prism_root import find_prism_root  # noqa: E402

PRISM_ROOT = find_prism_root()

_paths = [
    os.path.join(PRISM_ROOT, "Scripts"),
    os.path.join(PRISM_ROOT, "PythonLibs", "Python313"),
    os.path.join(PRISM_ROOT, "PythonLibs", "Python3"),
    os.path.join(PRISM_ROOT, "PythonLibs", "Python3", "PySide"),
]
for _p in reversed(_paths):
    if _p not in sys.path:
        sys.path.insert(1, _p)

PRISM_AVAILABLE = os.path.isdir(os.path.join(PRISM_ROOT, "Scripts"))

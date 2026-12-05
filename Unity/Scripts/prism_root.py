"""Where Prism is installed on this machine (shared by the Unity launcher, the Prism MCP and the tools).

Order: the PRISM_ROOT environment variable; the newest "C:\\Program Files\\Prism Pipeline\\v<x.y.z>" (the Prism 2.1.4+
installer's own location, e.g. v2.1.4 for the team's 2.1.4.3); the old "C:\\Program Files\\Prism2".
A folder counts only when it has Scripts\\PrismCore.py.
"""

import os
import re

LEGACY_ROOT = r"C:\Program Files\Prism2"


def _version_key(name):
    return tuple(int(n) for n in re.findall(r"\d+", name))


def is_prism_root(path):
    return bool(path) and os.path.isfile(os.path.join(path, "Scripts", "PrismCore.py"))


def find_prism_root(environ=None, program_files=None):
    environ = os.environ if environ is None else environ
    if environ.get("PRISM_ROOT"):
        return environ["PRISM_ROOT"]
    base = os.path.join(program_files or environ.get("ProgramFiles") or r"C:\Program Files", "Prism Pipeline")
    try:
        versions = [d for d in os.listdir(base) if d.lower().startswith("v") and is_prism_root(os.path.join(base, d))]
    except OSError:
        versions = []
    if versions:
        return os.path.join(base, max(versions, key=_version_key))
    return LEGACY_ROOT

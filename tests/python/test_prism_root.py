import os
import shutil
import tempfile
import unittest

from prism_root import LEGACY_ROOT, find_prism_root


class PrismRootTests(unittest.TestCase):
    def setUp(self):
        self.pf = tempfile.mkdtemp()

    def tearDown(self):
        shutil.rmtree(self.pf, ignore_errors=True)

    def _install(self, version, core=True):
        scripts = os.path.join(self.pf, "Prism Pipeline", version, "Scripts")
        os.makedirs(scripts)
        if core:
            open(os.path.join(scripts, "PrismCore.py"), "w").close()

    def test_env_wins(self):
        self._install("v2.1.4")
        self.assertEqual(find_prism_root({"PRISM_ROOT": r"D:\Prism"}, self.pf), r"D:\Prism")

    def test_newest_prism_pipeline_version(self):
        self._install("v2.1.4")
        self._install("v2.1.10")
        self._install("v2.2.0", core=False)  # not an install
        self.assertEqual(find_prism_root({}, self.pf), os.path.join(self.pf, "Prism Pipeline", "v2.1.10"))

    def test_legacy_without_prism_pipeline(self):
        self.assertEqual(find_prism_root({}, self.pf), LEGACY_ROOT)


if __name__ == "__main__":
    unittest.main()

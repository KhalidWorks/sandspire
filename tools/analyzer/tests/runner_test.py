"""Exercise aggregate exit status without shell-specific executable fakes."""
import contextlib
import io
from pathlib import Path
import subprocess
import unittest
from unittest import mock

ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / 'tools/ci/run_all.py'
__import__('sys').path.insert(0, str(SCRIPT.parent))


def run_runner(analyzer_exit, mutate=False, check_exit=0):
    source = SCRIPT.read_text(encoding='utf-8')
    if mutate:
        source = source.replace('fail |= subprocess.call(["dotnet", "run",',
                                'subprocess.call(["dotnet", "run",')
    def result_for(command, **kwargs):
        return analyzer_exit if command[:2]==['dotnet', 'run'] else check_exit * (not kwargs and command[0] != 'dotnet')

    namespace = {'__file__': str(SCRIPT)}
    with (mock.patch('toolchain_locks.prepare_python'),
          mock.patch.object(subprocess, 'call', side_effect=result_for) as call):
        with contextlib.redirect_stdout(io.StringIO()):
            try:
                exec(compile(source, str(SCRIPT), 'exec'), namespace)
            except SystemExit as result:
                code = result.code
            else:
                raise AssertionError('runner did not exit')
    analyzer_steps = 3  # Analyzer runner, restore, and run.
    assert call.call_count == len(namespace['checks']) + analyzer_steps
    assert all(c.kwargs.get('cwd') == ROOT for c in call.call_args_list[-2:])
    return code


class RunnerTests(unittest.TestCase):
    def test_success(self):
        self.assertEqual(run_runner(0), 0)

    def test_check_failure(self):
        self.assertEqual(run_runner(0, check_exit=8), 8)

    def test_analyzer_failure(self):
        self.assertNotEqual(run_runner(7), 0)

    def test_failure_test_detects_missing_accumulation(self):
        self.assertEqual(run_runner(7, mutate=True), 0)


if __name__ == '__main__':
    unittest.main()

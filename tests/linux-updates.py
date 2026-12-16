"""Test release verification and recovery using local data only."""
import sys
import tempfile
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'src'))
import linux_updates as updater
from cryptography.exceptions import InvalidSignature

with tempfile.TemporaryDirectory() as temp:
    updater.CACHE=Path(temp)
    def asset(feed, suffix, limit):
        return (Path('build')/(updater.PACKAGE+suffix)).read_bytes()
    updater.fetch=asset
    number=Path('windows/version').read_text().strip()
    with updater.ZipFile(Path('build')/(updater.PACKAGE+'.zip')) as bundle:
        assert bundle.read(updater.LEGACY_ENTRY)==b''
    assert updater.stage(number,'')=='Up to date'
    assert updater.stage('0.0.1','').startswith('Update ready')
    exe=updater.cached('0.0.1')
    assert not (exe.parent/updater.LEGACY_ENTRY).exists()
    assert exe.read_bytes()==Path('build/celestial').read_bytes()
    assert updater.cached(number) is None
    exe.write_bytes(b'damaged')
    assert updater.cached('0.0.1').read_bytes()==Path('build/celestial').read_bytes()
    marker=Path(temp)/'current.release'
    manifest=marker.read_bytes()
    marker.write_bytes(b'X'+manifest[1:])
    try:
        updater.cached('0.0.1')
        raise AssertionError('Unsigned manifest accepted')
    except InvalidSignature:
        pass
    marker.write_bytes(manifest)
    next(Path(temp).glob('*.zip')).write_bytes(b'damaged')
    try:
        updater.cached('0.0.1')
        raise AssertionError('Damaged update accepted')
    except ValueError:
        pass
print('Linux update staging, signature and corruption checks passed')

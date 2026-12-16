"""Signed x86-64 Linux bundles. Only unpack named files after verifying the complete bundle."""
from pathlib import Path
import base64
import hashlib
import io
import os
import re
import sys
import tempfile
from urllib.error import HTTPError
from urllib.parse import urlsplit
from urllib.request import urlopen
from zipfile import ZipFile

from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import padding

PUBLIC_KEY = b"""-----BEGIN PUBLIC KEY-----
MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAzTMndMDrhaN/6SAM9Mkq
t3Epni0bQrgA1upZZjPaLJiTkKd7YEqEa+lMWRft7rx4dQBKL4be9Cz0MA/CtUw6
3exMscj6Mtxmw1dlzasu6j1NvTGRuOi6RB/yq+yUmjM2OLAvjCdyMuI9dtrn1jgi
autMX1xiZzgM8JC41+i/upALOud3lzbVk8+9tnBXHY/tDU9BldUrA3H7vU9fLYjR
p1JbPZV9oWyzSBQNOE1TuayyGnxVUDBZ2VSdIYHEoTgpvFO7+WfQRmgDzsAG5J+/
JesPat0XnubyWtFJzgMoYCQUebCCBSMe2XxHHp6zAAdUik6z7YuMpB3SvVtvP5Vw
ypZx/OOKAhsKENMwuMve+IE65JWuaiWrkxrRB6W7cwrBla6mLDOA4Ytrcsh0XzA1
sfnd4JQprfr2PgmAx4acrok1JCeW/IqLoCRHe7WzZbbKzp48RM/aKvxDxJCs7I3+
phRzNNIAL9AFA7t7VS7nT9joHJnRu450LLtybIzVHCbrAgMBAAE=
-----END PUBLIC KEY-----"""
PACKAGE = 'Celestial-linux-x86_64'
FILES = ('celestial', 'cape-mod/libcelestial.so')
# Older launchers check for exactly three entries. Never install the retired file.
LEGACY_ENTRY = 'Celestial.mcpack'
CACHE = Path(os.getenv('XDG_DATA_HOME') or Path.home()/'.local/share')/'Celestial/linux-updates'


def version(text):
    if not re.fullmatch(r'[0-9]{1,5}(\.[0-9]{1,5}){2}', text):
        raise ValueError('Invalid version')
    return tuple(map(int, text.split('.')))


def verify(manifest):
    message, signature = manifest.rsplit(b'\n', 1)
    key = serialization.load_pem_public_key(PUBLIC_KEY)
    key.verify(base64.b64decode(signature, validate=True), message, padding.PKCS1v15(), hashes.SHA256())
    platform, number, digest = message.decode('ascii').splitlines()
    if platform != PACKAGE or not re.fullmatch('[0-9a-f]{64}', digest):
        raise ValueError('Wrong platform or digest')
    version(number)
    return number, digest


def checked_files(data, digest):
    if hashlib.sha256(data).hexdigest() != digest:
        raise ValueError('Wrong checksum')
    with ZipFile(io.BytesIO(data)) as archive:
        names = sorted(archive.namelist())
        if names not in (sorted(FILES), sorted((*FILES, LEGACY_ENTRY))) or sum(i.file_size for i in archive.infolist()) > 67108864:
            raise ValueError('Invalid package')
        return {name: archive.read(name) for name in FILES}


def write(path, data, mode=0o600):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as temp:
        temp.write(data)
    os.chmod(temp.name, mode)
    os.replace(temp.name, path)


def cached(installed):
    marker = CACHE/'current.release'
    if not marker.exists():
        return None
    number, digest = verify(marker.read_bytes())
    if version(number) <= version(installed):
        return None
    files = checked_files((CACHE/(digest+'.zip')).read_bytes(), digest)
    root = CACHE/digest
    for name, data in files.items():
        target = root/name
        if not target.is_file() or target.read_bytes() != data:
            write(target, data, 0o700 if name == 'celestial' else 0o600)
    return root/'celestial'


def fetch(feed, suffix, limit):
    url = urlsplit(feed)
    if url.scheme != 'https' or not url.hostname or url.username or url.query or url.fragment:
        raise ValueError('Expected an HTTPS release directory')
    with urlopen(feed.rstrip('/')+'/'+PACKAGE+suffix, timeout=15) as response:
        if urlsplit(response.url).scheme != 'https':
            raise ValueError('Insecure redirect')
        data = response.read(limit+1)
    if len(data) > limit:
        raise ValueError('Download too large')
    return data


def stage(installed, feed):
    manifest = fetch(feed, '.release', 4096)
    number, digest = verify(manifest)
    if version(number) <= version(installed):
        return 'Up to date'
    data = fetch(feed, '.zip', 32*1024*1024)
    checked_files(data, digest)
    write(CACHE/(digest+'.zip'), data)
    write(CACHE/'current.release', manifest)
    return 'Update ready • reopen Celestial'


if __name__ == '__main__':
    mode, installed = sys.argv[1:3]
    if mode == 'cached':
        print(cached(installed) or '')
    elif mode == 'check':
        try:
            print(stage(installed, sys.argv[3]))
        except HTTPError as error:
            print('No Linux release yet' if error.code == 404 else 'Update check failed')
        except OSError:
            print('Update server unavailable')
        except Exception:
            print('Update rejected')

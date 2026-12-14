"""Create a signed Windows update. Never copy the signing key into the build."""
from pathlib import Path
import sys,base64,hashlib,os
from urllib.parse import urlsplit
from cryptography.hazmat.primitives import hashes,serialization
from cryptography.hazmat.primitives.asymmetric import rsa,padding

out=Path("build/win")
keyfile=Path.home()/".config/celestial-release/windows.pem"
if not keyfile.exists():
    keyfile.parent.mkdir(mode=0o700,parents=True,exist_ok=True)
    key=rsa.generate_private_key(public_exponent=65537,key_size=3072)
    with os.fdopen(os.open(keyfile,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),"wb") as f:
        f.write(key.private_bytes(serialization.Encoding.PEM,serialization.PrivateFormat.PKCS8,serialization.NoEncryption()))
key=serialization.load_pem_private_key(keyfile.read_bytes(),password=None)
version=Path("windows/version").read_text().strip()
assert len(version.split("."))==3 and all(i.isdecimal() and int(i)<65535 for i in version.split("."))
if sys.argv[1]=="config":
    url=os.environ.get("CELESTIAL_UPDATES","https://github.com/mranallo/Celestial-Client/releases/latest/download").strip()
    if url and (urlsplit(url).scheme!="https" or not urlsplit(url).hostname or urlsplit(url).username or any(c in url for c in '\n\r"\\')):
        sys.exit("Expected HTTPS release directory")
    modulus=base64.b64encode(key.public_key().public_numbers().n.to_bytes(384,"big")).decode()
    (out/"Release.cs").write_text(f'''[assembly:System.Reflection.AssemblyVersion("{version}.0")]
static class Release {{
    public const string Number="{version}", Modulus="{modulus}";
    public static readonly string Feed="{url.rstrip('/')}";
}}
''')
else:
    exe=(out/"Celestial.exe").read_bytes()
    msg=(version+"\n"+hashlib.sha256(exe).hexdigest()).encode()
    signature=key.sign(msg,padding.PKCS1v15(),hashes.SHA256())
    key.public_key().verify(signature,msg,padding.PKCS1v15(),hashes.SHA256())
    (out/"Celestial.release").write_bytes(msg+b"\n"+base64.b64encode(signature))

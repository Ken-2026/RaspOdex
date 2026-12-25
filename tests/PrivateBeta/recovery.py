"""Run only from the repository root against the private build."""
import hashlib, os, subprocess, uuid
from pathlib import Path
dot=Path(os.environ["TEMP"])/"raspodex-sdk/dotnet.exe"
exe=Path("tests/PrivateBeta/bin/Debug/net10.0-windows10.0.19041.0/PrivateBeta.dll")
root=Path("artifacts/qa-private/recovery")
def sha(data):
    return hashlib.sha256(data).hexdigest()
binary=sha(exe.with_name("RaspOdex.dll").read_bytes())
assert binary==sha(Path("artifacts/qa-private/candidate/RaspOdex.dll").read_bytes())
print("Candidate SHA256",binary)
def run(op,code=0,phase=""):
    r=subprocess.run([dot,exe,"recovery",d.name,op,phase],capture_output=True,timeout=45)
    out=r.stdout.decode("utf8","replace")
    print(out.partition("\n")[2].strip(),flush=True)
    assert r.returncode==code,(r.returncode,r.stderr,out)
    return out
def inventory():
    return {f.name:sha(f.read_bytes()) for f in d.iterdir() if f.is_file()}
def init(label):
    global d,pending,expected
    d=root/uuid.uuid4().hex
    d.mkdir(parents=True)
    print(label,d.name)
    pending=d/"journal/pending.v1"
    for i in range(8):
        (d/f"item{i}.txt").write_text(f"synthetic {i}")
    expected=inventory()
def verify():
    assert not pending.exists() and inventory()==expected,(inventory(),expected)
    print("PASS exact names and SHA256")
for op,phase,interrupt in [("apply","stage","recover-original"),("apply","destination","recover-stage"),
                            ("cycle","destination","recover-original"),("case","destination",""),
                            ("undo","destination","recover-original")]:
    init(op+" "+phase)
    run(op,73,phase)
    if op=="undo":
        expected={"new_"+k:v for k,v in expected.items()}
    assert pending.exists() and inventory()!=expected and sorted(inventory().values())==sorted(expected.values())
    if interrupt:
        run("recover",73,interrupt)
        assert pending.exists() and sorted(inventory().values())==sorted(expected.values())
    run("recover")
    verify()
    assert "Verified 0" in run("recover")
    verify()
for conflict in ("occupied","substituted","corrupt","modified","destination"):
    init(conflict)
    run("apply",73,"stage")
    temp=next(d.glob(".renombra-*.tmp"))
    if conflict in ("occupied","destination"):
        other=d/("item0.txt" if conflict=="occupied" else "new_item0.txt")
        with other.open("xb") as f:f.write(b"unrelated")
    elif conflict=="substituted":
        temp.rename(d/"preserved")
        temp.write_bytes((d/"preserved").read_bytes())
    elif conflict=="modified":
        temp.write_bytes(b"modified")
    else:
        saved=pending.read_bytes()
        pending.write_bytes(saved[:30])
    (d/"probe.txt").write_text("untouched")
    before=inventory()
    journal=pending.read_bytes()
    run("blocked",42)
    run("recover",42)
    assert inventory()==before and pending.read_bytes()==journal
    print("PASS refused without changing files or journal")
    if conflict=="modified":
        continue
    if conflict in ("occupied","destination"):
        other.rename(d/"retained")
        expected["retained"]=sha(b"unrelated")
    elif conflict=="substituted":
        temp.rename(d/"retained")
        expected["retained"]=sha((d/"retained").read_bytes())
        (d/"preserved").rename(temp)
    else:
        pending.write_bytes(saved)
    expected["probe.txt"]=sha(b"untouched")
    run("recover")
    verify()
init("locked")
assert "restauraron" in run("locked",42)
verify()
print("ALL PASS")

from pathlib import Path
import hashlib,json,re
root=Path("artifacts/qa-private").resolve()
d=Path((root/"last-crash.txt").read_text()).resolve()
assert d.parent==root and re.fullmatch("batch-[a-f0-9]{32}",d.name)
expected={hashlib.sha256(f"synthetic only {i:05}".encode()).hexdigest():d/f"sample-{i:05}.txt" for i in range(3000)}
def inventory():
 files=list(d.iterdir())
 assert len(files)==3000 and all(p.is_file() and not p.is_symlink() for p in files)
 actual={hashlib.sha256(p.read_bytes()).hexdigest():p for p in files}
 assert actual.keys()==expected.keys()
 return [(p,expected[h]) for h,p in actual.items() if p!=expected[h]]
moves=inventory()
print("SHA256 OK 3000/3000, incorrect paths:",len(moves),"temporaries:",len(list(d.glob('.renombra-*.tmp'))))
(root/'crash-paths.json').write_text(json.dumps([(a.name,b.name) for a,b in moves],indent=2))
for a,b in moves:
 assert not b.exists()
 a.rename(b)
assert not inventory()
print("Restored externally using synthetic controls only. All paths and hashes OK.")

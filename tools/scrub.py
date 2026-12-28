#!/usr/bin/env python3
"""Blank the names of this computer's folders in finished builds: tools/scrub.py <folder> <private path start>
The compiler notes where it kept its debug symbols, which nobody else has. The note keeps its length, so nothing in the file moves."""
import pathlib, re, sys
root, start = pathlib.Path(sys.argv[1]), sys.argv[2].encode()
find = re.compile(re.escape(start) + rb"[\x20-\x7e]*")
for f in root.rglob("*"):
    if f.is_symlink() or not f.is_file(): continue
    data = f.read_bytes()
    if start not in data: continue
    def short(m):
        name = m.group().rsplit(b"/", 1)[-1]
        return name + b"\0" * (len(m.group()) - len(name))
    new, n = find.subn(short, data)
    assert len(new) == len(data)
    f.write_bytes(new); print(f"  {n} folder name{'s' * (n > 1)} blanked in {f.name}")

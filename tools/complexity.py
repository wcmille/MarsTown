"""Cyclomatic complexity of the methods in C# files, counted by the CodeMetrics analyzer.

py tools/complexity.py [--ref REF] [--over N] <file or folder>...

Reads the working tree, or REF with --ref (compare a branch with its base to get before and after).
Prints each method over N (default 15), worst first: complexity, path:line, name. Prints "none over N" if there are none.
CODEMETRICS_DIR names the CodeMetrics checkout (default C:/GitProjects/CodeMetrics). It reads files only.
"""
import argparse
import os
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, os.environ.get("CODEMETRICS_DIR", "C:/GitProjects/CodeMetrics"))
from metrics.csharp import analyze_cs_file  # noqa: E402


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, check=True).stdout.decode("utf-8-sig")


def sources(ref, paths):
    for path in paths:
        path = path.replace("\\", "/")
        if ref:
            names = git("ls-tree", "-r", "--name-only", ref, "--", path).split("\n")
        elif Path(path).is_dir():
            names = [p.as_posix() for p in Path(path).rglob("*.cs") if not {"bin", "obj"} & set(p.parts)]
        else:
            names = [path]
        names = [n for n in names if n.endswith(".cs")]
        if not names:
            sys.exit(f"complexity: no .cs file at {path}" + (f" in {ref}" if ref else ""))
        for name in names:
            yield name, git("show", f"{ref}:{name}") if ref else Path(name).read_text(encoding="utf-8-sig")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--ref")
    parser.add_argument("--over", type=int, default=15)
    parser.add_argument("paths", nargs="+")
    args = parser.parse_args()
    rows = [(f.cx, f"{name}:{f.lineno}", f.name)
            for name, text in sources(args.ref, args.paths)
            for f in analyze_cs_file(text).functions if f.cx > args.over]
    for cx, where, name in sorted(rows, key=lambda r: (-r[0], r[1])):
        print(f"{cx:4}  {where}  {name}")
    if not rows:
        print(f"none over {args.over}")


main()

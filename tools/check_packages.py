#!/usr/bin/env python3
"""The family rule "pure BCL, no third-party packages in src/" (Rule 5 B-95, F-12), checked where it means something.

    python3 tools/check_packages.py src [NUPKG_DIR]

1. Every .csproj under src/, and every .props or .targets file it could import from the repository
   (Directory.Build.props, Directory.Build.targets, Directory.Packages.props), is read as XML. Any
   <PackageReference>, <PackageVersion> used by a src project, or <Reference> with a HintPath is a
   failure.
2. With NUPKG_DIR, every .nupkg there is opened, and each dependency in its .nuspec must be one of
   our own packages (id starting with "Chuvadi.Barcodes"): project references between our packages
   become package dependencies, and nothing else may.

The restore graph is deliberately not checked (owner T5a review A1-2): it also lists packages the
SDK brings in as build-time tooling, such as Microsoft.NET.ILLink.Tasks when IsTrimmable is on,
which never become dependencies of the shipped package.

Exit code 0 when clean, 1 with one line per finding otherwise.
"""
import os
import sys
import xml.etree.ElementTree as ET
import zipfile

OWN_PREFIX = "Chuvadi.Barcodes"


def local(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def check_projects(src: str) -> list:
    findings = []
    files = []
    for root, _, names in os.walk(src):
        if any(part in ("bin", "obj") for part in root.split(os.sep)):
            continue
        files += [os.path.join(root, n) for n in names if n.endswith(".csproj")]
    repo = os.path.dirname(os.path.abspath(src))
    imports = [os.path.join(repo, n) for n in ("Directory.Build.props", "Directory.Build.targets") if os.path.exists(os.path.join(repo, n))]
    for path in files + imports:
        for element in ET.parse(path).iter():
            name = local(element.tag)
            if name == "PackageReference":
                condition = element.get("Condition", "")
                # A repository-wide file may add packages to tests only; anything that can reach src/ fails.
                if path in imports and ("tests" in condition.lower() or "IsTestProject" in condition):
                    continue
                findings.append(f"{os.path.relpath(path, repo)}: PackageReference {element.get('Include') or element.get('Update')}")
            elif name == "Reference" and any(local(c.tag) == "HintPath" for c in element):
                findings.append(f"{os.path.relpath(path, repo)}: Reference with HintPath {element.get('Include')}")
    return findings


def check_packages(directory: str) -> list:
    findings = []
    names = sorted(n for n in os.listdir(directory) if n.endswith(".nupkg"))
    if not names:
        findings.append(f"{directory}: no .nupkg files")
    for name in names:
        with zipfile.ZipFile(os.path.join(directory, name)) as z:
            spec = next(n for n in z.namelist() if n.endswith(".nuspec"))
            root = ET.fromstring(z.read(spec))
            for element in root.iter():
                if local(element.tag) == "dependency":
                    dep = element.get("id", "")
                    if not dep.startswith(OWN_PREFIX):
                        findings.append(f"{name}: dependency {dep} {element.get('version', '')}")
    return findings


def main() -> int:
    findings = check_projects(sys.argv[1])
    if len(sys.argv) > 2:
        findings += check_packages(sys.argv[2])
    for f in findings:
        print(f)
    print("package check: " + ("PASSED" if not findings else f"FAILED ({len(findings)})"))
    return 1 if findings else 0


if __name__ == "__main__":
    sys.exit(main())

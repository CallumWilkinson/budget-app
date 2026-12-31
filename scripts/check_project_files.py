#!/usr/bin/env python3
"""Fails when MSBuild files could override the frozen build settings.

Build settings that the gates rely on (warnings as errors, nullable, analyzers, NuGet audit, which
tests run) live in the frozen Directory.Build.props files. A project file could override them, for
example with <TreatWarningsAsErrors>false</TreatWarningsAsErrors>, <NoWarn>, NoWarn="NU1903" or
<IsTestProject>false</IsTestProject>, so project files may only hold what is listed below.
MSBuild also imports X.csproj.user files and props or targets files in obj/, so those can't be committed.
Every project must also be listed in the solution, because CI builds and tests only what it lists.
Anything else needs Callum's gates-approved label and a change to this script.
"""
import pathlib
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parent.parent

# Allowed property names, and allowed item names with their allowed attributes.
SDKS = {"Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Web"}
# Only this project may be compiled to WebAssembly. Its calls between C# and the page need unsafe code, which .NET writes.
WEBASSEMBLY_PROJECT = "src/BudgetLedger.Browser/BudgetLedger.Browser.csproj"
# Only this project is a Windows program. The last setting lets the other checks build it on Linux.
WINDOWS_PROJECT = "src/BudgetLedger.Windows/BudgetLedger.Windows.csproj"
WINDOWS_PROPERTIES = {"OutputType", "TargetFramework", "UseWPF", "EnableWindowsTargeting"}
# Include, Threshold and ThresholdType are the coverage settings in the frozen test projects.
CSPROJ_PROPERTIES = {"OutputType", "UserSecretsId", "Include", "Threshold", "ThresholdType"}
CSPROJ_ITEMS = {
    "PackageReference": {"Include", "PrivateAssets"},
    "ProjectReference": {"Include"},
    "FrameworkReference": {"Include"},
    "InternalsVisibleTo": {"Include"},
    "Using": {"Include"},
}
PACKAGES_PROPERTIES = {"ManagePackageVersionsCentrally"}
PACKAGES_ITEMS = {"PackageVersion": {"Include", "Version"}, "GlobalPackageReference": {"Include", "Version"}}


# Other MSBuild files: Directory.Build.* and Directory.Solution.* are frozen; Directory.Packages.props is checked.
MSBUILD_FILE = re.compile(r"\.(props|targets|rsp|user)$", re.I)
ALLOWED_MSBUILD_FILE = re.compile(r"(^|/)Directory\.(Build|Solution)\.(props|targets|rsp)$|^Directory\.Packages\.props$")
# Analyzers that apply to every project.
REQUIRED_ANALYZERS = {"Meziantou.Analyzer", "Roslynator.Analyzers"}


def check(path: pathlib.Path, root_attributes: set[str], properties: set[str], items: dict[str, set[str]], sdks: set[str] = SDKS) -> list[str]:
    where = path.relative_to(ROOT)
    project = ET.parse(path).getroot()
    problems = [f"{where}: <Project> attribute '{a}' is not allowed" for a in set(project.attrib) - root_attributes]
    if "Sdk" in project.attrib and project.attrib["Sdk"] not in sdks:
        problems.append(f"{where}: Sdk must be one of {sorted(sdks)}")
    for group in project:
        if group.tag not in ("PropertyGroup", "ItemGroup"):
            problems.append(f"{where}: <{group.tag}> is not allowed")
            continue
        problems += [f"{where}: <{group.tag}> attribute '{a}' is not allowed" for a in group.attrib]
        for element in group:
            if group.tag == "PropertyGroup":
                if element.tag not in properties:
                    problems.append(f"{where}: property <{element.tag}> is not allowed")
                elif element.tag == "ManagePackageVersionsCentrally" and element.text != "true":
                    problems.append(f"{where}: ManagePackageVersionsCentrally must be true")
                continue
            allowed = items.get(element.tag)
            if allowed is None:
                problems.append(f"{where}: item <{element.tag}> is not allowed")
                continue
            problems += [f"{where}: <{element.tag}> attribute '{a}' is not allowed" for a in set(element.attrib) - allowed]
            if len(element):
                problems.append(f"{where}: <{element.tag}> must not have child elements")
    return problems


def main() -> int:
    listing = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, capture_output=True, text=True, check=True).stdout
    tracked = [name for name in listing.split("\0") if name]
    problems = [f"{name}: build output folders must not be committed" for name in tracked if {"bin", "obj"} & set(name.split("/"))]
    problems += [
        f"{name}: MSBuild imports this file, so it could override build settings"
        for name in tracked
        if MSBUILD_FILE.search(name) and not ALLOWED_MSBUILD_FILE.search(name)
    ]
    # A project missing from the solution is never built or tested, so its tests would silently not run.
    solution = {project.get("Path") for project in ET.parse(ROOT / "BudgetLedger.slnx").iter("Project")}
    problems += [f"{name}: missing from BudgetLedger.slnx, so CI would never build or test it" for name in tracked if name.endswith("proj") and name not in solution]
    project_folders = tuple(f"{path.rpartition('/')[0]}/" for path in solution)
    problems += [f"{name}: outside every project, so CI would never build or run it" for name in tracked if name.endswith(".cs") and not name.startswith(project_folders)]
    for name in tracked:
        path = ROOT / name
        if name == WEBASSEMBLY_PROJECT:
            problems += check(path, {"Sdk"}, {"AllowUnsafeBlocks"}, CSPROJ_ITEMS, {"Microsoft.NET.Sdk.WebAssembly"})
        elif name == WINDOWS_PROJECT:
            problems += check(path, {"Sdk"}, WINDOWS_PROPERTIES, CSPROJ_ITEMS)
        elif name.endswith(".csproj"):
            problems += check(path, {"Sdk"}, CSPROJ_PROPERTIES, CSPROJ_ITEMS)
    packages = ROOT / "Directory.Packages.props"
    problems += check(packages, set(), PACKAGES_PROPERTIES, PACKAGES_ITEMS)
    analyzers = {item.get("Include") for item in ET.parse(packages).iter("GlobalPackageReference")}
    problems += [f"{packages.name}: the {name} analyzers are missing" for name in sorted(REQUIRED_ANALYZERS - analyzers)]
    for problem in problems:
        print(f"::error::{problem} (gate settings belong in the frozen Directory.Build.props; see CLAUDE.md)")
    print(f"Project files hold only references: {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

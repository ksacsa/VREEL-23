"""Build the VREEL 23 Soft preview with Python 3 and .NET 10 SDK."""
from pathlib import Path
import os, subprocess, hashlib, zipfile, shutil
os.chdir(Path(__file__).resolve().parent)
def run(*a): subprocess.run(a,check=True)
archive=Path("aaa.zip")
if hashlib.sha256(archive.read_bytes()).hexdigest()!="e4f562c5f896e9f4fb196c909fb6f78a40fc0f1c36bc3b4b4bf651e008e7a8e7":
    raise ValueError("This patch needs the original VREEL 8.4.0 archive")
dst=Path("preview")
if dst.exists(): raise FileExistsError("Move the old preview directory before building")
with zipfile.ZipFile(archive) as z: z.extractall("dist")
shutil.copytree("dist/VREEL",dst,ignore=shutil.ignore_patterns(".*","*.pdb","Uninstall.exe"))
for name in ("Fix","Soft","Patch"):
    run("dotnet","build","dev/"+name,"-c","Release")
    if name!="Patch":
        dll=next(Path("dev",name,"bin","Release").glob("net10.0*/Vreel."+name+".dll"))
        shutil.copy2(dll,dst)
run("dotnet","dev/Patch/bin/Release/net10.0/Patch.dll","dist/VREEL","preview")
run("dotnet","run","--project","dev/Checks","-c","Release")

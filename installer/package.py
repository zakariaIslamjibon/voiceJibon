"""Per-user MSI with stable component identities. Start in repo root."""

import hashlib
import subprocess
import uuid
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path("artifacts/v0.2.0/portable").resolve()
if (
    not (root / "voiceJibon.exe").is_file()
    or not (root / "engine/python.exe").is_file()
):
    raise SystemExit("Publish both components before building the MSI")
wix = ET.Element("Wix", xmlns="http://wixtoolset.org/schemas/v4/wxs")
node = ET.SubElement
product = node(
    wix,
    "Package",
    Name="voiceJibon",
    Manufacturer="Zakaria Islam Jibon",
    Version="0.2.0",
    UpgradeCode="F72B095D-E632-4123-857E-8BDE8B58337B",
    Scope="perUser",
    InstallerVersion="500",
)
node(
    product,
    "MajorUpgrade",
    DowngradeErrorMessage="A newer version of voiceJibon is already installed.",
    AllowSameVersionUpgrades="yes",
)
license_text = (
    Path("LICENSE")
    .read_text(encoding="utf8")
    .replace("\\", "\\\\")
    .replace("{", r"\{")
    .replace("}", r"\}")
    .replace("\n", "\\par\n")
)
Path("artifacts/v0.2.0/License.rtf").write_text(
    r"{\rtf1\ansi\fs18 " + license_text + "}", encoding="ascii", errors="replace"
)
ui = "http://wixtoolset.org/schemas/v4/wxs/ui"
ET.register_namespace("ui", ui)
node(product, "{" + ui + "}WixUI", Id="WixUI_Minimal")
node(product, "WixVariable", Id="WixUILicenseRtf", Value="artifacts/v0.2.0/License.rtf")
node(product, "MediaTemplate", EmbedCab="yes", CompressionLevel="medium")
node(product, "Icon", Id="Studio.ico", SourceFile=str(root / "voiceJibon.ico"))
node(product, "Property", Id="ARPPRODUCTICON", Value="Studio.ico")
local = node(product, "StandardDirectory", Id="LocalAppDataFolder")
programs = node(local, "Directory", Id="BINDIR", Name="Programs")
install = node(programs, "Directory", Id="INSTALLFOLDER", Name="voiceJibon")
feature = node(product, "Feature", Id="Main", Title="voiceJibon", Level="1")
for key in ["ProgramMenuFolder", "DesktopFolder"]:
    node(product, "StandardDirectory", Id=key)


def uid(p):
    return hashlib.sha256(p.relative_to(root).as_posix().encode()).hexdigest()[:32]


def walk(folder, parent):
    files = []
    for p in sorted(folder.iterdir()):
        if p.is_symlink():
            raise ValueError(p)
        if p.is_dir():
            walk(p, node(parent, "Directory", Id="D" + uid(p), Name=p.name))
        else:
            files.append(p)
    name = "C" + uid(folder)
    comp = node(
        parent,
        "Component",
        Id=name,
        Guid=str(uuid.uuid5(uuid.NAMESPACE_URL, "voiceJibon/0.1.0/" + name)),
    )
    node(
        comp,
        "RegistryValue",
        Root="HKCU",
        Key=r"Software\voiceJibon\Components",
        Name=name,
        Value="1",
        Type="integer",
        KeyPath="yes",
    )
    node(comp, "RemoveFolder", Id="R" + name, On="uninstall")
    for p in files:
        node(comp, "File", Id="F" + uid(p), Source=str(p))
    if folder == root:
        for key in ["ProgramMenuFolder", "DesktopFolder"]:
            node(
                comp,
                "Shortcut",
                Id="S" + key,
                Directory=key,
                Name="voiceJibon",
                Target="[INSTALLFOLDER]voiceJibon.exe",
                WorkingDirectory="INSTALLFOLDER",
                Icon="Studio.ico",
            )
    node(feature, "ComponentRef", Id=name)


walk(root, install)
ET.indent(wix)
ET.ElementTree(wix).write(
    "artifacts/v0.2.0/Product.wxs", encoding="utf-8", xml_declaration=True
)
subprocess.run(
    [
        ".local/wix.exe",
        "build",
        "-ext",
        "WixToolset.UI.wixext",
        "-culture",
        "en-US",
        "-arch",
        "x64",
        "-pdbtype",
        "none",
        "artifacts/v0.2.0/Product.wxs",
        "-out",
        "artifacts/v0.2.0/voiceJibon-0.2.0-unsigned-x64.msi",
    ],
    check=True,
)

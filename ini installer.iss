; Inno Setup script for CyberNet Analyzer
; Place this file in the solution root. The build script will call ISCC.exe on it.

[Setup]
AppName=CyberNet Analyzer
AppVersion=1.0
DefaultDirName={pf}\CyberNet Analyzer
DefaultGroupName=CyberNet Analyzer
Compression=lzma
SolidCompression=yes
OutputDir=.
; OutputBaseFilename can be changed as needed
OutputBaseFilename=CyberNetAnalyzerSetup

[Files]
; Application files (publish folder contents)
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; Ensure flags are included (should be inside publish\Assets\Flags already)
Source: "publish\Assets\Flags\*"; DestDir: "{app}\Assets\Flags"; Flags: ignoreversion recursesubdirs createallsubdirs

; GeoIP DBs (if present)
Source: "publish\Assets\GeoIP\GeoLite2-*.mmdb"; DestDir: "{app}\Assets\GeoIP"; Flags: ignoreversion recursesubdirs createallsubdirs

; Install font into Windows fonts (only include if you have redistribution rights)
Source: "publish\Assets\Fonts\AniMe Vision - MB_EN Regular.ttf"; DestDir: "{fonts}"; Flags: onlyifdoesntexist

; Include Npcap installer if present in publish\thirdparty\npcap
Source: "publish\thirdparty\npcap\pcap-setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{group}\CyberNet Analyzer"; Filename: "{app}\CyberNetAnalyzer.exe"

[Run]
; Run Npcap installer (requires elevation). Parameters: adjust per Npcap silent mode if allowed.
Filename: "{tmp}\pcap-setup.exe"; Parameters: "/S"; StatusMsg: "Installing Npcap (administrator rights may be required)"; Flags: runascurrentuser waituntilterminated skipifdoesntexist

; Launch app after install
Filename: "{app}\CyberNetAnalyzer.exe"; Description: "Launch CyberNet Analyzer"; Flags: nowait postinstall skipifsilent
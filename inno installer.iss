[Setup]
AppName=CyberNet Analyzer
AppVersion=1.0
DefaultDirName={pf}\CyberNet Analyzer
DefaultGroupName=CyberNet Analyzer
Compression=lzma
SolidCompression=yes

[Files]
; Application files (publish folder)
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; Flags folder (already copied into publish\Assets\Flags)
Source: "publish\Assets\Flags\*"; DestDir: "{app}\Assets\Flags"; Flags: ignoreversion recursesubdirs createallsubdirs

; Font (only include if you have redistribution rights)
Source: "Assets\Fonts\AniMe Vision - MB_EN Regular.ttf"; DestDir: "{fonts}"; Flags: onlyifdoesntexist

; Optional: include Npcap installer next to the installer and run it (user will be prompted, requires admin)
Source: "thirdparty\npcap\npcap-setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{group}\CyberNet Analyzer"; Filename: "{app}\YourExecutable.exe"

[Run]
; Run Npcap installer silently or interactive depending on vendor docs (ensure you comply with license)
Filename: "{tmp}\pcap-setup.exe"; Parameters: "/S"; StatusMsg: "Installing Npcap (administrator rights may be required)"; Flags: runascurrentuser waituntilterminated skipifdoesntexist

; Launch app after install
Filename: "{app}\YourExecutable.exe"; Description: "Launch CyberNet Analyzer"; Flags: nowait postinstall skipifsilent
[Setup]
AppId={{B83F136E-5E59-490F-9702-7575B40CF1F9}
AppName=Wellbeing
AppVersion={#AppVersion}
AppPublisher=Wellbeing
VersionInfoVersion={#AppVersion}.0
DefaultDirName={localappdata}\Programs\Wellbeing
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\Wellbeing.Desktop.1
SetupMutex=Local\Wellbeing.Setup.1
CloseApplications=no
RestartApplications=no
UsePreviousPrivileges=no
WizardStyle=modern dynamic
SetupIconFile={#AppIcon}
UninstallDisplayIcon={app}\Wellbeing.exe
OutputBaseFilename=Wellbeing-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Manifest}"; DestDir: "{app}"; DestName: "wellbeing-files.list"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Wellbeing"; Filename: "{app}\Wellbeing.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\Wellbeing.exe"; Description: "{cm:LaunchProgram,Wellbeing}"; Flags: postinstall nowait skipifsilent

[Code]
const
  StartupKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  ManifestName = 'wellbeing-files.list';
var
  PreviousFiles: TArrayOfString;

function GetFileAttributes(Name: String): Longword;
  external 'GetFileAttributesW@kernel32.dll stdcall';

function IsOwnedPath(const Root, Relative: String): Boolean;
var
  Path: String;
begin
  Result := False;
  if (Relative = '') or (Pos(':', Relative) <> 0) or (Pos('/', Relative) <> 0) then Exit;
  Path := Root + '\' + Relative;
  if CompareText(ExpandFileName(Path), Path) <> 0 then Exit;
  // Check each ancestor, including {app}, before removing an obsolete file.
  repeat
    if (GetFileAttributes(Path) and $400) <> 0 then Exit;
    if CompareText(Path, Root) = 0 then Break;
    Path := ExtractFileDir(Path);
    if Length(Path) < Length(Root) then Exit;
  until False;
  Result := True;
end;

procedure RemoveObsoleteFiles(const Root: String);
var
  Current: TArrayOfString;
  Names: TStringList;
  I: Integer;
  Relative, Path: String;
begin
  if GetArrayLength(PreviousFiles) = 0 then Exit;
  if not LoadStringsFromFile(Root + '\' + ManifestName, Current) then Exit;
  Names := TStringList.Create;
  try
    Names.Sorted := True;
    for I := 0 to GetArrayLength(Current) - 1 do
      Names.Add(Copy(Current[I], 66, MaxInt));
    for I := 0 to GetArrayLength(PreviousFiles) - 1 do begin
      if Pos(#9, PreviousFiles[I]) <> 65 then Continue;
      Relative := Copy(PreviousFiles[I], 66, MaxInt);
      if (Names.IndexOf(Relative) >= 0) or not IsOwnedPath(Root, Relative) then Continue;
      Path := Root + '\' + Relative;
      if not FileExists(Path) then Continue;
      try
        if CompareText(GetSHA256OfFile(Path), Copy(PreviousFiles[I], 1, 64)) = 0 then begin
          if not DeleteFile(Path) then begin
            Log('Could not remove retired package file: ' + Path);
            Continue;
          end;
          Path := ExtractFileDir(Path);
          while (CompareText(Path, Root) <> 0) and RemoveDir(Path) do
            Path := ExtractFileDir(Path);
        end;
      except
        Log('Could not check retired package file: ' + Path);
      end;
    end;
  finally
    Names.Free;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Root: String;
begin
  Root := ExpandConstant('{app}');
  if CurStep = ssInstall then
    LoadStringsFromFile(Root + '\' + ManifestName, PreviousFiles)
  else if CurStep = ssPostInstall then
    RemoveObsoleteFiles(Root);
end;

function StartsInstalledExe(Command, Exe: String): Boolean;
var
  Boundary: Integer;
begin
  Command := Trim(Command);
  if Pos('"', Command) = 1 then
    Exe := '"' + Exe + '"'
  else if (Pos(' ', Exe) <> 0) or (Pos(#9, Exe) <> 0) then begin
    Result := CompareText(Command, Exe) = 0;
    Exit;
  end;
  Boundary := Length(Exe) + 1;
  Result := (CompareText(Copy(Command, 1, Length(Exe)), Exe) = 0) and
    ((Length(Command) = Length(Exe)) or
    (Copy(Command, Boundary, 1) = ' ') or (Copy(Command, Boundary, 1) = #9));
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep = usPostUninstall then
    if RegQueryStringValue(HKCU, StartupKey, 'Wellbeing', Command) then
      if StartsInstalledExe(Command, ExpandConstant('{app}\Wellbeing.exe')) then
        RegDeleteValue(HKCU, StartupKey, 'Wellbeing');
end;

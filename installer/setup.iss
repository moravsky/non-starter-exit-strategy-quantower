; NonStarterExitStrategy Installer
; Built with Inno Setup -- https://jrsoftware.org/isinfo.php
; Install Inno Setup:
;    winget install JRSoftware.InnoSetup
;
; To compile locally:
;   iscc setup.iss
;
; To compile with a version override:
;   iscc /DMyAppVersion=1.0.0 setup.iss

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#define MyAppName "NonStarterExitStrategy"
#define MyAppPublisher "Structured Trading LLC"
#define MyAppURL "https://github.com/moravsky/non-starter-exit-strategy"
#define StrategySubDir "\Settings\Scripts\Strategies\NonStarterExitStrategy"

[Setup]
AppId={{C4D5E6F7-8A9B-0C1D-2E3F-4A5B6C7D8E9F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
DefaultDirName=C:\Quantower{#StrategySubDir}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\artifacts
OutputBaseFilename=NonStarterExitStrategy-Setup-{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
Uninstallable=no
UsePreviousAppDir=no
DirExistsWarning=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
SelectDirLabel3=This is where the strategy files will be installed.%nIf your Quantower is in a different location, click Browse and navigate to it.
SelectDirBrowseLabel=Click Next to install, or click Browse to choose a different folder.

[Files]
Source: "..\NonStarterExitStrategy\bin\Release\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\NonStarterExitStrategy\bin\Release\*.pdb"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\NonStarterExitStrategy\bin\Release\*.deps.json"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Code]
function IsQuantowerRoot(const Path: string): Boolean;
begin
  Result := DirExists(Path + '\TradingPlatform');
end;

function GetQuantowerPathFromProcess: string;
var
  WbemLocator, WbemServices, WbemObjectSet, WbemObject: Variant;
  ExePath, RootPath: string;
  SlashPos, I: Integer;
begin
  Result := '';
  try
    WbemLocator := CreateOleObject('WbemScripting.SWbemLocator');
    WbemServices := WbemLocator.ConnectServer('', 'root\cimv2');
    WbemObjectSet := WbemServices.ExecQuery(
      'SELECT ExecutablePath FROM Win32_Process WHERE Name = ''Starter.exe'''
    );

    if not VarIsNull(WbemObjectSet) then
    begin
      for I := 0 to WbemObjectSet.Count - 1 do
      begin
        WbemObject := WbemObjectSet.ItemIndex(I);
        if not VarIsNull(WbemObject) then
        begin
          ExePath := WbemObject.ExecutablePath;
          if ExePath <> '' then
          begin
            SlashPos := RPos('\', ExePath);
            if SlashPos > 0 then
              RootPath := Copy(ExePath, 1, SlashPos - 1);
            SlashPos := RPos('\', RootPath);
            if SlashPos > 0 then
              RootPath := Copy(ExePath, 1, SlashPos - 1);
            SlashPos := RPos('\', RootPath);
            if SlashPos > 0 then
              RootPath := Copy(RootPath, 1, SlashPos - 1);

            if IsQuantowerRoot(RootPath) then
            begin
              Result := RootPath;
              Exit;
            end;
          end;
        end;
      end;
    end;
  except
  end;
end;

function DetectQuantowerRoot: string;
begin
  if IsQuantowerRoot('C:\Quantower') then
  begin
    Result := 'C:\Quantower';
    Exit;
  end;

  Result := GetQuantowerPathFromProcess;
  if Result <> '' then
    Exit;

  Result := 'C:\Quantower';
end;

procedure InitializeWizard;
begin
  WizardForm.DirEdit.Text := DetectQuantowerRoot + ExpandConstant('{#StrategySubDir}');
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  SelectedDir, QuantowerRoot: string;
  SuffixPos: Integer;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    SelectedDir := WizardForm.DirEdit.Text;

    SuffixPos := Pos('\Settings\Scripts\Strategies\NonStarterExitStrategy', SelectedDir);
    if SuffixPos > 0 then
      QuantowerRoot := Copy(SelectedDir, 1, SuffixPos - 1)
    else
      QuantowerRoot := SelectedDir;

    if not IsQuantowerRoot(QuantowerRoot) then
    begin
      if MsgBox('No TradingPlatform folder found at:' + #13#10 +
                QuantowerRoot + #13#10#13#10 +
                'This might not be a Quantower installation.' + #13#10 +
                'Continue anyway?',
                mbConfirmation, MB_YESNO) = IDNO then
      begin
        Result := False;
      end;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  DestDir: string;
begin
  if CurStep = ssInstall then
  begin
    DestDir := ExpandConstant('{app}');
    if DirExists(DestDir) then
      DelTree(DestDir, True, True, True);
  end;
end;

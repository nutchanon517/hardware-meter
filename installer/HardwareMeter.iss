; Hardware Meter's installer (ADR-0003). Build it with installer\build.ps1, which publishes the app and passes
; AppVersion and PublishDir; see the README's "Installer" section.

#ifndef AppVersion
  #error Pass the app's version: ISCC /DAppVersion=1.2.3 /DPublishDir=... HardwareMeter.iss
#endif
#ifndef PublishDir
  #error Pass the published app's folder: ISCC /DAppVersion=1.2.3 /DPublishDir=... HardwareMeter.iss
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts\installer"
#endif

#define AppName "Hardware Meter"
#define AppExe "HardwareMeter.exe"
; Must match ScheduledStartupTask.TaskName and SingleInstance's mutex in src\HardwareMeter.App.
#define StartupTaskName "HardwareMeter"
#define AppMutexName "Local\HardwareMeter.SingleInstance"
#define PawnIOPackage "namazso.PawnIO"
#define PawnIODownloadUrl "https://pawnio.eu/"

[Setup]
; Never change AppId: a newer installer finds and upgrades the installed copy by it.
AppId={{6F0C2B7E-3D5A-4C1E-9B8F-2A7D4E6C1B93}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Hardware Meter
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Hardware Meter
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\src\HardwareMeter.App\app.ico
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=HardwareMeter-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; The app runs elevated (ADR-0002) and installing PawnIO needs admin rights anyway.
PrivilegesRequired=admin
; The published app is self-contained win-x64.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
; Asks the user to close a running copy before installing over it or uninstalling it.
AppMutex={#AppMutexName}
; The uninstaller deletes the settings in the installing user's %LOCALAPPDATA% on purpose (ADR-0003).
UsedUserAreasWarning=no

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
; The Start-with-Windows task; it may not exist, so a failure is ignored.
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""{#StartupTaskName}"" /F"; Flags: runhidden; RunOnceId: "DeleteStartupTask"

[UninstallDelete]
; Settings and logs. PawnIO is left installed: other tools may share it (ADR-0003).
Type: filesandordirs; Name: "{localappdata}\HardwareMeter"

[Code]
const
  // winget's "already installed" and "no newer version" results: PawnIO is there, which is all we need.
  WingetPackageAlreadyInstalled = -1978335135; // 0x8A150061
  WingetNoApplicableUpgrade = -1978335189;     // 0x8A15002B

procedure ExplainPawnIO(const Reason: String);
var
  ResultCode: Integer;
begin
  // Also in the setup log (/LOG), since /SUPPRESSMSGBOXES hides the message.
  Log('PawnIO not installed: ' + Reason);
  if SuppressibleMsgBox(Reason + #13#10#13#10 +
    '{#AppName} needs the PawnIO driver to read CPU temperature, clock and power. Without it those ' +
    'Metrics show ' + #$2014 + '; everything else works.' + #13#10#13#10 +
    'Download PawnIO from its official site ({#PawnIODownloadUrl}) and install it. Open the site now?',
    mbInformation, MB_YESNO, IDNO) = IDYES then
    ShellExecAsOriginalUser('open', '{#PawnIODownloadUrl}', '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
end;

procedure InstallPawnIO;
var
  ResultCode: Integer;
begin
  WizardForm.StatusLabel.Caption := 'Installing the PawnIO driver with winget...';
  // Through cmd.exe so winget is found on PATH (it is an app execution alias). "where" tells a missing winget
  // apart from a failed install: cmd /C exits 1 for an unknown command, which winget could return too.
  if not Exec(ExpandConstant('{cmd}'), '/C where /Q winget', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) or
    (ResultCode <> 0) then
    ExplainPawnIO('winget, the Windows Package Manager, is not available on this PC, so Setup could not install the PawnIO driver.')
  else if not Exec(ExpandConstant('{cmd}'),
    '/C winget install --id {#PawnIOPackage} --exact --source winget --silent ' +
    '--accept-package-agreements --accept-source-agreements --disable-interactivity',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    ExplainPawnIO('Setup could not start winget to install the PawnIO driver.')
  else if (ResultCode <> 0) and (ResultCode <> WingetPackageAlreadyInstalled) and
    (ResultCode <> WingetNoApplicableUpgrade) then
    ExplainPawnIO(Format('winget could not install the PawnIO driver (error 0x%.8x).', [ResultCode]));
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    InstallPawnIO;
end;

#ifndef PayloadDir
  #error PayloadDir must point to the staged build
#endif
[Setup]
AppId={{F1F31D27-90B7-4A1D-962A-117C683D10B2}
AppName=VOID Media
AppVersion=1.0.0
AppPublisher=VOID Media
DefaultDirName={localappdata}\Programs\VOID Media
DefaultGroupName=VOID Media
DisableDirPage=no
DisableProgramGroupPage=yes
AllowNoIcons=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#PayloadDir}
OutputBaseFilename=Setup
SetupIconFile=..\Assets\void.ico
UninstallDisplayIcon={app}\VOID.Audio.exe
UninstallFilesDir={app}\App\Uninstall
WizardStyle=modern dark polar includetitlebar hidebevels
WizardSizePercent=135
WizardBackColor=#0B1322
WizardBackImageFile=Artwork\orbit-background.png
WizardImageFile=
WizardSmallImageFile=..\Assets\void-icon.png
DisableWelcomePage=no
DisableFinishedPage=no
WizardResizable=no
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.dll
RestartApplications=no
ChangesAssociations=yes
[Messages]
SetupWindowTitle=VOID Media
WelcomeLabel1=Your media.%nYour universe.
WelcomeLabel2=A home for your music, videos and playlists.%nDesigned to keep you in the moment.%n%nLet's make room for VOID.
SelectDirLabel3=Choose where VOID Media will live.
SelectDirBrowseLabel=Keep the suggested location, or choose your own folder.
SelectTasksLabel2=Make VOID feel at home on your desktop.
ReadyLabel1=Everything is ready.
ReadyLabel2a=Your choices are below. Select Install to bring VOID to your desktop.
InstallingLabel=Bringing your media universe together. This will only take a moment.
FinishedHeadingLabel=Welcome to VOID.
FinishedLabel=You're all set. Your next favorite moment is waiting.%n%nOpen VOID and make it yours.
ButtonNext=Continue
ButtonBack=Back
ButtonInstall=Install VOID
ButtonFinish=Done
[Code]
var
  BrandLabel, FooterLabel, WelcomeTag, FinishTag: TNewStaticText;

procedure InitializeWizard;
begin
  WizardForm.Font.Name := 'Segoe UI';
  WizardForm.WelcomeLabel1.SetBounds(ScaleX(34), ScaleY(83), ScaleX(340), ScaleY(112));
  WizardForm.WelcomeLabel1.Font.Size := 30;
  WizardForm.WelcomeLabel1.Font.Style := [fsBold];
  WizardForm.WelcomeLabel2.SetBounds(ScaleX(36), ScaleY(195), ScaleX(350), ScaleY(135));
  WizardForm.WelcomeLabel2.Font.Size := 10;
  WizardForm.FinishedHeadingLabel.SetBounds(ScaleX(34), ScaleY(90), ScaleX(360), ScaleY(95));
  WizardForm.FinishedHeadingLabel.Font.Size := 28;
  WizardForm.FinishedLabel.SetBounds(ScaleX(36), ScaleY(205), ScaleX(330), ScaleY(105));
  WizardForm.FinishedLabel.Font.Size := 11;
  WizardForm.RunList.Left := ScaleX(36);
  WizardForm.RunList.Top := ScaleY(320);
  WizardForm.RunList.Width := ScaleX(300);
  { The built-in page heading clips against this custom wizard header. The
    tailored page question below it already provides a clear, readable title. }
  WizardForm.PageNameLabel.Visible := False;
  BrandLabel := TNewStaticText.Create(WizardForm);
  BrandLabel.Parent := WizardForm.WelcomePage;
  BrandLabel.SetBounds(ScaleX(36), ScaleY(35), ScaleX(300), ScaleY(24));
  BrandLabel.Caption := 'V O I D   /   M E D I A';
  BrandLabel.Font.Size := 11;
  BrandLabel.Font.Style := [fsBold];
  WelcomeTag := TNewStaticText.Create(WizardForm);
  WelcomeTag.Parent := WizardForm.WelcomePage;
  WelcomeTag.SetBounds(ScaleX(36), ScaleY(350), ScaleX(320), ScaleY(25));
  WelcomeTag.Caption := 'MUSIC     /     VIDEO     /     YOUR COLLECTION';
  WelcomeTag.Font.Size := 8;
  FinishTag := TNewStaticText.Create(WizardForm);
  FinishTag.Parent := WizardForm.FinishedPage;
  FinishTag.SetBounds(ScaleX(36), ScaleY(35), ScaleX(300), ScaleY(24));
  FinishTag.Caption := 'V O I D   /   M E D I A';
  FinishTag.Font.Size := 11;
  FinishTag.Font.Style := [fsBold];
  FooterLabel := TNewStaticText.Create(WizardForm);
  FooterLabel.Parent := WizardForm;
  FooterLabel.SetBounds(ScaleX(24), WizardForm.NextButton.Top + ScaleY(6), ScaleX(280), ScaleY(18));
  FooterLabel.Font.Size := 9;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  case CurPageID of
    wpWelcome: FooterLabel.Caption := 'VOID MEDIA  /  SETUP';
    wpSelectDir: FooterLabel.Caption := '01  /  LOCATION';
    wpSelectTasks: FooterLabel.Caption := '02  /  PERSONALIZE';
    wpReady: FooterLabel.Caption := '03  /  READY TO INSTALL';
    wpInstalling: FooterLabel.Caption := '04  /  INSTALLING';
    wpFinished: FooterLabel.Caption := 'READY TO PLAY';
  end;
end;
[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "{#PayloadDir}\VOID.Audio.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\App\*"; DestDir: "{app}\App"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\VOID Media"; Filename: "{app}\VOID.Audio.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\VOID Media"; Filename: "{app}\VOID.Audio.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\VOID.Audio.exe"; Description: "Launch VOID Media"; Flags: nowait postinstall skipifsilent

[Registry]
Root: HKCU; Subkey: "Software\Classes\VOIDMedia.File"; ValueType: string; ValueData: "VOID Media file"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\VOIDMedia.File\DefaultIcon"; ValueType: string; ValueData: "{app}\VOID.Audio.exe,0"
Root: HKCU; Subkey: "Software\Classes\VOIDMedia.File\shell\open\command"; ValueType: string; ValueData: """{app}\VOID.Audio.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "VOID Media"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\shell\open\command"; ValueType: string; ValueData: """{app}\VOID.Audio.exe"" ""%1"""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "VOID Media"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\VOID Media\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Play music and videos with VOID Media"
Root: HKCU; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "VOID Media"; ValueData: "Software\VOID Media\Capabilities"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\.3g2\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".3g2"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".3g2"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.3gp\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".3gp"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".3gp"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.a52\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".a52"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".a52"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.aac\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".aac"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".aac"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.ac3\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".ac3"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ac3"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.aif\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".aif"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".aif"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.aiff\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".aiff"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".aiff"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.alac\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".alac"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".alac"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.amr\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".amr"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".amr"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.ape\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".ape"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ape"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.asf\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".asf"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".asf"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.au\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".au"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".au"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.avi\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".avi"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".avi"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.divx\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".divx"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".divx"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.dts\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".dts"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".dts"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.flac\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".flac"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".flac"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.flv\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".flv"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".flv"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.m2ts\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".m2ts"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m2ts"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.m2v\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".m2v"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m2v"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.m4a\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".m4a"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m4a"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.m4v\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".m4v"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m4v"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mka\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mka"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mka"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mkv\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mkv"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mkv"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mov\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mov"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mov"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mp2\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mp2"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp2"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mp3\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mp3"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp3"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mp4\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mp4"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp4"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mpeg\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mpeg"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpeg"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mpg\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mpg"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpg"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.mts\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".mts"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mts"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.ogg\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".ogg"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ogg"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.ogv\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".ogv"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ogv"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.opus\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".opus"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".opus"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.rm\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".rm"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rm"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.rmvb\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".rmvb"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rmvb"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.ts\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".ts"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ts"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.vob\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".vob"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".vob"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.wav\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".wav"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wav"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.webm\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".webm"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".webm"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.wma\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".wma"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wma"; ValueData: "VOIDMedia.File"
Root: HKCU; Subkey: "Software\Classes\.wmv\OpenWithProgids"; ValueType: none; ValueName: "VOIDMedia.File"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\Applications\VOID.Audio.exe\SupportedTypes"; ValueType: string; ValueName: ".wmv"; ValueData: ""
Root: HKCU; Subkey: "Software\VOID Media\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wmv"; ValueData: "VOIDMedia.File"
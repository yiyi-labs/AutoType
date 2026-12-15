#define AppName "自动输入助手"
#define AppVersion "1.1.0"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{7C1B6E0A-4D2F-4B8E-9A53-2E6F0C9D41A7}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\AutoTyper
DisableProgramGroupPage=yes
DisableWelcomePage=no
DisableDirPage=no
; Installs for the current user only, so no administrator rights are needed.
PrivilegesRequired=lowest
CloseApplications=force
OutputDir=..
OutputBaseFilename=AutoTyper-Setup
SetupIconFile=..\assets\app.ico
WizardSmallImageFile=..\assets\app.png
UninstallDisplayIcon={app}\AutoTyper.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "zh"; MessagesFile: "compiler:Default.isl"

; Inno Setup ships no Chinese translation, so the texts the wizard shows are overridden here.
[Messages]
SetupAppTitle=安装
SetupWindowTitle=安装 - %1
UninstallAppTitle=卸载
UninstallAppFullTitle=卸载 %1
InformationTitle=提示
ConfirmTitle=确认
ErrorTitle=错误
ButtonBack=< 上一步
ButtonNext=下一步 >
ButtonInstall=安装
ButtonOK=确定
ButtonCancel=取消
ButtonYes=是
ButtonNo=否
ButtonFinish=完成
ButtonBrowse=浏览...
ButtonNewFolder=新建文件夹
ClickNext=点“下一步”继续，点“取消”退出安装。
BrowseDialogTitle=选择文件夹
BrowseDialogLabel=请选择一个文件夹，然后点“确定”。
NewFolderName=新建文件夹
WelcomeLabel1=欢迎安装 [name]
WelcomeLabel2=将把 [name/ver] 安装到你的电脑。
WizardSelectDir=选择安装位置
SelectDirDesc=把 [name] 安装到哪里？
SelectDirLabel3=[name] 将安装到下面的文件夹。
SelectDirBrowseLabel=点“下一步”继续。要换位置请点“浏览”。
DiskSpaceMBLabel=至少需要 [mb] MB 可用空间。
WizardSelectTasks=附加选项
SelectTasksDesc=还需要做什么？
SelectTasksLabel2=勾选需要的选项，然后点“下一步”。
WizardReady=准备安装
ReadyLabel1=即将开始安装 [name]。
ReadyLabel2a=点“安装”开始，点“上一步”修改设置。
ReadyLabel2b=点“安装”开始。
ReadyMemoDir=安装位置：
ReadyMemoTasks=附加选项：
WizardPreparing=正在准备
PreparingDesc=正在准备安装 [name]。
ApplicationsFound=下列程序正在占用文件，需要先关闭。
ApplicationsFound2=下列程序正在占用文件，需要先关闭。安装完成后会尝试重新打开。
CloseApplications=自动关闭这些程序
DontCloseApplications=不关闭
StatusClosingApplications=正在关闭程序...
WizardInstalling=正在安装
InstallingLabel=正在安装 [name]，请稍候。
StatusExtractFiles=正在解压文件...
StatusCreateIcons=正在创建快捷方式...
FinishedHeadingLabel=[name] 安装完成
FinishedLabelNoIcons=[name] 已经安装到你的电脑上。
FinishedLabel=[name] 已经安装到你的电脑上，可以从快捷方式启动。
ClickFinish=点“完成”退出安装。
ExitSetupTitle=退出安装
ExitSetupMessage=安装还没有完成，确定要退出吗？
ConfirmUninstall=确定要卸载 %1 吗？
WizardUninstalling=正在卸载
StatusUninstalling=正在卸载 %1...
UninstalledAll=%1 已经卸载。
UninstalledMost=%1 已经卸载，个别文件需要手动删除。

[CustomMessages]
CreateDesktopIcon=创建桌面快捷方式
AdditionalIcons=快捷方式：
LaunchProgram=运行 %1

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"
Name: "startup"; Description: "开机自动启动（在右下角常驻）"; Flags: unchecked

[Files]
Source: "..\dist\AutoTyper.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\AutoTyper.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\AutoTyper.exe"; Tasks: desktopicon

[Registry]
; Removed on uninstall even when the switch was turned on later from the tray menu.
Root: HKCU; Subkey: "{#RunKey}"; ValueType: none; ValueName: "AutoTyper"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "AutoTyper"; ValueData: """{app}\AutoTyper.exe"" --tray"; Tasks: startup

[Run]
Filename: "{app}\AutoTyper.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; The program lives in the tray, so end it before its file is removed.
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im AutoTyper.exe"; Flags: runhidden; RunOnceId: "quit"

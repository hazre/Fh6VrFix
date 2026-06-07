using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using Microsoft.Win32;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

const string RegistrySubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 2483190";
var ver = Assembly.GetEntryAssembly()!.GetName().Version!;
var Version = $"{ver.Major}.{ver.Minor}.{ver.Build}";
var Author = Assembly.GetEntryAssembly()!.GetCustomAttribute<AssemblyCompanyAttribute>()!.Company;

var gamePath = new ObservableValue<string>("");
var folderStatusText = new ObservableValue<string>("");
var regStatusText = new ObservableValue<string>("Checking\u2026");
var logText = new ObservableValue<string>("");
var canInstall = new ObservableValue<bool>(false);
var canRemove = new ObservableValue<bool>(false);
var installButtonText = new ObservableValue<string>("Install");

Label folderStatusLabel = null!;
Label regStatusLabel = null!;

void Log(string msg)
{
    logText.Value += $"[{DateTime.Now:HH:mm:ss}] {msg}\r\n";
}

void CheckRegistry()
{
    try
    {
        using var key = Registry.LocalMachine.OpenSubKey(RegistrySubKey);
        if (key is not null)
        {
            var loc = key.GetValue("InstallLocation") as string ?? "";
            regStatusText.Value = $"Entry exists - {loc}";
            regStatusLabel.Foreground = Color.Green;
            canRemove.Value = true;
            installButtonText.Value = "Force Install";

            var exe = Path.Combine(loc, "forzahorizon6.exe");
            if (File.Exists(exe))
            {
                gamePath.Value = exe;
                ValidateFolder();
            }
        }
        else
        {
            regStatusText.Value = "Not installed";
            regStatusLabel.Foreground = Color.Gray;
            canRemove.Value = false;
            installButtonText.Value = "Install";
        }
    }
    catch
    {
        regStatusText.Value = "Could not read registry";
        regStatusLabel.Foreground = Color.Orange;
        canRemove.Value = false;
        installButtonText.Value = "Install";
    }
}

void ValidateFolder()
{
    var path = gamePath.Value;
    if (File.Exists(path) && Path.GetFileName(path).Equals("forzahorizon6.exe", StringComparison.OrdinalIgnoreCase))
    {
        folderStatusText.Value = "forzahorizon6.exe selected";
        folderStatusLabel.Foreground = Color.Green;
        canInstall.Value = true;
    }
    else
    {
        folderStatusText.Value = "Select forzahorizon6.exe";
        folderStatusLabel.Foreground = Color.Red;
        canInstall.Value = false;
    }
}

void BrowseClicked()
{
    var dialog = new OpenFileDialog
    {
        Title = "Select forzahorizon6.exe",
        InitialDirectory = Path.GetDirectoryName(gamePath.Value),
        Filter = "forzahorizon6.exe|forzahorizon6.exe|All files (*.*)|*.*",
    };

    if (dialog.OpenDialog())
    {
        if (dialog.FileName is { } path)
        {
            gamePath.Value = path;
            ValidateFolder();
        }
    }
}

void InstallClicked()
{
    var file = gamePath.Value;
    var dir = Path.GetDirectoryName(file);
    if (!File.Exists(file) || !Path.GetFileName(file).Equals("forzahorizon6.exe", StringComparison.OrdinalIgnoreCase))
    {
        Log("Cannot install: forzahorizon6.exe not found.");
        return;
    }

    Log($"Target registry key: HKLM\\{RegistrySubKey}");
    Log($"Install location: {dir}");

    try
    {
        using var key = Registry.LocalMachine.OpenSubKey(RegistrySubKey, writable: true)
            ?? Registry.LocalMachine.CreateSubKey(RegistrySubKey, writable: true);

        key.SetValue("DisplayName", "Forza Horizon 6");
        Log("  DisplayName = \"Forza Horizon 6\"");

        key.SetValue("HelpLink", "https://help.steampowered.com/");
        Log("  HelpLink = \"https://help.steampowered.com/\"");

        key.SetValue("InstallLocation", dir ?? "");
        Log($"  InstallLocation = \"{dir}\"");

        key.SetValue("Publisher", "Xbox Game Studios");
        Log("  Publisher = \"Xbox Game Studios\"");

        key.SetValue("URLInfoAbout", "https://forza.net");
        Log("  URLInfoAbout = \"https://forza.net\"");

        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        Log("  NoRepair = 1 (DWORD)");

        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        Log("  NoModify = 1 (DWORD)");

        Log("Registry written successfully.");
        _ = MessageBox.NotifyAsync(
            "Registry entry created.\n\nNow run fh6vr.exe, then launch Forza Horizon 6 normally.\nThe mod will auto-hook into the game.\n\nDo NOT use the \u201cLaunch Forza Horizon 6 (Steam) in VR\u201d\noption in fh6vr.exe, that will not work.",
            PromptIconKind.Success);
    }
    catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException)
    {
        Log("Access denied - run this program as Administrator.");
        _ = MessageBox.NotifyAsync("Access denied. Right-click the program and select \u201cRun as administrator\u201d to modify the registry.", PromptIconKind.Error);
    }
    catch (Exception ex)
    {
        Log($"Error writing registry: {ex.Message}");
        _ = MessageBox.NotifyAsync($"Failed to write registry: {ex.Message}", PromptIconKind.Error);
    }

    CheckRegistry();
}

void RemoveClicked()
{
    Log($"Removing registry key: HKLM\\{RegistrySubKey}");

    try
    {
        Registry.LocalMachine.DeleteSubKeyTree(RegistrySubKey, throwOnMissingSubKey: false);
        Log("Registry entry removed.");
        _ = MessageBox.NotifyAsync("Forza Horizon 6 registry entry has been removed.", PromptIconKind.Info);
    }
    catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException)
    {
        Log("Access denied - run this program as Administrator.");
        _ = MessageBox.NotifyAsync("Access denied. Right-click the program and select \u201cRun as administrator\u201d to modify the registry.", PromptIconKind.Error);
    }
    catch (Exception ex)
    {
        Log($"Error removing registry: {ex.Message}");
        _ = MessageBox.NotifyAsync($"Failed to remove registry: {ex.Message}", PromptIconKind.Error);
    }

    CheckRegistry();
}

var window = new Window()
    .Title($"FH6 VR mod fix - v{Version}")
    .FitContentHeight(540, 600)
    .Content(
        new TabControl()
            .Tab("Main",
                new StackPanel()
                    .Orientation(Orientation.Vertical)
                    .Spacing(4)
                    .Margin(12, 10, 12, 0)
                    .Children(
                        new Label()
                            .Text("Forza Horizon 6 - NALULUNA VR mod non-steam fix")
                            .FontSize(16)
                            .Bold(),
                        new Label()
                            .Text($"by {Author}")
                            .FontSize(12)
                            .Foreground(Color.Gray)
                            .Margin(0, 0, 0, 2),
                        new Label()
                            .Text("Creates a Steam uninstall registry entry so the NALULUNA VR mod can detect Forza Horizon 6 on non-Steam installs.")
                            .FontSize(12)
                            .TextWrapping(TextWrapping.Wrap),
                        new Label()
                            .Text("Does NOT support the Xbox Game Pass / Microsoft Store version.")
                            .FontSize(11)
                            .Foreground(Color.Orange)
                            .Margin(0, 0, 0, 4),
                        new Label()
                            .Text("Game executable:")
                            .FontSize(11),
                        new DockPanel()
                            .LastChildFill(true)
                            .Children(
                                new Button()
                                    .Content("Browse\u2026")
                                    .OnClick(() => BrowseClicked())
                                    .DockRight(),
                                new TextBox()
                                    .BindText(gamePath)
                                    .Placeholder("Path to forzahorizon6.exe or browse\u2026")
                                    .Margin(0, 0, 6, 0)
                                    .OnTextChanged(_ => ValidateFolder())
                            ),
                        folderStatusLabel = new Label()
                            .BindText(folderStatusText)
                            .FontSize(10)
                            .Margin(0, 0, 0, 8),
                        new GroupBox()
                            .Header("Registry status")
                            .Content(
                                regStatusLabel = new Label()
                                    .BindText(regStatusText)
                                    .FontSize(11)
                            ),
                        new StackPanel()
                            .Orientation(Orientation.Horizontal)
                            .Spacing(6)
                            .Margin(0, 6, 0, 0)
                            .Children(
                                new Button()
                                    .BindContent(installButtonText)
                                    .OnClick(() => InstallClicked())
                                    .BindIsEnabled(canInstall),
                                new Button()
                                    .Content("Uninstall")
                                    .OnClick(() => RemoveClicked())
                                    .BindIsEnabled(canRemove)
                            )
                    )
            )
            .Tab("Logs",
                new MultiLineTextBox()
                    .BindText(logText)
                    .IsReadOnly(true)
                    .Margin(8)
            )
    );

CheckRegistry();

if (OperatingSystem.IsWindows())
{
    Win32Platform.Register();
    GdiBackend.Register();
    ThemeManager.Default = ThemeVariant.Dark;
}
else
{
    throw new PlatformNotSupportedException("Unsupported OS.");
}

Application.Run(window);

public class OpenFileDialog
{
    [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private sealed class OpenFileName
    {
        public int structSize;
        public IntPtr dlgOwner;
        public IntPtr instance;
        public string? filter;
        public string? customFilter;
        public int maxCustFilter;
        public int filterIndex;
        public IntPtr file;
        public int maxFile;
        public string? fileTitle;
        public int maxFileTitle;
        public string? initialDir;
        public string? title;
        public int flags;
        public short fileOffset;
        public short fileExtension;
        public string? defExt;
        public IntPtr custData;
        public IntPtr hook;
        public string? templateName;
        public IntPtr reservedPtr;
        public int reservedInt;
        public int flagsEx;
    }

    private enum OpenFileNameFlags
    {
        OFN_HIDEREADONLY = 0x4,
        OFN_FORCESHOWHIDDEN = 0x10000000,
        OFN_ALLOWMULTISELECT = 0x200,
        OFN_EXPLORER = 0x80000,
        OFN_PATHMUSTEXIST = 0x800
    }

    public string Title { get; set; } = "Open a file...";
    public bool Multiselect { get; set; }
    public string? InitialDirectory { get; set; }
    public string Filter { get; set; } = "All files(*.*)\0\0";
    public bool ShowHidden { get; set; }
    public bool Success { get; private set; }
    public string[]? Files { get; private set; }
    public string? FileName => Files is { Length: > 0 } ? Files[0] : null;

    public bool OpenDialog()
    {
        var thread = new Thread(ShowOpenFileDialog);
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return Success;
    }

    private void ShowOpenFileDialog()
    {
        const int MAX_FILE_LENGTH = 2048;

        Success = false;
        Files = null;

        var ofn = new OpenFileName
        {
            structSize = Marshal.SizeOf<OpenFileName>(),
            filter = Filter?.Replace("|", "\0") + "\0",
            fileTitle = new string(new char[MAX_FILE_LENGTH]),
            maxFileTitle = MAX_FILE_LENGTH,
            initialDir = InitialDirectory,
            title = Title,
            flags = (int)(OpenFileNameFlags.OFN_HIDEREADONLY | OpenFileNameFlags.OFN_EXPLORER | OpenFileNameFlags.OFN_PATHMUSTEXIST),
        };

        ofn.file = Marshal.AllocHGlobal(MAX_FILE_LENGTH * Marshal.SystemDefaultCharSize);
        ofn.maxFile = MAX_FILE_LENGTH;

        for (int i = 0; i < MAX_FILE_LENGTH * Marshal.SystemDefaultCharSize; i++)
            Marshal.WriteByte(ofn.file, i, 0);

        if (ShowHidden)
            ofn.flags |= (int)OpenFileNameFlags.OFN_FORCESHOWHIDDEN;

        if (Multiselect)
            ofn.flags |= (int)OpenFileNameFlags.OFN_ALLOWMULTISELECT;

        Success = GetOpenFileName(ofn);

        if (Success)
        {
            var filePointer = ofn.file;
            long pointer = (long)filePointer;
            var file = Marshal.PtrToStringAuto(filePointer);
            var strList = new List<string>();

            while (file is { Length: > 0 })
            {
                strList.Add(file);
                pointer += file.Length * Marshal.SystemDefaultCharSize + Marshal.SystemDefaultCharSize;
                filePointer = (IntPtr)pointer;
                file = Marshal.PtrToStringAuto(filePointer);
            }

            if (strList.Count > 1)
            {
                Files = new string[strList.Count - 1];
                for (int i = 1; i < strList.Count; i++)
                    Files[i - 1] = Path.Combine(strList[0], strList[i]);
            }
            else
            {
                Files = strList.ToArray();
            }
        }

        Marshal.FreeHGlobal(ofn.file);
    }
}

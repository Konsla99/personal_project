using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PcLauncher.App.Services;

public sealed class WindowsShellService : IWindowsShellService
{
    private const uint ShgfiIcon = 0x000000100;
    private const uint ShgfiLargeIcon = 0x000000000;
    private const uint ShgfiUseFileAttributes = 0x000000010;
    private const uint FileAttributeNormal = 0x00000080;
    private const uint FileAttributeDirectory = 0x00000010;
    private const uint CoInitMultithreaded = 0x0;
    private const int RpcEChangedMode = unchecked((int)0x80010106);

    private readonly ConcurrentDictionary<string, ImageSource> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    public async Task<ImageSource?> GetIconAsync(
        string targetPath,
        bool isFolder,
        CancellationToken cancellationToken = default)
    {
        if (_iconCache.TryGetValue(targetPath, out var cached))
        {
            return cached;
        }

        var icon = await Task.Run(() => GetIconCore(targetPath, isFolder), cancellationToken);
        if (icon is not null)
        {
            _iconCache.TryAdd(targetPath, icon);
        }

        return icon;
    }

    public void Open(string targetPath)
    {
        var localPath = LocalPathValidator.NormalizeLocalPath(targetPath);
        if (!File.Exists(localPath) && !Directory.Exists(localPath))
        {
            throw new FileNotFoundException("등록한 항목을 찾을 수 없습니다.", localPath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = localPath,
            UseShellExecute = true
        });
    }

    public void ShowInExplorer(string targetPath)
    {
        var localPath = LocalPathValidator.NormalizeLocalPath(targetPath);
        if (!File.Exists(localPath))
        {
            throw new FileNotFoundException("위치를 열 파일을 찾을 수 없습니다.", localPath);
        }

        Process.Start(CreateExplorerStartInfo(localPath));
    }

    internal static ProcessStartInfo CreateExplorerStartInfo(string localPath) => new("explorer.exe")
    {
        UseShellExecute = true,
        Arguments = $"/select,\"{localPath}\""
    };

    private static ImageSource? GetIconCore(string targetPath, bool isFolder)
    {
        var initializeResult = CoInitializeEx(IntPtr.Zero, CoInitMultithreaded);
        var shouldUninitialize = initializeResult >= 0;
        if (initializeResult < 0 && initializeResult != RpcEChangedMode)
        {
            Marshal.ThrowExceptionForHR(initializeResult);
        }

        try
        {
            var attributes = isFolder ? FileAttributeDirectory : FileAttributeNormal;
            var flags = ShgfiIcon | ShgfiLargeIcon;
            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                flags |= ShgfiUseFileAttributes;
            }

            var fileInfo = new ShellFileInfo();
            var result = SHGetFileInfo(
                targetPath,
                attributes,
                ref fileInfo,
                (uint)Marshal.SizeOf<ShellFileInfo>(),
                flags);

            if (result == IntPtr.Zero || fileInfo.IconHandle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var bitmap = Imaging.CreateBitmapSourceFromHIcon(
                    fileInfo.IconHandle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromWidthAndHeight(48, 48));
                bitmap.Freeze();
                return bitmap;
            }
            finally
            {
                DestroyIcon(fileInfo.IconHandle);
            }
        }
        finally
        {
            if (shouldUninitialize)
            {
                CoUninitialize();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public IntPtr IconHandle;
        public int IconIndex;
        public uint Attributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SHGetFileInfo(
        string path,
        uint fileAttributes,
        ref ShellFileInfo fileInfo,
        uint fileInfoSize,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr iconHandle);

    [DllImport("ole32.dll", PreserveSig = true)]
    private static extern int CoInitializeEx(IntPtr reserved, uint coInit);

    [DllImport("ole32.dll")]
    private static extern void CoUninitialize();
}

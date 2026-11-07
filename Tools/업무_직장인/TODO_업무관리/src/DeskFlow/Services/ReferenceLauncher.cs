using System.Diagnostics;
using System.IO;
using DeskFlow.Models;

namespace DeskFlow.Services;

public static class ReferenceLauncher
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bat", ".cmd", ".com", ".exe", ".hta", ".js", ".jse", ".lnk", ".msi", ".msp",
        ".ps1", ".psm1", ".reg", ".scr", ".vbe", ".vbs", ".wsf", ".wsh"
    };

    public static void Open(TaskReference reference)
    {
        if (reference.Kind == TaskReferenceKind.Web)
        {
            if (!Uri.TryCreate(reference.Location, UriKind.Absolute, out var uri)
                || uri.Scheme is not ("http" or "https"))
                throw new InvalidOperationException("웹 링크에는 http 또는 https 주소만 사용할 수 있습니다.");

            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            return;
        }

        var exists = reference.Kind == TaskReferenceKind.File
            ? File.Exists(reference.Location)
            : Directory.Exists(reference.Location);
        if (!exists)
            throw new FileNotFoundException("연결한 경로를 찾을 수 없습니다. 다시 연결해 주세요.", reference.Location);
        if (reference.Kind == TaskReferenceKind.File && ExecutableExtensions.Contains(Path.GetExtension(reference.Location)))
            throw new InvalidOperationException("명령·스크립트·실행 파일은 Tavlo에서 열지 않습니다.");

        Process.Start(new ProcessStartInfo(reference.Location) { UseShellExecute = true });
    }
}

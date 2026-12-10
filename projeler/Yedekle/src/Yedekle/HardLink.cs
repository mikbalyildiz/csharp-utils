using System.Runtime.InteropServices;

namespace Yedekle;

/// <summary>Creates hard links through the native file system API.</summary>
public static partial class HardLink
{
    /// <summary>Tries to create <paramref name="linkPath"/> as a hard link to <paramref name="existingPath"/>.</summary>
    /// <returns><c>false</c> when the platform or file system does not allow it.</returns>
    public static bool TryCreate(string existingPath, string linkPath)
    {
        try
        {
            return OperatingSystem.IsWindows()
                ? CreateHardLinkW(linkPath, existingPath, IntPtr.Zero)
                : link(existingPath, linkPath) == 0;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport("libc", SetLastError = true)]
    private static extern int link(string oldpath, string newpath);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateHardLinkW(string lpFileName, string lpExistingFileName, IntPtr lpSecurityAttributes);
}

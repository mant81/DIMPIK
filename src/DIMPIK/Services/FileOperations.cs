using System.Runtime.CompilerServices;

namespace DIMPIK.Services;

internal static class FileOperations
{
    // Path.IsPathRooted also accepts drive-relative and current-drive paths.
    public static bool IsFullyQualified(string path)
    {
        static bool Separator(char c) => c is '/' or '\\';
        return path.Length >= 2 && Separator(path[0]) && Separator(path[1]) ||
               path.Length >= 3 && path[0] is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') &&
               path[1] == ':' && Separator(path[2]);
    }

    public static void Commit(string temporary, string destination)
    {
        if (File.Exists(destination)) File.Replace(temporary, destination, null);
        else File.Move(temporary, destination);
    }

    public static void ReadExactly(Stream stream, byte[] buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int count = stream.Read(buffer, offset, buffer.Length - offset);
            if (count == 0) throw new InvalidDataException(UiText.FileTruncated);
            offset += count;
        }
    }

    // Keep the plaintext wipe observable to the Framework JIT.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public static void ZeroMemory(byte[] buffer) => Array.Clear(buffer, 0, buffer.Length);
}

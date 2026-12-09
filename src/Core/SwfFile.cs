using System;
using System.IO;

namespace SwfToExe.Core
{
    public enum SwfCompression
    {
        None,
        Zlib,
        Lzma
    }

    public sealed class SwfInfo
    {
        public string Path;
        public SwfCompression Compression;
        public int Version;
        public uint DeclaredLength;
        public long FileLength;

        public bool DeclaredLengthMatches
        {
            get { return Compression != SwfCompression.None || DeclaredLength == (ulong)FileLength; }
        }
    }

    public static class SwfFile
    {
        public static SwfInfo Inspect(string path)
        {
            if (!PathUtil.FileExists(path))
                throw new AppError("err.fileMissing", path);

            try
            {
                using (FileStream fs = new FileStream(PathUtil.Extended(path), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    long length = fs.Length;
                    if (length < 8)
                        throw new AppError("err.swfTooShort", path);

                    byte[] header = new byte[8];
                    int got = 0;
                    while (got < 8)
                    {
                        int n = fs.Read(header, got, 8 - got);
                        if (n <= 0) break;
                        got += n;
                    }
                    if (got < 8)
                        throw new AppError("err.swfTooShort", path);

                    SwfCompression compression;
                    if (header[0] == (byte)'F' && header[1] == (byte)'W' && header[2] == (byte)'S')
                        compression = SwfCompression.None;
                    else if (header[0] == (byte)'C' && header[1] == (byte)'W' && header[2] == (byte)'S')
                        compression = SwfCompression.Zlib;
                    else if (header[0] == (byte)'Z' && header[1] == (byte)'W' && header[2] == (byte)'S')
                        compression = SwfCompression.Lzma;
                    else
                        throw new AppError("err.notSwf", path);

                    uint declared = (uint)(header[4] | (header[5] << 8) | (header[6] << 16) | (header[7] << 24));
                    if (declared < 8)
                        throw new AppError("err.notSwf", path);

                    SwfInfo info = new SwfInfo();
                    info.Path = path;
                    info.Compression = compression;
                    info.Version = header[3];
                    info.DeclaredLength = declared;
                    info.FileLength = length;
                    return info;
                }
            }
            catch (AppError)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AppError("err.readFailed", ex, path);
            }
        }
    }
}

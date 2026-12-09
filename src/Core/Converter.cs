using System;
using System.IO;
using System.Threading;

namespace SwfToExe.Core
{
    public static class Converter
    {
        // Flash 独立播放器的内嵌影片尾标：magic + u32 影片长度
        public const uint TrailerMagic = 0xFA123456;
        public const int BufferSize = 1024 * 1024;

        public static long ConvertFile(string swfPath, string stubPath, string targetPath, Action<long> progress, CancellationToken token)
        {
            swfPath = PathUtil.Clean(swfPath);
            stubPath = PathUtil.Clean(stubPath);
            targetPath = PathUtil.Clean(targetPath);

            if (!PathUtil.FileExists(stubPath))
                throw new AppError("err.stubMissing", stubPath);

            SwfInfo info = SwfFile.Inspect(swfPath);
            if ((ulong)info.FileLength > uint.MaxValue)
                throw new AppError("err.swfTooLarge", swfPath);

            if (string.IsNullOrEmpty(targetPath))
                throw new AppError("err.invalidPath", targetPath);

            if (PathUtil.FileExists(targetPath))
            {
                // 提前判断文件是否被占用，给出比“写入失败”更明确的原因
                try
                {
                    using (new FileStream(PathUtil.Extended(targetPath), FileMode.Open, FileAccess.Read, FileShare.None)) { }
                }
                catch (IOException)
                {
                    throw new AppError("err.targetLocked", targetPath);
                }
                catch (UnauthorizedAccessException)
                {
                    throw new AppError("err.targetLocked", targetPath);
                }
            }

            string targetDir = PathUtil.DirectoryOf(targetPath);
            PathUtil.EnsureDirectory(targetDir);

            string tempPath = targetPath + ".tmp-" + Guid.NewGuid().ToString("N");
            long written = 0;
            try
            {
                using (FileStream dst = new FileStream(PathUtil.Extended(tempPath), FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, FileOptions.SequentialScan))
                {
                    using (FileStream stub = new FileStream(PathUtil.Extended(stubPath), FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan))
                    {
                        CopyStream(stub, dst, ref written, progress, token);
                    }

                    using (FileStream swf = new FileStream(PathUtil.Extended(swfPath), FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan))
                    {
                        CopyStream(swf, dst, ref written, progress, token);
                    }

                    byte[] trailer = new byte[8];
                    WriteUInt32(trailer, 0, TrailerMagic);
                    WriteUInt32(trailer, 4, (uint)info.FileLength);
                    dst.Write(trailer, 0, trailer.Length);
                    written += trailer.Length;
                    if (progress != null) progress(written);

                    dst.Flush(true);
                }

                token.ThrowIfCancellationRequested();

                if (PathUtil.FileExists(targetPath))
                {
                    try
                    {
                        File.Replace(PathUtil.Extended(tempPath), PathUtil.Extended(targetPath), null, true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(PathUtil.Extended(targetPath));
                        File.Move(PathUtil.Extended(tempPath), PathUtil.Extended(targetPath));
                    }
                }
                else
                {
                    File.Move(PathUtil.Extended(tempPath), PathUtil.Extended(targetPath));
                }

                return written;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (AppError)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AppError("err.writeFailed", ex, targetPath);
            }
            finally
            {
                try
                {
                    if (PathUtil.FileExists(tempPath))
                        File.Delete(PathUtil.Extended(tempPath));
                }
                catch
                {
                    // 临时文件清理失败不覆盖原始错误
                }
            }
        }

        public static string DefaultTarget(string swfPath, string outputDir)
        {
            string name = PathUtil.FileNameWithoutExtension(swfPath);
            return PathUtil.Combine(PathUtil.NormalizeDirectory(outputDir), name + ".exe");
        }

        private static void CopyStream(Stream source, Stream target, ref long written, Action<long> progress, CancellationToken token)
        {
            byte[] buffer = new byte[BufferSize];
            while (true)
            {
                token.ThrowIfCancellationRequested();
                int read = source.Read(buffer, 0, buffer.Length);
                if (read <= 0) break;
                target.Write(buffer, 0, read);
                written += read;
                if (progress != null) progress(written);
            }
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }

    public static class Naming
    {
        public static string NextAvailable(string targetPath)
        {
            string dir = PathUtil.DirectoryOf(targetPath);
            string name = PathUtil.FileNameWithoutExtension(targetPath);
            for (int i = 2; i < 10000; i++)
            {
                string candidate = PathUtil.Combine(dir, name + " (" + i + ").exe");
                if (!PathUtil.FileExists(candidate)) return candidate;
            }
            throw new AppError("err.writeFailed", null, targetPath);
        }
    }
}

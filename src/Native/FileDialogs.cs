using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SwfToExe.Native
{
    // Vista+ IFileOpenDialog / IFileSaveDialog 的最小封装，替换旧式 OpenFileDialog
    internal static class FileDialogs
    {
        private const uint FOS_OVERWRITEPROMPT = 0x00000002;
        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint FOS_ALLOWMULTISELECT = 0x00000200;
        private const uint FOS_PATHMUSTEXIST = 0x00000800;
        private const uint FOS_FILEMUSTEXIST = 0x00001000;
        private const uint FOS_NOCHANGEDIR = 0x00000008;

        private const int SIGDN_FILESYSPATH = unchecked((int)0x80058000);
        private const int HR_CANCELLED = unchecked((int)0x800704C7);

        private static readonly Guid ClsidFileOpenDialog = new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7");
        private static readonly Guid ClsidFileSaveDialog = new Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B");

        public static string[] OpenFiles(IntPtr owner, string title, string filterName, string filterSpec, string initialDir)
        {
            object instance = Create(ClsidFileOpenDialog, typeof(IFileOpenDialog));
            IFileOpenDialog dialog = (IFileOpenDialog)instance;
            try
            {
                uint options;
                dialog.GetOptions(out options);
                options |= FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST | FOS_FILEMUSTEXIST | FOS_ALLOWMULTISELECT | FOS_NOCHANGEDIR;
                dialog.SetOptions(options);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel(L.T("btn.ok"));
                IfNotBlank(filterName, delegate { dialog.SetFileTypes(1, new COMDLG_FILTERSPEC[] { new COMDLG_FILTERSPEC { Name = filterName, Spec = filterSpec } }); });
                TrySetFolder(dialog, initialDir);

                int hr = dialog.Show(owner);
                if (hr == HR_CANCELLED) return null;
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);

                IShellItemArray results;
                dialog.GetResults(out results);
                try
                {
                    uint count;
                    results.GetCount(out count);
                    List<string> files = new List<string>();
                    for (uint i = 0; i < count; i++)
                    {
                        IShellItem item;
                        results.GetItemAt(i, out item);
                        try
                        {
                            string path = GetPath(item);
                            if (!string.IsNullOrEmpty(path)) files.Add(path);
                        }
                        finally { Marshal.ReleaseComObject(item); }
                    }
                    return files.ToArray();
                }
                finally { Marshal.ReleaseComObject(results); }
            }
            finally { Marshal.ReleaseComObject(instance); }
        }

        public static string OpenFolder(IntPtr owner, string title, string initialDir)
        {
            object instance = Create(ClsidFileOpenDialog, typeof(IFileDialog));
            IFileDialog dialog = (IFileDialog)instance;
            try
            {
                uint options;
                dialog.GetOptions(out options);
                options |= FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST | FOS_NOCHANGEDIR;
                dialog.SetOptions(options);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel(L.T("btn.ok"));
                TrySetFolder(dialog, initialDir);

                int hr = dialog.Show(owner);
                if (hr == HR_CANCELLED) return null;
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);

                IShellItem item;
                dialog.GetResult(out item);
                try { return GetPath(item); }
                finally { Marshal.ReleaseComObject(item); }
            }
            finally { Marshal.ReleaseComObject(instance); }
        }

        public static string SaveFile(IntPtr owner, string title, string filterName, string filterSpec, string defaultExtension, string initialDir, string fileName)
        {
            object instance = Create(ClsidFileSaveDialog, typeof(IFileDialog));
            IFileDialog dialog = (IFileDialog)instance;
            try
            {
                uint options;
                dialog.GetOptions(out options);
                options |= FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST | FOS_OVERWRITEPROMPT | FOS_NOCHANGEDIR;
                dialog.SetOptions(options);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel(L.T("btn.ok"));
                dialog.SetDefaultExtension(defaultExtension);
                IfNotBlank(filterName, delegate { dialog.SetFileTypes(1, new COMDLG_FILTERSPEC[] { new COMDLG_FILTERSPEC { Name = filterName, Spec = filterSpec } }); });
                IfNotBlank(fileName, delegate { dialog.SetFileName(fileName); });
                TrySetFolder(dialog, initialDir);

                int hr = dialog.Show(owner);
                if (hr == HR_CANCELLED) return null;
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);

                IShellItem item;
                dialog.GetResult(out item);
                try { return GetPath(item); }
                finally { Marshal.ReleaseComObject(item); }
            }
            finally { Marshal.ReleaseComObject(instance); }
        }

        private static void IfNotBlank(string value, Action action)
        {
            if (!string.IsNullOrEmpty(value)) action();
        }

        private static object Create(Guid clsid, Type interfaceType)
        {
            Guid iid = interfaceType.GUID;
            object instance;
            int hr = CoCreateInstance(ref clsid, IntPtr.Zero, 1, ref iid, out instance);
            if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            return instance;
        }

        private static void TrySetFolder(IFileDialog dialog, string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            try
            {
                IShellItem folder;
                Guid iid = typeof(IShellItem).GUID;
                SHCreateItemFromParsingName(dir, IntPtr.Zero, ref iid, out folder);
                if (folder == null) return;
                try { dialog.SetFolder(folder); }
                finally { Marshal.ReleaseComObject(folder); }
            }
            catch
            {
                // 目录不存在时忽略，保持对话框默认位置
            }
        }

        private static string GetPath(IShellItem item)
        {
            string path;
            item.GetDisplayName(SIGDN_FILESYSPATH, out path);
            return path;
        }

        [DllImport("ole32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int CoCreateInstance(ref Guid rclsid, IntPtr pUnkOuter, uint dwClsContext, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(string pszPath, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem ppv);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct COMDLG_FILTERSPEC
        {
            [MarshalAs(UnmanagedType.LPWStr)]
            public string Name;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string Spec;
        }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialog
        {
            [PreserveSig]
            int Show(IntPtr parent);

            void SetFileTypes(uint cFileTypes, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] COMDLG_FILTERSPEC[] rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
        }

        [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog : IFileDialog
        {
            void GetResults(out IShellItemArray ppenum);
            void GetSelectedItems(out IShellItemArray ppsai);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(int sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemArray
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppvOut);
            void GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);
            void GetPropertyDescriptionList(IntPtr keyType, ref Guid riid, out IntPtr ppv);
            void GetAttributes(int attribFlags, uint sfgaoMask, out uint psfgaoAttribs);
            void GetCount(out uint pdwNumItems);
            void GetItemAt(uint dwIndex, out IShellItem ppsi);
            void EnumItems(out IntPtr ppenumShellItems);
        }
    }
}

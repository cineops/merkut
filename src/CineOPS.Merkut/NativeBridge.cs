using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CineOPS.Merkut
{
    internal static class NativeBridge
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        internal delegate void NativeEventCallback(IntPtr jsonUtf8);

        private static NativeEventCallback _pinnedCallback;

        static NativeBridge()
        {
            NativeLibrary.SetDllImportResolver(typeof(NativeBridge).Assembly, ResolveLibrary);
        }

        private static IntPtr ResolveLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (!string.Equals(libraryName, "merkut_core.dll", StringComparison.OrdinalIgnoreCase))
                return IntPtr.Zero;

            IntPtr handle;
            if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out handle))
                return handle;

            string baseCandidate = Path.Combine(AppContext.BaseDirectory, "merkut_core.dll");
            if (File.Exists(baseCandidate) && NativeLibrary.TryLoad(baseCandidate, out handle))
                return handle;

            string procPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(procPath))
            {
                string exeDirCandidate = Path.Combine(Path.GetDirectoryName(procPath) ?? "", "merkut_core.dll");
                if (File.Exists(exeDirCandidate) && NativeLibrary.TryLoad(exeDirCandidate, out handle))
                    return handle;
            }

            return IntPtr.Zero;
        }

        [DllImport("merkut_core.dll", EntryPoint = "mk_init", CallingConvention = CallingConvention.StdCall)]
        private static extern void mk_init(IntPtr callbackPtr, IntPtr initialArgsUtf8);

        [DllImport("merkut_core.dll", EntryPoint = "mk_call", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr mk_call(IntPtr requestUtf8);

        [DllImport("merkut_core.dll", EntryPoint = "mk_get_asset", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr mk_get_asset(IntPtr nameUtf8, out int outLen);

        [DllImport("merkut_core.dll", EntryPoint = "mk_free", CallingConvention = CallingConvention.StdCall)]
        private static extern void mk_free(IntPtr ptr);

        public static void Initialize(Action<string> onEventJson, string initialArgsJson)
        {
            _pinnedCallback = ptr =>
            {
                if (ptr == IntPtr.Zero || onEventJson == null) return;
                string json = Marshal.PtrToStringUTF8(ptr);
                if (!string.IsNullOrEmpty(json))
                    onEventJson(json);
            };

            IntPtr fnPtr = Marshal.GetFunctionPointerForDelegate(_pinnedCallback);
            IntPtr argsPtr = Marshal.StringToCoTaskMemUTF8(initialArgsJson ?? "[]");
            try
            {
                mk_init(fnPtr, argsPtr);
            }
            finally
            {
                Marshal.FreeCoTaskMem(argsPtr);
            }
        }

        public static string Call(string requestJson)
        {
            IntPtr reqPtr = Marshal.StringToCoTaskMemUTF8(requestJson ?? "{}");
            IntPtr respPtr = IntPtr.Zero;
            try
            {
                respPtr = mk_call(reqPtr);
                return respPtr != IntPtr.Zero ? (Marshal.PtrToStringUTF8(respPtr) ?? "{}") : "{}";
            }
            finally
            {
                Marshal.FreeCoTaskMem(reqPtr);
                if (respPtr != IntPtr.Zero)
                    mk_free(respPtr);
            }
        }

        public static byte[] GetAssetBytes(string assetName)
        {
            IntPtr namePtr = Marshal.StringToCoTaskMemUTF8(assetName ?? "");
            IntPtr bufPtr = IntPtr.Zero;
            try
            {
                int len;
                bufPtr = mk_get_asset(namePtr, out len);
                if (bufPtr == IntPtr.Zero || len <= 0)
                    return null;

                byte[] result = new byte[len];
                Marshal.Copy(bufPtr, result, 0, len);
                return result;
            }
            finally
            {
                Marshal.FreeCoTaskMem(namePtr);
                if (bufPtr != IntPtr.Zero)
                    mk_free(bufPtr);
            }
        }
    }
}

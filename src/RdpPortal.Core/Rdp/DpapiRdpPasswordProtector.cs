using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace RdpPortal.Core.Rdp;

[SupportedOSPlatform("windows")]
public sealed partial class DpapiRdpPasswordProtector : IRdpPasswordProtector {
    private const int CryptProtectUiForbidden = 0x1;

    public string Protect(string password) {
        var plain = Encoding.Unicode.GetBytes(password);
        var dataIn = default(DataBlob);
        var dataOut = default(DataBlob);
        try {
            dataIn = Allocate(plain);
            var success = CryptProtectData(
                ref dataIn,
                "psw",
                IntPtr.Zero,
                IntPtr.Zero,
                IntPtr.Zero,
                CryptProtectUiForbidden,
                ref dataOut);
            if (!success) {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CryptProtectData failed.");
            }

            var cipher = new byte[dataOut.cbData];
            Marshal.Copy(dataOut.pbData, cipher, 0, dataOut.cbData);
            return Convert.ToHexString(cipher);
        } finally {
            Free(dataIn);
            Free(dataOut);
        }
    }

    private static DataBlob Allocate(byte[] data) {
        var blob = new DataBlob {
            cbData = data.Length,
            pbData = Marshal.AllocHGlobal(data.Length),
        };
        if (blob.pbData == IntPtr.Zero) {
            throw new InvalidOperationException("Unable to allocate buffer for BLOB data.");
        }

        Marshal.Copy(data, 0, blob.pbData, data.Length);
        return blob;
    }

    private static void Free(DataBlob blob) {
        if (blob.pbData != IntPtr.Zero) {
            Marshal.FreeHGlobal(blob.pbData);
        }
    }

    [LibraryImport("crypt32.dll", EntryPoint = "CryptProtectData", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptProtectData(
        ref DataBlob pDataIn,
        string szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        ref DataBlob pDataOut);

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob {
        public int cbData;
        public IntPtr pbData;
    }
}

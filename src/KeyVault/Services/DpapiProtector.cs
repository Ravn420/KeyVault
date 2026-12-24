using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace KeyVault.Services;

internal static class DpapiProtector
{
    private const uint UiForbidden = 0x1;

    public static byte[] Protect(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0)
        {
            throw new ArgumentException("Data cannot be empty.", nameof(data));
        }

        IntPtr inputBuffer = Marshal.AllocHGlobal(data.Length);
        try
        {
            Marshal.Copy(data, 0, inputBuffer, data.Length);
            var input = new DataBlob { cbData = data.Length, pbData = inputBuffer };
            if (!CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out var output))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not protect the data.");
            }

            try
            {
                return CopyOutput(output);
            }
            finally
            {
                if (output.pbData != IntPtr.Zero)
                {
                    LocalFree(output.pbData);
                }
            }
        }
        finally
        {
            FreeSensitive(inputBuffer, data.Length);
        }
    }

    public static byte[] Unprotect(byte[] encryptedData)
    {
        ArgumentNullException.ThrowIfNull(encryptedData);
        if (encryptedData.Length == 0)
        {
            throw new ArgumentException("Encrypted data cannot be empty.", nameof(encryptedData));
        }

        IntPtr inputBuffer = Marshal.AllocHGlobal(encryptedData.Length);
        try
        {
            Marshal.Copy(encryptedData, 0, inputBuffer, encryptedData.Length);
            var input = new DataBlob { cbData = encryptedData.Length, pbData = inputBuffer };
            if (!CryptUnprotectData(ref input, out var description, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out var output))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not unprotect the data.");
            }

            try
            {
                return CopyOutput(output);
            }
            finally
            {
                if (description != IntPtr.Zero)
                {
                    LocalFree(description);
                }

                if (output.pbData != IntPtr.Zero)
                {
                    LocalFree(output.pbData);
                }
            }
        }
        finally
        {
            FreeSensitive(inputBuffer, encryptedData.Length);
        }
    }

    private static byte[] CopyOutput(DataBlob output)
    {
        if (output.pbData == IntPtr.Zero || output.cbData <= 0)
        {
            throw new InvalidOperationException("Windows returned empty protected data.");
        }

        var result = new byte[output.cbData];
        Marshal.Copy(output.pbData, result, 0, result.Length);
        return result;
    }

    private static void FreeSensitive(IntPtr buffer, int length)
    {
        if (buffer == IntPtr.Zero)
        {
            return;
        }

        for (int i = 0; i < length; i++)
        {
            Marshal.WriteByte(buffer, i, 0);
        }

        Marshal.FreeHGlobal(buffer);
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(
        ref DataBlob pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        uint dwFlags,
        out DataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(
        ref DataBlob pDataIn,
        out IntPtr ppDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        uint dwFlags,
        out DataBlob pDataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int cbData;
        public IntPtr pbData;
    }
}

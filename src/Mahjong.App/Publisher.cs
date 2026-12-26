using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Mahjong.App;

internal static class Publisher
{
    static readonly string? Pin = typeof(Publisher).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .SingleOrDefault(a=>a.Key=="PublisherSha256")?.Value;
    public static bool Configured => Pin?.Length==64;

    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct FileInfo
    {
        public uint Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string Path;
        public IntPtr Handle, Subject;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TrustData
    {
        public uint Size;
        public IntPtr Callback, Client;
        public uint UI, Revocation, Choice;
        public IntPtr File;
        public uint Action;
        public IntPtr State, URL;
        public uint Flags, Context;
        public IntPtr Settings;
    }
    [DllImport("wintrust.dll",ExactSpelling=true)]
    static extern int WinVerifyTrust(IntPtr window,ref Guid action,ref TrustData data);

    public static bool Valid(string path)
    {
        if (!Configured) return false;
        var action=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
        var file=new FileInfo{Size=(uint)Marshal.SizeOf<FileInfo>(),Path=path};
        var ptr=Marshal.AllocHGlobal((int)file.Size);
        Marshal.StructureToPtr(file,ptr,false);
        try
        {
            var data=new TrustData{Size=(uint)Marshal.SizeOf<TrustData>(),UI=2,Revocation=1,Choice=1,File=ptr};
            if(WinVerifyTrust(new IntPtr(-1),ref action,ref data)!=0)return false;
            // This API reads embedded PE signatures. X509CertificateLoader expects a standalone certificate.
#pragma warning disable SYSLIB0057
            using var cert=X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            return string.Equals(cert.GetCertHashString(HashAlgorithmName.SHA256),Pin,StringComparison.OrdinalIgnoreCase);
        }
        catch(CryptographicException){return false;}
        finally {Marshal.DestroyStructure<FileInfo>(ptr);Marshal.FreeHGlobal(ptr);}
    }
}
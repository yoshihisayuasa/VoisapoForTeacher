// Mac ビルドでだけ使うが、Editor でもコンパイルして壊れたらすぐ気づけるようにする
// （Editor では MicrophonePermissionFactory が別の実装を返すので、生成はされない）。
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using System;
using System.Runtime.InteropServices;

namespace Assets.Scripts.Infrastructure
{
    /// <summary>
    /// macOS のマイクの許可。AVCaptureDevice の authorizationStatusForMediaType: に問い合わせる。
    /// Unity の Permission.HasUserAuthorizedPermission は、macOS では未許可でも true を返すという報告があるため使わない。
    /// ネイティブプラグインを作らずに済むよう、Objective-C のランタイムを直接呼ぶ。
    /// </summary>
    public sealed class MacMicrophonePermission : IMicrophonePermission
    {
        private const string ObjcLibrary = "/usr/lib/libobjc.dylib";
        private const string SystemLibrary = "/usr/lib/libSystem.dylib";
        private const string AVFoundationPath = "/System/Library/Frameworks/AVFoundation.framework/AVFoundation";
        private const int LoadLazily = 1;

        // AVMediaTypeAudio の中身
        private const string AudioMediaType = "soun";

        // AVAuthorizationStatus の値
        private const long NotDetermined = 0;
        private const long Restricted = 1;
        private const long Denied = 2;

        public MacMicrophonePermission()
        {
            // 読み込まれていないと AVCaptureDevice クラスが見つからない
            dlopen(AVFoundationPath, LoadLazily);
        }

        public bool IsDenied => QueryStatus() is Restricted or Denied;

        public bool IsUndetermined => QueryStatus() == NotDetermined;

        // 答えは途中で変わるので、覚えずに毎回問い合わせる
        private static long QueryStatus()
        {
            IntPtr mediaType = SendString(
                objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), AudioMediaType);
            return SendForStatus(
                objc_getClass("AVCaptureDevice"), sel_registerName("authorizationStatusForMediaType:"), mediaType)
                .ToInt64();
        }

        [DllImport(SystemLibrary)]
        private static extern IntPtr dlopen([MarshalAs(UnmanagedType.LPStr)] string path, int mode);

        [DllImport(ObjcLibrary)]
        private static extern IntPtr objc_getClass([MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport(ObjcLibrary)]
        private static extern IntPtr sel_registerName([MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport(ObjcLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendString(
            IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.LPStr)] string argument);

        [DllImport(ObjcLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendForStatus(IntPtr receiver, IntPtr selector, IntPtr argument);
    }
}
#endif

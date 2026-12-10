using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace LogMapping;

// 앱 내 자동 업데이트 봉인 해제 (Unknown 프로그램 공통 규격 v1, 생성기: 00_Company/update-unlock/unlock_code.py).
// PC 번호 = base32(SHA-256("unknown8563-pc-v1:" + MachineGuid 소문자)[:10]) 16자.
// 해제 코드 = 오너 비밀 열쇠로 "unknown8563-update-unlock-v1:" + PC 번호에 한 ECDSA P-256 서명(r||s) base32 103자.
// 코드는 %LOCALAPPDATA%\unknown8563\update-unlock.txt 하나를 모든 프로그램이 같이 읽는다(PC당 코드 하나).
internal static class UpdateUnlock
{
    // 검증 열쇠(공개 열쇠, X||Y). 비밀 열쇠는 오너 PC에만 있다.
    private const string PublicKey = "bW8nvV4ypx2Q4AzsQwQ5BtgEcUqgJDmLyAhJQIGC19B9pkmB7hdM9QIdJG0Mltonr615voGWJPAQJd6vL+z7Wg==";
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    public static string CodeFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "unknown8563", "update-unlock.txt");

    public static string PcNumber() => PcNumber(MachineId());

    public static string PcNumber(string machineId) =>
        Base32(SHA256.HashData(Encoding.UTF8.GetBytes("unknown8563-pc-v1:" + machineId.Trim().ToLowerInvariant()))[..10]);

    public static string Grouped(string text, int size) =>
        string.Join("-", Enumerable.Range(0, (text.Length + size - 1) / size).Select(i => text.Substring(i * size, Math.Min(size, text.Length - i * size))));

    private static string MachineId()
    {
        using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
        return key?.GetValue("MachineGuid") as string ?? throw new InvalidOperationException("이 PC의 기기 번호를 읽을 수 없습니다.");
    }

    public static bool Verify(string pc, string code, string publicKey = PublicKey)
    {
        byte[] sig;
        try { sig = FromBase32(code); } catch (FormatException) { return false; }
        if (sig.Length != 64) return false;
        var q = Convert.FromBase64String(publicKey);
        using var ecdsa = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = q[..32], Y = q[32..] } });
        return ecdsa.VerifyData(Encoding.ASCII.GetBytes("unknown8563-update-unlock-v1:" + pc), sig, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    public static bool IsUnlocked()
    {
        try { return File.Exists(CodeFile) && Verify(PcNumber(), File.ReadAllText(CodeFile)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    // 맞는 코드만 저장한다. 틀리면 기존 파일을 건드리지 않는다.
    public static bool TryUnlock(string code)
    {
        if (!Verify(PcNumber(), code)) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(CodeFile)!);
        AtomicStorage.Write(CodeFile, Grouped(Clean(code), 5));
        return true;
    }

    private static string Clean(string text) => new(text.ToUpperInvariant().Where(c => Alphabet.Contains(c)).ToArray());

    private static string Base32(byte[] data)
    {
        var sb = new StringBuilder(); int buffer = 0, bits = 0;
        foreach (var b in data) { buffer = (buffer << 8) | b; bits += 8; while (bits >= 5) { sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]); bits -= 5; } }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    private static byte[] FromBase32(string text)
    {
        var clean = Clean(text);
        var bytes = new byte[clean.Length * 5 / 8]; int buffer = 0, bits = 0, n = 0;
        foreach (var c in clean) { buffer = (buffer << 5) | Alphabet.IndexOf(c); bits += 5; if (bits >= 8) { if (n < bytes.Length) bytes[n++] = (byte)(buffer >> (bits - 8)); bits -= 8; } }
        if (clean.Length == 0 || n != bytes.Length) throw new FormatException();
        return bytes;
    }
}

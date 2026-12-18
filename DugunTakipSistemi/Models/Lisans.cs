using System.Security.Cryptography;
using System.Text;
using System.Globalization;
namespace DugunTakipSistemi.Models;

public static class Lisans
{
    public static bool Gerekli {
        get {
#if DEBUG
            return false;
#else
            return true;
#endif
        }
    }
    const string ImzaAnahtari="MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAzSKeAKb/6ORp+TTAzTD8Q9pv7eiggKP6gzCTbsHS5mo20PQIK7xXJoaKrUQQ8Oehn4Mdi/dK6WSgEBPmizFEJvUvLCJ9RV7hXYWQUZd4YxnvqkpD9+SfzoOCp8kgnL1HvFRgGt5OXsaMZy11vV9zeZEbeSQk04g3BtbX49Kb6/DBaKrOstYds6MhQWJNbt8x8XxZmliy1TWmVz3mhqgGjJijuEEQ0yTuEwTcNk2te0BhXs6AUwGw/KvfhMdcP/cMUzPwJA+wYxoHR9tLwwB1KcnfeAQ6aTrpa8fqH3c2Ox+VIibgXvv5EW9Qc2q5pczdj0bJHmZt8ohlDP58qWEX4czGGymgMAtHw1kECVROWCIUj/8tV1yHznKOEwMEDxkvO+eWhH3mAvKPOtExI5nJq6jb+MHd6PZx/1P/zTxNQxjM1X9xJvscgLt9wo1kmA4B1vb6WoL+B3FdY42HjMfWdEd/USz8We3ZRpVfyIymV1E7Lo4DJljHzNGatOkvgOhxAgMBAAE=";
    static readonly string Konum=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DugunTakipSistemi","studyo.lic");
    public static string Cihaz
    {
        get {
            var guid=OperatingSystem.IsWindows()?Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography","MachineGuid",null)?.ToString():null;
            if(string.IsNullOrWhiteSpace(guid))return "";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("GokcePrime/1/"+guid)))[..24];
        }
    }
    public static DateTime? Dogrula(string? kod,string cihaz)
    {
        if(string.IsNullOrWhiteSpace(kod)||kod.Length>1024||cihaz.Length!=24)return null;
        var p=kod.Trim().Split('.');
        if(p.Length!=4 || p[0]!="GP1" || p[1]!=cihaz || !DateTime.TryParseExact(p[2],"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var tarih))return null;
        try{
            using var rsa=RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(ImzaAnahtari),out _);
            var data=Encoding.UTF8.GetBytes(string.Join(".",p,0,3));
            return rsa.VerifyData(data,Convert.FromBase64String(p[3]),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1)?tarih:null;
        }catch(Exception e)when(e is CryptographicException or FormatException){return null;}
    }
    public static DateTime? Bitis=>File.Exists(Konum)?Dogrula(File.ReadAllText(Konum),Cihaz):null;
    public static bool Aktif=>!Gerekli || Bitis>=DateTime.Today;
    public static bool Kur(string? kod)
    {
        if(!(Dogrula(kod,Cihaz)>=DateTime.Today))return false;
        Directory.CreateDirectory(Path.GetDirectoryName(Konum)!);
        File.WriteAllText(Konum,kod!.Trim());return true;
    }
}

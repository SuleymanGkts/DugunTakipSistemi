using System.Security.Cryptography;
namespace DugunTakipSistemi.Models;

// Windows hesabı için sabit hedef. Başka bir diske aynı harf verilirse kimlik doğrulanana kadar kopyalama yapılmaz.
public static class Harici
{
    static string Ayar=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DugunTakipSistemi","external.txt");
    static string Durum=>Ayar+".status";
    public static string Bilgi=>!File.Exists(Ayar)?"Kapalı":File.Exists(Durum)?File.ReadAllText(Durum):"İlk kopya bekleniyor";
    public static string[] Diskler()=>DriveInfo.GetDrives().Where(d=>d.IsReady && d.DriveType is DriveType.Fixed or DriveType.Removable &&
        !string.Equals(d.Name,Path.GetPathRoot(Ayar),StringComparison.OrdinalIgnoreCase)).Select(d=>d.Name).ToArray();

    public static void Sec(string? disk)
    {
        if(disk==null){File.Delete(Ayar);return;}
        if(!Diskler().Contains(disk))throw new IOException();
        var folder=Path.Combine(disk,"GokceYedek",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var token=Guid.NewGuid().ToString("N");
        File.WriteAllText(Path.Combine(folder,".hedef"),token);
        File.WriteAllLines(Ayar,[folder,token]);
        File.WriteAllText(Durum,"İlk kopya bekleniyor");
    }

    public static async Task Kopyala(FileInfo source,string folder,string token)
    {
        if(!Directory.Exists(folder) || (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0 ||
            File.ReadAllText(Path.Combine(folder,".hedef"))!=token)throw new IOException("Hedef diski kontrol edin.");
        var target=Path.Combine(folder,source.Name);
        var part=target+".part";
        if(!File.Exists(target))File.Copy(source.FullName,part,true);
        await using(var a=source.OpenRead())
        await using(var b=File.OpenRead(File.Exists(target)?target:part))
        {
            var first = await SHA256.HashDataAsync(a);
            var second = await SHA256.HashDataAsync(b);
            if(!CryptographicOperations.FixedTimeEquals(first,second))
                throw new IOException("Yedek doğrulanamadı.");
        }
        if(!File.Exists(target))File.Move(part,target);
        File.WriteAllText(target+".20261215175137_StudyoAkisi","verified");
    }
    public static async Task Dene(List<FileInfo> liste)
    {
        if(!File.Exists(Ayar))return;
        try{
            var lines=File.ReadAllLines(Ayar);
            if(lines.Length!=2)throw new IOException();
            var source=liste.FirstOrDefault(x=>File.Exists(x.FullName+".20261215175137_StudyoAkisi"));
            if(source==null)throw new IOException();
            await Kopyala(source,lines[0],lines[1]);
            File.WriteAllText(Durum,$"Doğrulandı · {source.LastWriteTime:dd.MM.yyyy HH:mm} · {lines[0]}");
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or ArgumentException){
            File.WriteAllText(Durum,"Harici yedek bekliyor. Seçili diski ve boş alanı kontrol edin.");
        }
    }
}

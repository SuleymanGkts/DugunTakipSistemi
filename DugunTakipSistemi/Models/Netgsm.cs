using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
namespace DugunTakipSistemi.Models;

public record SmsHesap(string Kod,string Sifre,string Baslik);
public sealed class SmsAyar(IDataProtectionProvider keys)
{
    readonly IDataProtector protector=keys.CreateProtector("Gokce.Sms.v1");
    readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DugunTakipSistemi","sms.dat");
    public SmsHesap? Oku()
    {
        if(!File.Exists(file))return null;
        try{return JsonSerializer.Deserialize<SmsHesap>(protector.Unprotect(File.ReadAllText(file)));}
        catch(System.Security.Cryptography.CryptographicException){return null;}
    }
    public void Yaz(SmsHesap? h)
    {
        if(h==null){File.Delete(file);return;}
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file,protector.Protect(JsonSerializer.Serialize(h)));
    }
}
public sealed class Netgsm(HttpClient client)
{
    public static string? Telefon(string? value)
    {
        var n=new string((value??"").Where(char.IsAsciiDigit).ToArray());
        if(n.Length==12 && n.StartsWith("90"))n=n[2..];
        if(n.Length==11 && n.StartsWith('0'))n=n[1..];
        return n.Length==10 && n.StartsWith('5') && !n.StartsWith("50000000")?n:null;
    }
    public static string Whatsapp(string telefon,string text)=>"https://wa.me/90"+telefon+"?text="+Uri.EscapeDataString(text);
    public async Task<(string durum,string? gorev)> Gonder(SmsHesap hesap,string telefon,string mesaj)
    {
        using var req=new HttpRequestMessage(HttpMethod.Post,"https://api.netgsm.com.tr/sms/rest/v2/send");
        req.Headers.Authorization=new AuthenticationHeaderValue("Basic",Convert.ToBase64String(Encoding.UTF8.GetBytes(hesap.Kod+":"+hesap.Sifre)));
        req.Content=JsonContent.Create(new {msgheader=hesap.Baslik,messages=new[]{new {no=telefon,msg=mesaj}},encoding="TR"});
        try{
            using var res=await client.SendAsync(req);
            if(res.IsSuccessStatusCode){
                using var json=JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var root=json.RootElement;
                if(root.ValueKind==JsonValueKind.Object && root.TryGetProperty("code",out var value)){
                    var code=value.ToString();
                    if(code is "00" or "01" or "02")
                        return ("Sağlayıcı kabul etti",root.TryGetProperty("jobid",out var job)?job.ToString():null);
                    if(code.Length is >0 and <=5 && code.All(char.IsAsciiDigit))return ("Reddedildi · "+code,null);
                }
            }else if((int)res.StatusCode is 400 or 401 or 403)return ("Reddedildi · HTTP "+(int)res.StatusCode,null);
        }catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException or IOException){}
        return ("Sonuç belirsiz · tekrar göndermeden Netgsm panelini kontrol edin",null);
    }
}

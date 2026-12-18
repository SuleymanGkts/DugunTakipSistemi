namespace DugunTakipSistemi.Models;

// One application process serves the studio. Each fresh process starts a new version.
public static class CanliKayit
{
    private sealed class Durum
    {
        public string Kod {get;} = Guid.NewGuid().ToString("N");
        public TaskCompletionSource Uyandirma {get;} = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
    private static Durum simdi=new();
    public static string Kod => Volatile.Read(ref simdi).Kod;

    public static void Bildir() => Interlocked.Exchange(ref simdi,new Durum()).Uyandirma.TrySetResult();

    public static async Task<string> Bekle(string? bilinen,CancellationToken iptal)
    {
        var durum=Volatile.Read(ref simdi);
        if(bilinen==durum.Kod)
        {
            // İstek kapanınca yalnızca bu istemcinin beklemesi sona erer.
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            var zamanlayici = Task.Delay(TimeSpan.FromSeconds(22), sure.Token);
            await Task.WhenAny(durum.Uyandirma.Task, zamanlayici);
            sure.Cancel();
        }
        return Kod;
    }
}

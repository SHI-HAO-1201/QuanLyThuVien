using HDT_v2.Models;

namespace HDT_v2.Services;

public sealed class DailyBackupService(LibraryStore store, IWebHostEnvironment environment, ILogger<DailyBackupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now=DateTime.Now;var next=new DateTime(now.Year,now.Month,now.Day,2,0,0);if(next<=now)next=next.AddDays(1);
            try { await Task.Delay(next-now,stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            try
            {
                var folder=Path.Combine(environment.ContentRootPath,"App_Data","backups");Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,$"SGU-auto-{DateTime.Now:yyyyMMdd-HHmmss}.json");File.WriteAllBytes(file,store.ExportSnapshot());store.Log("Hệ thống","Sao lưu tự động " + Path.GetFileName(file));
                var old=Directory.EnumerateFiles(folder,"*.json").Select(x=>new FileInfo(x)).OrderByDescending(x=>x.CreationTimeUtc).Skip(30).ToList();foreach(var item in old)item.Delete();
            }
            catch(Exception ex) { logger.LogError(ex,"Lỗi khi sao lưu thư viện tự động"); }
        }
    }
}

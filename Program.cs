using System;
using System.IO;
using System.Linq;

class Program
{
    static void Main()
    {
        Console.WriteLine("請輸入目標資料夾路徑:");
        string targetPath = Console.ReadLine()?.Trim() ?? "";

        if (!Directory.Exists(targetPath))
        {
            Console.WriteLine("錯誤：資料夾不存在！");
            return;
        }

        Console.WriteLine("請輸入檔案大小限制 (MB):");
        if (!double.TryParse(Console.ReadLine(), out double sizeLimitMb) || sizeLimitMb <= 0)
        {
            Console.WriteLine("錯誤：請輸入有效的數字！");
            return;
        }

        long sizeLimitBytes = (long)(sizeLimitMb * 1024 * 1024);

        string overRoot = Path.Combine(targetPath, "over");
        string logFile = Path.Combine(targetPath, "log.txt");

        using StreamWriter log = new StreamWriter(logFile, append: true)
        {
            AutoFlush = true
        };

        log.WriteLine("========== 搬移作業開始: " + DateTime.Now + " ==========");

        Console.WriteLine("\n開始遞迴檢查資料夾...\n");

        int movedFolderCount = 0;

        // 找出所有資料夾（遞迴）
        foreach (string folder in Directory.GetDirectories(targetPath, "*", SearchOption.AllDirectories))
        {
            // 跳過 over 資料夾
            if (folder.StartsWith(overRoot, StringComparison.OrdinalIgnoreCase))
                continue;

            // 檢查該資料夾是否有超過限制的檔案
            bool hasBigFile = Directory
                .GetFiles(folder, "*.*", SearchOption.AllDirectories)
                .Any(f => new FileInfo(f).Length > sizeLimitBytes);

            if (!hasBigFile)
            {
                log.WriteLine($"資料夾 OK：{folder}");
                continue;
            }

            // 有大檔案 → 整個資料夾搬移
            DirectoryInfo di = new DirectoryInfo(folder);

            // 使用資料夾內檔案最新修改時間判斷年份
            DateTime newestTime = Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories)
                                           .Select(f => new FileInfo(f).LastWriteTime)
                                           .OrderByDescending(t => t)
                                           .FirstOrDefault();

            string yearFolder = Path.Combine(overRoot, newestTime.ToString("yyyy"));
            Directory.CreateDirectory(yearFolder);

            string destFolder = Path.Combine(yearFolder, di.Name);

            try
            {
                log.WriteLine($"搬移資料夾：{folder} → {destFolder}");

                if (Directory.Exists(destFolder))
                    Directory.Delete(destFolder, true);

                Directory.Move(folder, destFolder);

                Console.WriteLine($"搬移資料夾：{di.Name}");
                movedFolderCount++;
            }
            catch (Exception ex)
            {
                string err = $"⚠️ 搬移資料夾失敗：{folder} - {ex.Message}";
                log.WriteLine(err);
                Console.WriteLine(err);
            }
        }

        if (movedFolderCount == 0)
            log.WriteLine("沒有任何資料夾需要搬移。");

        log.WriteLine($"完成：共搬移 {movedFolderCount} 個資料夾。");
        log.WriteLine("========== 作業結束 ==========\n");

        Console.WriteLine($"\n完成！共搬移 {movedFolderCount} 個資料夾。\n");
        Console.WriteLine($"日誌已寫入：{logFile}");
        Console.WriteLine("按任意鍵結束...");
        Console.ReadKey();
    }
}

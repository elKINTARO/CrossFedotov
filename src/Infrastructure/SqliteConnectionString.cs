using Microsoft.Data.Sqlite;

namespace Infrastructure;

// Рядок підключення з конфігурації (ConnectionStrings:AppDb) → абсолютний шлях до файлу БД.
public static class SqliteConnectionString
{
    public const string Default = "Data Source=data/app.db";

    public static string Resolve(string? configured, string contentRootPath)
    {
        var csb = new SqliteConnectionStringBuilder(string.IsNullOrWhiteSpace(configured) ? Default : configured);

        if (csb.DataSource != ":memory:" && !Path.IsPathRooted(csb.DataSource))
        {
            // Відносний шлях — від ContentRootPath, а не від поточного каталогу терміналу.
            // `dotnet run` і `dotnet ef` можуть мати різний ContentRoot (src/Api чи корінь репозиторію),
            // тому піднімаємося до кореня рішення: обидва інструменти працюють з тим самим data/app.db.
            string baseDir = FindSolutionRoot(contentRootPath) ?? contentRootPath;
            string full = Path.GetFullPath(Path.Combine(baseDir, csb.DataSource));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            csb.DataSource = full;
        }

        return csb.ConnectionString;
    }

    // Каталог із CrossApp.slnx; після публікації його немає — тоді лишається сам ContentRootPath.
    private static string? FindSolutionRoot(string start)
    {
        for (DirectoryInfo? dir = new(start); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "CrossApp.slnx")))
                return dir.FullName;

        return null;
    }
}
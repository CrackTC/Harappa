#:package CsvHelper@33.1.0
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using CsvHelper;
using CsvHelper.Configuration;

if (args.Length != 2)
{
    Console.WriteLine($"Usage: {AppDomain.CurrentDomain.FriendlyName} <token> <outputDir>");
    return;
}

var token = args[0];
var outputDir = args[1];
var client = new HttpClient { BaseAddress = new Uri("https://paratranz.cn/api/") };
client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");

// 先让 ParaTranz 重新导出，拿到的才是现在的译文；没有权限（只有管理员能导出）或导出失败时用最近一次导出
using (var trigger = await client.PostAsync("projects/18245/artifacts", null))
{
    if (trigger.IsSuccessStatusCode)
    {
        var jobId = (int)JsonNode.Parse(await trigger.Content.ReadAsStringAsync())!["id"]!;
        var status = 0;
        for (var waited = 0; status == 0 && waited < 600; waited += 5)
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            status = (int)JsonNode.Parse(await client.GetStringAsync($"projects/18245/jobs/{jobId}"))!["status"]!;
        }

        Console.WriteLine(status == 1 ? $"Export {jobId} finished" : $"Export {jobId} not finished (status {status}), using the latest export");
    }
    else
    {
        Console.WriteLine($"Export not started (HTTP {(int)trigger.StatusCode}), using the latest export");
    }
}

using var zip = await ZipArchive.CreateAsync(
    await client.GetStreamAsync("projects/18245/artifacts/download"),
    ZipArchiveMode.Read,
    leaveOpen: false,
    Encoding.UTF8
);

var config = new CsvConfiguration(CultureInfo.InvariantCulture)
{
    NewLine = "\n",
    Encoding = Encoding.UTF8,
};
var utf8WithoutBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

zip.Entries.ToList()
    .ForEach(entry =>
    {
        var stream = entry.Open();
        stream.ReadByte();
        stream.ReadByte();
        stream.ReadByte();
        using var csv = new CsvReader(new StreamReader(stream), config, leaveOpen: false);
        using var writer = new StreamWriter(
            Path.Combine(outputDir, Path.GetFileNameWithoutExtension(entry.Name)),
            append: false,
            encoding: utf8WithoutBom
        );

        bool isFirstRow = true;
        while (csv.Read())
        {
            if (isFirstRow)
                isFirstRow = false;
            else
                writer.Write('|');

            var key = csv.GetField<string>(0);
            var value = csv.GetField<string>(1);
            if (csv.TryGetField<string>(2, out var translation) && !string.IsNullOrEmpty(translation))
                value = translation;
            writer.Write($"{key}^{value}");
        }
    });

using System;
using System.Diagnostics;
using System.IO;
using System.Net;

namespace BH;

internal static class Download
{
	public static void Copy(Stream input, Stream output, long limit, Report report)
	{
		byte[] array = new byte[65536];
		int num = -1;
		long num2 = 0L;
		Stopwatch stopwatch = Stopwatch.StartNew();
		int num3;
		while ((num3 = input.Read(array, 0, array.Length)) > 0)
		{
			num2 += num3;
			Stop.Require(num2 <= limit, "Data exceeds the expected size.");
			Stop.Require(stopwatch.Elapsed.TotalMinutes < 3.0, "Transfer timed out.");
			output.Write(array, 0, num3);
			int num4 = (int)(num2 * 100 / limit);
			if (report != null && num4 != num)
			{
				report("download", num4 + "%", num4);
				num = num4;
			}
		}
		Stop.Require(num2 > 0 && (report == null || num2 == limit), "Empty or incomplete download.");
	}

	public static byte[] Fetch(Release r, Report report)
	{
		string fullName = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "GobbyLab-" + Guid.NewGuid().ToString("N"))).FullName;
		string path = Path.Combine(fullName, "release.zip");
		try
		{
			report("download", "Connecting", 0);
			Log.Write("Downloading " + r.Zip.browser_download_url);
			using FileStream fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
			using (HttpWebResponse httpWebResponse = GitHub.Open(r.Zip.browser_download_url, asset: true))
			{
				using Stream input = httpWebResponse.GetResponseStream();
				Stop.Require(httpWebResponse.ContentLength < 0 || httpWebResponse.ContentLength == r.Zip.size, "Download size does not match GitHub metadata.");
				Copy(input, fileStream, r.Zip.size, report);
			}
			fileStream.Flush(flushToDisk: true);
			return Verify(fileStream, r, report);
		}
		finally
		{
			File.Delete(path);
			Directory.Delete(fullName);
		}
	}

	public static byte[] Verify(Stream zip, Release r, Report report)
	{
		report("verify", "Verifying SHA-256");
		Stop.Require(zip.Length == r.Zip.size, "Incomplete or oversized archive.");
		zip.Position = 0L;
		string text = Integrity.Hash(zip);
		Log.Write("Downloaded SHA-256=" + text);
		Stop.Require(text == r.Expected, "SHA-256 mismatch. Installation blocked.");
		report("verify", "SHA-256 verified");
		zip.Position = 0L;
		var dll = Archive.Extract(zip, r.Version, r.Target);
        if (r.DllHash != null)
            using (var stream = new MemoryStream(dll))
                Stop.Require(Integrity.Hash(stream)==r.DllHash, "DLL SHA-256 does not match the component manifest.");
        return dll;
	}
}
